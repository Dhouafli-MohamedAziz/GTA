using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tunisia.World.City;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Guards for the playable scene (TunisCentreVille). These replace the M1 tests that checked the
/// legacy MedinaBuilder / AvenueBourguiba roots, which M0 removed from the scene.
public class CitySceneTests
{
    const string ScenePath = "Assets/Scenes/TunisCentreVille.unity";
    static readonly string[] LegacyRoots = { "MedinaCity", "AvenueBourguiba", "ClockTower" };

    Scene scene;
    bool openedScene;

    [SetUp]
    public void SetUp()
    {
        scene = SceneManager.GetSceneByPath(ScenePath);
        openedScene = !scene.IsValid() || !scene.isLoaded;
        if (openedScene)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
    }

    [TearDown]
    public void TearDown()
    {
        if (openedScene && scene.IsValid() && scene.isLoaded)
            EditorSceneManager.CloseScene(scene, true);
    }

    [Test]
    public void BuildSettings_ContainOnlyTunisCentreVille()
    {
        var enabled = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        Assert.That(enabled, Is.EqualTo(new[] { ScenePath }));
    }

    [Test]
    public void Map_UsesPlayableCityDataAndOrigin()
    {
        var map = Components<Tunisia.UI.MedinaMapManager>().SingleOrDefault();
        Assert.That(map, Is.Not.Null, "The playable scene needs one Tab map manager.");
        Assert.That(map.overpassJson, Is.Not.Null, "The city map data must be included in the scene build.");
        Assert.That(map.overpassJson.name, Is.EqualTo("tunis_centreville"));
        Assert.That(map.mapOriginLat, Is.EqualTo(TunisCityGenerator.OriginLat).Within(1e-9));
        Assert.That(map.mapOriginLon, Is.EqualTo(TunisCityGenerator.OriginLon).Within(1e-9));
    }

    [Test]
    public void Scene_HasOneCityRootAndNoLegacyRoots()
    {
        var roots = scene.GetRootGameObjects();
        Assert.That(roots.Count(r => r.name == "TunisCentreVille"), Is.EqualTo(1),
            "Exactly one TunisCentreVille root expected (duplicates render as blurry, overlapping geometry).");
        foreach (var legacy in LegacyRoots)
            Assert.That(roots.Any(r => r.name == legacy), Is.False, $"Legacy root {legacy} is back in the scene.");
    }

    [Test]
    public void Scene_HasNoMissingScripts()
    {
        var broken = AllTransforms()
            .Where(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0)
            .Select(t => t.name).Take(10).ToArray();
        Assert.That(broken, Is.Empty, "Objects with missing scripts: " + string.Join(", ", broken));
    }

    [Test]
    public void ClockTowerLandmark_IsAtWorldOrigin()
    {
        var tower = AllTransforms().FirstOrDefault(t => t.name == "Tower_and_Fountain");
        Assert.That(tower, Is.Not.Null, "The generated Clock Tower is missing. Rebuild the city.");
        var r = tower.GetComponent<Renderer>();
        Vector3 c = r != null ? r.bounds.center : tower.position;
        Assert.That(new Vector2(c.x, c.z).magnitude, Is.LessThan(5f),
            "The world origin is the Clock Tower (36.800244, 10.1862).");
    }

    [Test]
    public void BourguibaMemorial_MatchesGoogleMapsPosition()
    {
        var statue = AllTransforms().FirstOrDefault(t => t.name == "Statue_Habib_Bourguiba");
        Assert.That(statue, Is.Not.Null, "The Bourguiba memorial is missing.");
        Vector2 actual = new Vector2(statue.position.x, statue.position.z);
        Assert.That(Vector2.Distance(actual, TunisCityGenerator.BourguibaMemorialPosition), Is.LessThan(1f),
            "The memorial should be placed at its Google Maps pin, projected from the Clock Tower origin.");
    }

    [Test]
    public void CityObjects_AreNotBatchingStatic()
    {
        var city = scene.GetRootGameObjects().First(r => r.name == "TunisCentreVille");
        var flagged = city.GetComponentsInChildren<Transform>(true)
            .Where(t => GameObjectUtility.AreStaticEditorFlagsSet(t.gameObject, StaticEditorFlags.BatchingStatic))
            .Select(t => t.name).Take(10).ToArray();
        Assert.That(flagged, Is.Empty,
            "BatchingStatic city objects render black in Play mode with the GPU Resident Drawer: " + string.Join(", ", flagged));
    }

    [Test]
    public void Renderers_HaveValidMaterialsAndShaders()
    {
        foreach (var renderer in Components<Renderer>())
        {
            Assert.That(renderer.sharedMaterials, Has.None.Null, $"{renderer.name} has a missing material.");
            foreach (var material in renderer.sharedMaterials)
                Assert.That(material.shader.name, Is.Not.EqualTo("Hidden/InternalErrorShader"),
                    $"{material.name} uses Unity's pink error shader.");
        }
    }

    [Test]
    public void Player_SpawnsOnThePromenadeNotTheFountainIsland()
    {
        var player = scene.GetRootGameObjects().FirstOrDefault(r => r.name == "Player");
        Assert.That(player, Is.Not.Null);
        Vector3 p = player.transform.position;
        Assert.That(new Vector2(p.x, p.z).magnitude, Is.GreaterThan(35f), "The spawn is on the Clock Tower island.");

        // The player's own CharacterController is in the way, so take the first hit below it.
        var hits = new RaycastHit[8];
        int n = scene.GetPhysicsScene().Raycast(p + Vector3.up * 5f, Vector3.down, hits, 50f);
        var ground = hits.Take(n).Where(h => h.collider.transform.root != player.transform)
            .OrderBy(h => h.distance).Select(h => h.collider).FirstOrDefault();
        Assert.That(ground, Is.Not.Null, "No ground under the spawn.");
        Assert.That(ground.name, Does.StartWith("Ground"), $"The spawn lands on {ground.name}, not walkable ground.");
    }

    [Test]
    public void StreetscapePrefabs_AreRenderableAndCollidable()
    {
        AssertPrefab("Assets/Prefabs/Streetscape/Avenue_Palm.prefab", 8, 2);
        AssertPrefab("Assets/Prefabs/Streetscape/Avenue_Lamppost.prefab", 4, 2);
        AssertPrefab("Assets/Prefabs/Streetscape/Avenue_Bench.prefab", 4, 1);
    }

    [TestCase("Colonial")]
    [TestCase("Modern")]
    [TestCase("MedinaEdge")]
    [TestCase("Shopfronts")]
    public void ReferenceStyle_HasAtLeastFivePhotos(string style)
    {
        string folder = $"Assets/Art/References/{style}";
        int photoCount = AssetDatabase.FindAssets("t:Texture2D", new[] { folder }).Length;
        Assert.That(photoCount, Is.GreaterThanOrEqualTo(5),
            $"{folder} needs at least five real reference photos before expansion.");
    }

    static void AssertPrefab(string path, int expectedRendererCount, int minimumColliderCount)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Assert.That(prefab, Is.Not.Null, $"Missing streetscape prefab: {path}");
        var renderers = prefab.GetComponentsInChildren<Renderer>(true);
        Assert.That(renderers.Length, Is.EqualTo(expectedRendererCount), $"Unexpected renderer count in {path}.");
        foreach (var renderer in renderers)
        {
            Assert.That(renderer.sharedMaterials, Has.None.Null, $"{renderer.name} has a missing material.");
            foreach (var material in renderer.sharedMaterials)
                Assert.That(material.shader.name, Is.Not.EqualTo("Hidden/InternalErrorShader"), $"{material.name} uses Unity's error shader.");
        }
        Assert.That(prefab.GetComponentsInChildren<Collider>(true).Length, Is.GreaterThanOrEqualTo(minimumColliderCount),
            $"{path} has too few colliders.");
    }

    IEnumerable<Transform> AllTransforms() =>
        scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true));

    IEnumerable<T> Components<T>() where T : Component =>
        scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true));
}
