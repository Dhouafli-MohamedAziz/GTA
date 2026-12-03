using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StreetscapePropsTests
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    const string RootName = "AvenueBourguiba";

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
    public void SampleScene_HasExpectedStreetscapeInstances()
    {
        var root = FindRoot(RootName);
        Assert.That(root, Is.Not.Null, $"{RootName} is missing from {ScenePath}.");

        Assert.That(root.transform.Find("Place14Janvier_PalmGardens"), Is.Not.Null);
        Assert.That(root.transform.Find("Promenade_Structure/Ficus_Trees_DoubleAvenue"), Is.Not.Null);
        Assert.That(root.transform.Find("Street_Furniture"), Is.Not.Null);

        foreach (var item in root.GetComponentsInChildren<Transform>(true))
            Assert.That(item.gameObject.isStatic, Is.True, $"{item.name} is not marked static.");
    }

    [Test]
    public void StreetscapePrefabs_AreRenderableAndCollidable()
    {
        AssertPrefab("Assets/Prefabs/Streetscape/Avenue_Palm.prefab", 8, 2);
        AssertPrefab("Assets/Prefabs/Streetscape/Avenue_Lamppost.prefab", 4, 2);
        AssertPrefab("Assets/Prefabs/Streetscape/Avenue_Bench.prefab", 4, 1);
    }

    GameObject FindRoot(string name)
    {
        return scene.GetRootGameObjects().FirstOrDefault(root => root.name == name);
    }

    static void AssertPrefab(string path, int expectedRendererCount, int minimumColliderCount)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Assert.That(prefab, Is.Not.Null, $"Missing streetscape prefab: {path}");

        var renderers = prefab.GetComponentsInChildren<Renderer>(true);
        Assert.That(renderers.Length, Is.EqualTo(expectedRendererCount),
            $"Unexpected renderer count in {path}.");

        foreach (var renderer in renderers)
        {
            Assert.That(renderer.sharedMaterials, Has.None.Null, $"{renderer.name} has a missing material.");
            foreach (var material in renderer.sharedMaterials)
            {
                Assert.That(material.shader, Is.Not.Null, $"{material.name} has no shader.");
                Assert.That(material.shader.name, Is.Not.EqualTo("Hidden/InternalErrorShader"),
                    $"{material.name} uses Unity's error shader.");
            }
        }

        Assert.That(prefab.GetComponentsInChildren<Collider>(true).Length,
            Is.GreaterThanOrEqualTo(minimumColliderCount),
            $"{path} does not have enough collision coverage.");
    }
}
