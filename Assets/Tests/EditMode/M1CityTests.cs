using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public class M1CityTests
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    const long TriangleBudget = 2_000_000;
    const int BatchBudget = 1_500;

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
    public void BakedCity_DoesNotRebuildFromJsonAtRuntime()
    {
        var builder = FindComponent<MedinaBuilder>();
        Assert.That(builder, Is.Not.Null, "SampleScene has no MedinaBuilder.");
        Assert.That(builder.buildOnStart, Is.False,
            "The baked city must not rebuild from OSM JSON in Play mode.");

        var cityFilters = builder.GetComponentsInChildren<MeshFilter>(true)
            .Where(filter => filter.sharedMesh != null)
            .ToArray();
        Assert.That(cityFilters, Is.Not.Empty);
        foreach (var filter in cityFilters)
        {
            string assetPath = AssetDatabase.GetAssetPath(filter.sharedMesh);
            Assert.That(assetPath, Is.Not.Empty,
                $"{filter.name} still uses a scene-embedded mesh.");
        }
    }

    [Test]
    public void ClockTower_IsAtWorldOrigin()
    {
        var clockTower = FindGameObject("ClockTower");
        Assert.That(clockTower, Is.Not.Null, "ClockTower is missing from SampleScene.");
        Assert.That(clockTower.transform.position.sqrMagnitude, Is.LessThan(0.0001f),
            "ClockTower must remain at world origin.");
    }

    [Test]
    public void Renderers_HaveValidMaterialsAndShaders()
    {
        var renderers = GetSceneComponents<Renderer>();
        Assert.That(renderers, Is.Not.Empty);

        foreach (var renderer in renderers)
        {
            Assert.That(renderer.sharedMaterials, Has.None.Null,
                $"{renderer.name} has a missing material.");
            foreach (var material in renderer.sharedMaterials)
            {
                Assert.That(material.shader, Is.Not.Null, $"{material.name} has no shader.");
                Assert.That(material.shader.name, Is.Not.EqualTo("Hidden/InternalErrorShader"),
                    $"{material.name} uses Unity's pink error shader.");
            }
        }
    }

    [Test]
    public void SceneGeometry_StaysWithinM1Budgets()
    {
        long triangles = 0;
        int materialSlots = 0;

        foreach (var renderer in GetSceneComponents<Renderer>()
                     .Where(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy))
        {
            materialSlots += renderer.sharedMaterials.Length;
            Mesh mesh = null;
            if (renderer is SkinnedMeshRenderer skinnedRenderer)
                mesh = skinnedRenderer.sharedMesh;
            else
                mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;

            if (mesh == null) continue;
            for (int subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
            {
                if (mesh.GetTopology(subMesh) == MeshTopology.Triangles)
                    triangles += (long)mesh.GetIndexCount(subMesh) / 3;
            }
        }

        Assert.That(triangles, Is.LessThan(TriangleBudget),
            $"Whole-scene triangle count is {triangles:N0}.");
        Assert.That(materialSlots, Is.LessThan(BatchBudget),
            $"Whole-scene material-slot upper bound is {materialSlots:N0}.");
        Debug.Log($"[M1Budget] Whole scene: {triangles:N0} triangles, {materialSlots:N0} material slots.");
    }

    [Test]
    public void RoadNavMesh_IsPersistedAndRoadOnly()
    {
        var roads = FindGameObject("Roads");
        Assert.That(roads, Is.Not.Null);

        var surface = roads.GetComponent<NavMeshSurface>();
        Assert.That(surface, Is.Not.Null, "Roads has no NavMeshSurface.");
        Assert.That(surface.collectObjects, Is.EqualTo(CollectObjects.Children));
        Assert.That(surface.useGeometry, Is.EqualTo(NavMeshCollectGeometry.PhysicsColliders));
        Assert.That(surface.navMeshData, Is.Not.Null, "The road NavMesh has not been baked.");
        Assert.That(AssetDatabase.GetAssetPath(surface.navMeshData), Is.Not.Empty,
            "The baked NavMeshData is not persisted as an asset.");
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

    GameObject FindGameObject(string name)
    {
        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(transform => transform.name == name)?.gameObject;
    }

    T FindComponent<T>() where T : Component
    {
        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true))
            .FirstOrDefault();
    }

    T[] GetSceneComponents<T>() where T : Component
    {
        var components = new List<T>();
        foreach (var root in scene.GetRootGameObjects())
            components.AddRange(root.GetComponentsInChildren<T>(true));
        return components.ToArray();
    }
}
