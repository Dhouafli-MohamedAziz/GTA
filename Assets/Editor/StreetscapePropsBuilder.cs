using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class StreetscapePropsBuilder
{
    const string RootName = "Tunis_Streetscape_Props";
    const string GeneratedFolder = "Assets/Generated/Streetscape";
    const string PrefabFolder = "Assets/Prefabs/Streetscape";
    const float StartX = -48f;
    const float EndX = -240f;
    const float Spacing = 24f;

    [MenuItem("Tunisia/Build Avenue Streetscape Props", false, 5)]
    public static void BuildAvenueStreetscapeProps()
    {
        EnsureFolders();

        var existing = GameObject.Find(RootName);
        if (existing != null) Undo.DestroyObjectImmediate(existing);

        var palmBark = GetOrCreateMaterial(
            "Assets/Generated/GTA_Props/Prop_PalmBark.mat",
            new Color(0.38f, 0.32f, 0.25f), 0.15f, 0f);
        var palmFrond = GetOrCreateMaterial(
            "Assets/Generated/GTA_Props/Prop_PalmFrond.mat",
            new Color(0.24f, 0.44f, 0.18f), 0.25f, 0f);
        var lampMetal = GetOrCreateMaterial(
            "Assets/Generated/Bourguiba/Bourguiba_LampPost.mat",
            new Color(0.14f, 0.16f, 0.15f), 0.5f, 0.8f);
        var benchMetal = GetOrCreateMaterial(
            "Assets/Generated/Bourguiba/Bourguiba_GreenIron.mat",
            new Color(0.12f, 0.25f, 0.16f), 0.4f, 0.6f);
        var benchWood = GetOrCreateMaterial(
            $"{GeneratedFolder}/Street_BenchWood.mat",
            new Color(0.42f, 0.24f, 0.12f), 0.22f, 0f);
        var lampGlass = GetOrCreateMaterial(
            $"{GeneratedFolder}/Street_LampGlass.mat",
            new Color(1f, 0.82f, 0.48f), 0.45f, 0f,
            new Color(1f, 0.55f, 0.18f) * 1.4f);

        var palmPrefab = BuildPalmPrefab(palmBark, palmFrond);
        var lampPrefab = BuildLampPrefab(lampMetal, lampGlass);
        var benchPrefab = BuildBenchPrefab(benchMetal, benchWood);

        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Build avenue streetscape props");

        var palms = CreateGroup(root.transform, "Palms");
        var lamps = CreateGroup(root.transform, "Lampposts");
        var benches = CreateGroup(root.transform, "Benches");

        int index = 0;
        for (float x = StartX; x >= EndX; x -= Spacing)
        {
            float palmScale = 0.95f + (index % 3) * 0.05f;
            PlacePrefab(palmPrefab, palms, $"Palm_{index:D2}_North",
                new Vector3(x, 0f, 19.5f), Quaternion.Euler(0f, index * 37f, 0f), palmScale);
            PlacePrefab(palmPrefab, palms, $"Palm_{index:D2}_South",
                new Vector3(x, 0f, -19.5f), Quaternion.Euler(0f, 180f + index * 31f, 0f), palmScale);

            PlacePrefab(lampPrefab, lamps, $"Lamp_{index:D2}_North",
                new Vector3(x, 0f, 8.5f), Quaternion.identity);
            PlacePrefab(lampPrefab, lamps, $"Lamp_{index:D2}_South",
                new Vector3(x, 0f, -8.5f), Quaternion.Euler(0f, 180f, 0f));

            float benchX = x - 6f;
            PlacePrefab(benchPrefab, benches, $"Bench_{index:D2}_North",
                new Vector3(benchX, 0f, 4.2f), Quaternion.identity);
            PlacePrefab(benchPrefab, benches, $"Bench_{index:D2}_South",
                new Vector3(benchX, 0f, -4.2f), Quaternion.Euler(0f, 180f, 0f));
            index++;
        }

        SetStaticRecursive(root);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[StreetscapePropsBuilder] Built {index * 2} palms, {index * 2} lamps, and {index * 2} benches.");
    }

    static GameObject BuildPalmPrefab(Material bark, Material frond)
    {
        var root = new GameObject("Avenue_Palm");
        root.isStatic = true;

        CreatePrimitive(PrimitiveType.Cylinder, root.transform, "Trunk",
            new Vector3(0f, 4f, 0f), new Vector3(0.38f, 4f, 0.38f), bark, true);
        CreatePrimitive(PrimitiveType.Cylinder, root.transform, "RootFlare",
            new Vector3(0f, 0.3f, 0f), new Vector3(0.55f, 0.3f, 0.55f), bark, true);

        for (int i = 0; i < 6; i++)
        {
            float angle = i * 60f;
            var frondObject = CreatePrimitive(PrimitiveType.Cube, root.transform, $"Frond_{i}",
                new Vector3(0f, 7.9f, 0f), new Vector3(0.5f, 0.08f, 3.4f), frond, false);
            frondObject.transform.localRotation = Quaternion.Euler(-18f, angle, 0f);
            frondObject.transform.localPosition +=
                Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, -0.15f, 1.55f);
        }

        return SavePrefab(root, $"{PrefabFolder}/Avenue_Palm.prefab");
    }

    static GameObject BuildLampPrefab(Material metal, Material glass)
    {
        var root = new GameObject("Avenue_Lamppost");
        root.isStatic = true;

        CreatePrimitive(PrimitiveType.Cylinder, root.transform, "Base",
            new Vector3(0f, 0.18f, 0f), new Vector3(0.34f, 0.18f, 0.34f), metal, true);
        CreatePrimitive(PrimitiveType.Cylinder, root.transform, "Pole",
            new Vector3(0f, 2.6f, 0f), new Vector3(0.13f, 2.5f, 0.13f), metal, true);
        CreatePrimitive(PrimitiveType.Cube, root.transform, "Arm",
            new Vector3(0f, 5.05f, -0.38f), new Vector3(0.12f, 0.12f, 0.78f), metal, false);
        CreatePrimitive(PrimitiveType.Cube, root.transform, "Lantern",
            new Vector3(0f, 4.78f, -0.78f), new Vector3(0.46f, 0.58f, 0.46f), glass, false);

        return SavePrefab(root, $"{PrefabFolder}/Avenue_Lamppost.prefab");
    }

    static GameObject BuildBenchPrefab(Material metal, Material wood)
    {
        var root = new GameObject("Avenue_Bench");
        root.isStatic = true;

        CreatePrimitive(PrimitiveType.Cube, root.transform, "Seat",
            new Vector3(0f, 0.52f, 0f), new Vector3(2.2f, 0.16f, 0.62f), wood, false);
        CreatePrimitive(PrimitiveType.Cube, root.transform, "Back",
            new Vector3(0f, 0.98f, 0.27f), new Vector3(2.2f, 0.72f, 0.12f), wood, false);
        CreatePrimitive(PrimitiveType.Cube, root.transform, "Leg_Left",
            new Vector3(-0.78f, 0.25f, 0f), new Vector3(0.14f, 0.5f, 0.5f), metal, false);
        CreatePrimitive(PrimitiveType.Cube, root.transform, "Leg_Right",
            new Vector3(0.78f, 0.25f, 0f), new Vector3(0.14f, 0.5f, 0.5f), metal, false);

        var collider = root.AddComponent<BoxCollider>();
        collider.center = new Vector3(0f, 0.62f, 0.05f);
        collider.size = new Vector3(2.3f, 1.25f, 0.75f);
        return SavePrefab(root, $"{PrefabFolder}/Avenue_Bench.prefab");
    }

    static GameObject CreatePrimitive(
        PrimitiveType type,
        Transform parent,
        string name,
        Vector3 localPosition,
        Vector3 localScale,
        Material material,
        bool keepCollider)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = localScale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        go.isStatic = true;

        if (!keepCollider)
        {
            var collider = go.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
        }
        return go;
    }

    static GameObject SavePrefab(GameObject root, string path)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static Transform CreateGroup(Transform parent, string name)
    {
        var group = new GameObject(name);
        group.transform.SetParent(parent, false);
        return group.transform;
    }

    static GameObject PlacePrefab(
        GameObject prefab,
        Transform parent,
        string name,
        Vector3 position,
        Quaternion rotation,
        float scale = 1f)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.name = name;
        instance.transform.localPosition = position;
        instance.transform.localRotation = rotation;
        instance.transform.localScale = Vector3.one * scale;
        return instance;
    }

    static Material GetOrCreateMaterial(
        string path,
        Color color,
        float smoothness,
        float metallic,
        Color? emission = null)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader) { name = System.IO.Path.GetFileNameWithoutExtension(path) };
            AssetDatabase.CreateAsset(material, path);
        }

        material.shader = shader;
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        if (emission.HasValue)
        {
            material.SetColor("_EmissionColor", emission.Value);
            material.EnableKeyword("_EMISSION");
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    static void SetStaticRecursive(GameObject root)
    {
        foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            transform.gameObject.isStatic = true;
    }

    static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(GeneratedFolder))
            AssetDatabase.CreateFolder("Assets/Generated", "Streetscape");
        if (!AssetDatabase.IsValidFolder(PrefabFolder))
            AssetDatabase.CreateFolder("Assets/Prefabs", "Streetscape");
    }
}
