using System.IO;
using UnityEngine;
using UnityEditor;

/// <summary>
/// Spawns iconic Mediterranean Date Palms and street traffic signals along Avenue Bourguiba
/// and Place du 14-Janvier, completing the authentic GTA coastal urban aesthetic.
/// </summary>
public static class GTAWorldPropsBuilder
{
    private const string PropsDir = "Assets/Generated/GTA_Props/";

    [MenuItem("Tunisia/Build GTA Street Props (Palms & Signals)")]
    public static void BuildProps()
    {
        if (!Directory.Exists(PropsDir)) Directory.CreateDirectory(PropsDir);

        // --- Materials ---
        var palmBarkMat = GetOrCreateMat("Prop_PalmBark.mat", new Color(0.38f, 0.32f, 0.25f), 0.15f);
        var palmFrondMat = GetOrCreateMat("Prop_PalmFrond.mat", new Color(0.24f, 0.44f, 0.18f), 0.25f);
        var signalMetalMat = GetOrCreateMat("Prop_SignalMetal.mat", new Color(0.12f, 0.12f, 0.12f), 0.50f, 0.8f);
        var signalRedMat = GetOrCreateMat("Prop_SignalRed.mat", new Color(0.95f, 0.05f, 0.05f), 0.85f);
        var signalAmberMat = GetOrCreateMat("Prop_SignalAmber.mat", new Color(0.95f, 0.70f, 0.05f), 0.85f);
        var signalGreenMat = GetOrCreateMat("Prop_SignalGreen.mat", new Color(0.05f, 0.85f, 0.20f), 0.85f);

        var existing = GameObject.Find("GTA_Street_Props");
        if (existing != null) Undo.DestroyObjectImmediate(existing);

        var root = new GameObject("GTA_Street_Props");
        Undo.RegisterCreatedObjectUndo(root, "Build GTA Props");

        // 1. Date Palms around Place du 14-Janvier Roundabout
        int roundPalms = 12;
        float palmR = 25.5f;
        for (int i = 0; i < roundPalms; i++)
        {
            float a = (i / (float)roundPalms) * Mathf.PI * 2f;
            float px = Mathf.Cos(a) * palmR;
            float pz = Mathf.Sin(a) * palmR;
            // Skip avenue entry
            if (px < -15f && Mathf.Abs(pz) < 16f) continue;

            SpawnDatePalm(root.transform, new Vector3(px, 0.08f, pz), palmBarkMat, palmFrondMat, 7.5f + (i % 3) * 0.8f);
        }

        // 2. Date Palms along Avenue Bourguiba Outer Sidewalks
        for (float x = -45f; x >= -290f; x -= 24f)
        {
            SpawnDatePalm(root.transform, new Vector3(x, 0.08f, 19.5f), palmBarkMat, palmFrondMat, 8.0f);
            SpawnDatePalm(root.transform, new Vector3(x, 0.08f, -19.5f), palmBarkMat, palmFrondMat, 8.0f);
        }

        // 3. Traffic Signals at Zebra Crosswalk Corners
        float[] crossX = new float[] { -38f, -110f, -180f, -250f };
        foreach (float cx in crossX)
        {
            SpawnTrafficSignal(root.transform, new Vector3(cx, 0.08f, 18.2f), signalMetalMat, signalRedMat, signalAmberMat, signalGreenMat, 180f);
            SpawnTrafficSignal(root.transform, new Vector3(cx, 0.08f, -18.2f), signalMetalMat, signalRedMat, signalAmberMat, signalGreenMat, 0f);
        }

        EditorUtility.SetDirty(root);
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
        Debug.Log("<color=green>[GTAWorldPropsBuilder] Date Palms and Traffic Signals generated!</color>");
    }

    private static void SpawnDatePalm(Transform parent, Vector3 groundPos, Material barkMat, Material frondMat, float height)
    {
        var palmObj = new GameObject("DatePalm");
        palmObj.transform.SetParent(parent, false);
        palmObj.transform.position = groundPos;

        // Trunk: slender curving trunk
        var trunk = Prim(PrimitiveType.Cylinder, palmObj.transform, "Trunk",
            new Vector3(0f, height * 0.5f, 0f), new Vector3(0.48f, height * 0.5f, 0.48f), barkMat);

        // Crown: 10 radiating arching fronds
        var crown = new GameObject("FrondCrown");
        crown.transform.SetParent(palmObj.transform, false);
        crown.transform.localPosition = new Vector3(0f, height, 0f);

        int frondCount = 10;
        for (int f = 0; f < frondCount; f++)
        {
            float a = (f / (float)frondCount) * 360f;
            var frond = Prim(PrimitiveType.Cube, crown.transform, $"Frond_{f}",
                new Vector3(0f, 0f, 1.8f), new Vector3(0.55f, 0.04f, 3.8f), frondMat);
            // Arch outward and droop slightly
            frond.transform.localRotation = Quaternion.Euler(-18f, a, 0f);
            frond.transform.localPosition = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, -0.2f, 1.6f);
        }
    }

    private static void SpawnTrafficSignal(Transform parent, Vector3 groundPos, Material metalMat,
                                            Material redMat, Material amberMat, Material greenMat, float rotY)
    {
        var sigObj = new GameObject("TrafficSignal");
        sigObj.transform.SetParent(parent, false);
        sigObj.transform.position = groundPos;
        sigObj.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

        // Mast pole
        Prim(PrimitiveType.Cylinder, sigObj.transform, "Pole",
            new Vector3(0f, 2.5f, 0f), new Vector3(0.18f, 2.5f, 0.18f), metalMat);

        // Signal Housing box
        Prim(PrimitiveType.Cube, sigObj.transform, "Housing",
            new Vector3(0f, 4.6f, 0f), new Vector3(0.45f, 1.25f, 0.35f), metalMat);

        // Lenses: Red, Amber, Green
        Prim(PrimitiveType.Cylinder, sigObj.transform, "Lens_Red",
            new Vector3(0f, 4.95f, 0.18f), new Vector3(0.24f, 0.04f, 0.24f), redMat, Quaternion.Euler(90f, 0f, 0f));
        Prim(PrimitiveType.Cylinder, sigObj.transform, "Lens_Amber",
            new Vector3(0f, 4.60f, 0.18f), new Vector3(0.24f, 0.04f, 0.24f), amberMat, Quaternion.Euler(90f, 0f, 0f));
        Prim(PrimitiveType.Cylinder, sigObj.transform, "Lens_Green",
            new Vector3(0f, 4.25f, 0.18f), new Vector3(0.24f, 0.04f, 0.24f), greenMat, Quaternion.Euler(90f, 0f, 0f));
    }

    private static GameObject Prim(PrimitiveType type, Transform parent, string name,
                                    Vector3 localPos, Vector3 localScale, Material mat,
                                    Quaternion? localRot = null)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        if (localRot.HasValue) go.transform.localRotation = localRot.Value;
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;

        var col = go.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
        return go;
    }

    private static Material GetOrCreateMat(string fileName, Color color, float smoothness, float metallic = 0f)
    {
        string path = PropsDir + fileName;
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(sh) { name = fileName };
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
