using System.IO;
using UnityEditor;
using UnityEngine;

/// Generates the Tunis Clock Tower (Place du 14-Janvier 2011) from primitives at the origin.
/// Includes:
/// - Circular fountain pool basin with cyan water ring
/// - Tapering brick-red square shaft (approx 30m tall total)
/// - 4 clock faces on North, South, East, West sides
/// - Pointed golden brass pyramid spire top
public static class ClockTowerBuilder
{
    const string PrefabPath = "Assets/Prefabs/ClockTower.prefab";
    const string MatFolder = "Assets/Generated/Materials";
    const string MeshFolder = "Assets/Generated/Meshes";

    [MenuItem("Tunisia/Build Clock Tower At Origin")]
    public static GameObject BuildClockTower()
    {
        if (!Directory.Exists("Assets/Prefabs"))
        {
            Directory.CreateDirectory("Assets/Prefabs");
        }
        if (!Directory.Exists(MatFolder))
        {
            Directory.CreateDirectory(MatFolder);
        }
        if (!AssetDatabase.IsValidFolder(MeshFolder))
        {
            AssetDatabase.CreateFolder("Assets/Generated", "Meshes");
        }

        // Materials
        var stoneMat = GetOrCreateMat("Clock_Stone", new Color(0.84f, 0.82f, 0.78f), 0.25f, 0.0f);
        var waterMat = GetOrCreateMat("Clock_Water", new Color(0.15f, 0.65f, 0.85f, 0.85f), 0.95f, 0.1f);
        var brickMat = GetOrCreateMat("Clock_Brick", new Color(0.55f, 0.23f, 0.17f), 0.35f, 0.05f);
        var brassMat = GetOrCreateMat("Clock_Brass", new Color(0.78f, 0.64f, 0.30f), 0.80f, 0.85f);
        var dialMat = GetOrCreateMat("Clock_Dial", new Color(0.96f, 0.96f, 0.96f), 0.40f, 0.0f);
        var handsMat = GetOrCreateMat("Clock_Hands", new Color(0.10f, 0.10f, 0.12f), 0.50f, 0.5f);

        // Remove existing ClockTower in scene
        var existing = GameObject.Find("ClockTower");
        if (existing != null) Object.DestroyImmediate(existing);

        var root = new GameObject("ClockTower");
        root.transform.position = Vector3.zero;

        // Stone apron between the fountain basin and the roundabout asphalt.
        var stonePlaza = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stonePlaza.name = "Fountain_StonePlaza";
        stonePlaza.transform.SetParent(root.transform, false);
        stonePlaza.transform.position = new Vector3(0f, 0.025f, 0f);
        stonePlaza.transform.localScale = new Vector3(23.4f, 0.025f, 23.4f);
        stonePlaza.GetComponent<Renderer>().sharedMaterial = stoneMat;

        // 1. Fountain Base (Circular Basin)
        var outerBasin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        outerBasin.name = "Fountain_OuterBasin";
        outerBasin.transform.SetParent(root.transform, false);
        outerBasin.transform.position = new Vector3(0f, 0.4f, 0f);
        outerBasin.transform.localScale = new Vector3(22f, 0.4f, 22f);
        outerBasin.GetComponent<Renderer>().sharedMaterial = stoneMat;

        var waterPool = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        waterPool.name = "Fountain_Water";
        waterPool.transform.SetParent(root.transform, false);
        waterPool.transform.position = new Vector3(0f, 0.55f, 0f);
        waterPool.transform.localScale = new Vector3(19.5f, 0.3f, 19.5f);
        waterPool.GetComponent<Renderer>().sharedMaterial = waterMat;

        var centerPedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        centerPedestal.name = "Fountain_CenterPedestal";
        centerPedestal.transform.SetParent(root.transform, false);
        centerPedestal.transform.position = new Vector3(0f, 0.85f, 0f);
        centerPedestal.transform.localScale = new Vector3(9f, 0.5f, 9f);
        centerPedestal.GetComponent<Renderer>().sharedMaterial = stoneMat;

        // 2. Tower Plinth
        var plinth = GameObject.CreatePrimitive(PrimitiveType.Cube);
        plinth.name = "Tower_Plinth";
        plinth.transform.SetParent(root.transform, false);
        plinth.transform.position = new Vector3(0f, 2.3f, 0f);
        plinth.transform.localScale = new Vector3(5.2f, 2.4f, 5.2f);
        plinth.GetComponent<Renderer>().sharedMaterial = stoneMat;

        // 3. Tapering Square Shaft (from y = 3.5 to y = 22.5)
        var shaftGO = new GameObject("Tower_TaperingShaft");
        shaftGO.transform.SetParent(root.transform, false);
        var shaftMesh = SaveMeshAsset(
            CreateTaperedBoxMesh(4.6f, 3.4f, 19.0f, 3.5f),
            "ClockTower_TaperedShaft");
        shaftGO.AddComponent<MeshFilter>().sharedMesh = shaftMesh;
        shaftGO.AddComponent<MeshRenderer>().sharedMaterial = brickMat;
        shaftGO.AddComponent<MeshCollider>().sharedMesh = shaftMesh;

        // 4. Clock Chamber (y = 22.5 to y = 26.5)
        var chamber = GameObject.CreatePrimitive(PrimitiveType.Cube);
        chamber.name = "Clock_Chamber";
        chamber.transform.SetParent(root.transform, false);
        chamber.transform.position = new Vector3(0f, 24.5f, 0f);
        chamber.transform.localScale = new Vector3(3.5f, 4.0f, 3.5f);
        chamber.GetComponent<Renderer>().sharedMaterial = brickMat;

        // 4 Clock Faces (North, South, East, West)
        CreateClockFace(root.transform, "ClockFace_North", new Vector3(0f, 24.5f, 1.77f), Quaternion.Euler(0, 0, 0), dialMat, handsMat);
        CreateClockFace(root.transform, "ClockFace_South", new Vector3(0f, 24.5f, -1.77f), Quaternion.Euler(0, 180, 0), dialMat, handsMat);
        CreateClockFace(root.transform, "ClockFace_East", new Vector3(1.77f, 24.5f, 0f), Quaternion.Euler(0, 90, 0), dialMat, handsMat);
        CreateClockFace(root.transform, "ClockFace_West", new Vector3(-1.77f, 24.5f, 0f), Quaternion.Euler(0, -90, 0), dialMat, handsMat);

        // 5. Pointed Spire Pyramid (y = 26.5 to y = 31.5)
        var spireGO = new GameObject("Clock_Spire");
        spireGO.transform.SetParent(root.transform, false);
        var spireMesh = SaveMeshAsset(
            CreatePyramidMesh(3.4f, 5.0f, 26.5f),
            "ClockTower_Spire");
        spireGO.AddComponent<MeshFilter>().sharedMesh = spireMesh;
        spireGO.AddComponent<MeshRenderer>().sharedMaterial = brassMat;

        // Save as Prefab
        PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabPath, InteractionMode.AutomatedAction);
        PrefabUtility.RevertPrefabInstance(root, InteractionMode.AutomatedAction);
        AssetDatabase.SaveAssets();

        Debug.Log("<color=green>[ClockTowerBuilder] Clock Tower prefab successfully built and placed at origin!</color>");
        return root;
    }

    static void CreateClockFace(Transform parent, string name, Vector3 pos, Quaternion rot, Material dialMat, Material handsMat)
    {
        var dial = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        dial.name = name;
        dial.transform.SetParent(parent, false);
        dial.transform.position = pos;
        dial.transform.rotation = rot * Quaternion.Euler(90f, 0f, 0f);
        dial.transform.localScale = new Vector3(2.5f, 0.04f, 2.5f);
        dial.GetComponent<Renderer>().sharedMaterial = dialMat;

        // Hands indicator
        var hands = GameObject.CreatePrimitive(PrimitiveType.Cube);
        hands.name = name + "_Hands";
        hands.transform.SetParent(dial.transform, false);
        hands.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        hands.transform.localScale = new Vector3(0.08f, 0.05f, 0.45f);
        hands.GetComponent<Renderer>().sharedMaterial = handsMat;
    }

    static Mesh CreateTaperedBoxMesh(float bottomW, float topW, float height, float yOffset)
    {
        var mesh = new Mesh { name = "TaperedShaftMesh" };
        float hb = bottomW * 0.5f;
        float ht = topW * 0.5f;
        float y0 = yOffset;
        float y1 = yOffset + height;

        Vector3[] v = new Vector3[]
        {
            // Bottom 4 verts
            new Vector3(-hb, y0, -hb), new Vector3(hb, y0, -hb), new Vector3(hb, y0, hb), new Vector3(-hb, y0, hb),
            // Top 4 verts
            new Vector3(-ht, y1, -ht), new Vector3(ht, y1, -ht), new Vector3(ht, y1, ht), new Vector3(-ht, y1, ht)
        };

        // 4 side quads
        int[] tris = new int[]
        {
            // Front (-Z)
            0, 4, 5, 0, 5, 1,
            // Right (+X)
            1, 5, 6, 1, 6, 2,
            // Back (+Z)
            2, 6, 7, 2, 7, 3,
            // Left (-X)
            3, 7, 4, 3, 4, 0
        };

        mesh.vertices = v;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh CreatePyramidMesh(float baseW, float height, float yOffset)
    {
        var mesh = new Mesh { name = "PyramidSpireMesh" };
        float h = baseW * 0.5f;
        float y0 = yOffset;
        float yApex = yOffset + height;

        Vector3 apex = new Vector3(0f, yApex, 0f);
        Vector3 b0 = new Vector3(-h, y0, -h);
        Vector3 b1 = new Vector3(h, y0, -h);
        Vector3 b2 = new Vector3(h, y0, h);
        Vector3 b3 = new Vector3(-h, y0, h);

        Vector3[] v = new Vector3[]
        {
            // Front
            b0, apex, b1,
            // Right
            b1, apex, b2,
            // Back
            b2, apex, b3,
            // Left
            b3, apex, b0
        };

        int[] tris = new int[]
        {
            0, 1, 2,
            3, 4, 5,
            6, 7, 8,
            9, 10, 11
        };

        mesh.vertices = v;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh SaveMeshAsset(Mesh generated, string assetName)
    {
        string path = $"{MeshFolder}/{assetName}.asset";
        generated.name = assetName;

        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(generated, path);
            return generated;
        }

        EditorUtility.CopySerialized(generated, existing);
        Object.DestroyImmediate(generated);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    static Material GetOrCreateMat(string name, Color color, float smoothness, float metallic)
    {
        string path = $"{MatFolder}/{name}.mat";
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        else if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);

        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

        EditorUtility.SetDirty(mat);
        return mat;
    }
}
