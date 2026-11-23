using System;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MedinaQuickSetup
{
    // =========================================================================
    // ORIGIN CONFIGURATION
    // Set these to non-zero values to force a specific coordinate (e.g. Clock Tower).
    // Leave at 0.0 to automatically compute the bounding box center from the JSON.
    // =========================================================================
    public static double ORIGIN_LAT = 0.0;
    public static double ORIGIN_LON = 0.0;

    const string JsonPath = "Assets/tunis_centre.json";
    const string MaterialsFolder = "Assets/Generated/Materials";

    [MenuItem("Tunisia/0 Quick Setup And Build", false, 0)]
    public static void QuickSetupAndBuild()
    {
        // 1. Locate or create Medina GameObject and builder
        var builder = UnityEngine.Object.FindAnyObjectByType<MedinaBuilder>();
        if (builder == null)
        {
            var go = new GameObject("Medina");
            go.transform.position = Vector3.zero;
            builder = go.AddComponent<MedinaBuilder>();
            Undo.RegisterCreatedObjectUndo(go, "Create Medina GameObject");
            Debug.Log("[MedinaQuickSetup] Created new 'Medina' GameObject at (0,0,0).");
        }

        // 2. Load TextAsset at Assets/tunis_centre.json
        var jsonAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(JsonPath);
        if (jsonAsset == null)
        {
            Debug.LogError($"[MedinaQuickSetup] Missing file: '{JsonPath}'. Please export your query from overpass-turbo.eu, save it as '{JsonPath}', and run 'Tunisia > 0 Quick Setup And Build' again.");
            return;
        }
        builder.overpassJson = jsonAsset;

        // 3. Determine Origin
        if (Math.Abs(ORIGIN_LAT) > 1e-7 && Math.Abs(ORIGIN_LON) > 1e-7)
        {
            builder.originLat = ORIGIN_LAT;
            builder.originLon = ORIGIN_LON;
            Debug.Log($"[MedinaQuickSetup] Using static origin: Lat {builder.originLat:F6}, Lon {builder.originLon:F6}");
        }
        else
        {
            bool calculated = ComputeBoundingBoxCenter(jsonAsset.text, out double centerLat, out double centerLon);
            if (calculated)
            {
                builder.originLat = centerLat;
                builder.originLon = centerLon;
                Debug.Log($"[MedinaQuickSetup] Calculated bounding box center origin: Lat {builder.originLat:F6}, Lon {builder.originLon:F6}");
            }
            else
            {
                Debug.LogWarning($"[MedinaQuickSetup] Could not determine bounding box from JSON. Keeping builder defaults: Lat {builder.originLat:F6}, Lon {builder.originLon:F6}");
            }
        }

        // 4. Ensure & Assign Materials
        EnsureMaterialsDirectory();
        var wallMat = GetOrCreateMaterial("Mat_Wall", new Color(0.95f, 0.93f, 0.88f), 0.1f);      // cream
        var roofMat = GetOrCreateMaterial("Mat_Roof", new Color(0.25f, 0.25f, 0.25f), 0.1f);      // dark grey
        var roadMat = GetOrCreateMaterial("Mat_Road", new Color(0.40f, 0.40f, 0.40f), 0.1f);      // mid grey
        var groundMat = GetOrCreateMaterial("Mat_Ground", new Color(0.75f, 0.75f, 0.75f), 0.1f);  // light grey

        // Fill empty slots only - do not overwrite existing inspector assignments
        if (builder.wallMaterials == null || builder.wallMaterials.Length == 0)
        {
            builder.wallMaterials = new[] { wallMat };
        }
        if (builder.roofMaterial == null)
        {
            builder.roofMaterial = roofMat;
        }
        if (builder.roadMaterial == null)
        {
            builder.roadMaterial = roadMat;
        }
        if (builder.groundMaterial == null)
        {
            builder.groundMaterial = groundMat;
        }

        // 5. Build without baking NavMesh
        builder.bakeNavMesh = false;
        builder.Build();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        // 6. Log summary
        LogSummary(builder);
    }

    [MenuItem("Tunisia/1 Build City In Editor", false, 1)]
    public static void BuildCityInEditor()
    {
        var builder = UnityEngine.Object.FindAnyObjectByType<MedinaBuilder>();
        if (builder == null)
        {
            Debug.LogError("[MedinaQuickSetup] No MedinaBuilder found in scene!");
            return;
        }
        builder.Build();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        LogSummary(builder);
    }

    static void LogSummary(MedinaBuilder builder)
    {
        int buildingCount = 0;
        int roadCount = 0;
        int treeCount = 0;

        var bRoot = builder.transform.Find("Buildings");
        if (bRoot != null) buildingCount = bRoot.childCount;

        var rRoot = builder.transform.Find("Roads");
        if (rRoot != null) roadCount = rRoot.childCount;

        var tRoot = builder.transform.Find("Trees");
        if (tRoot != null) treeCount = tRoot.childCount;

        Debug.Log($"[MedinaQuickSetup] Summary: Created {buildingCount} buildings, {roadCount} roads, {treeCount} trees. Origin: ({builder.originLat:F6}, {builder.originLon:F6}).");
    }

    static bool ComputeBoundingBoxCenter(string jsonText, out double centerLat, out double centerLon)
    {
        centerLat = 0.0;
        centerLon = 0.0;

        try
        {
            var root = JObject.Parse(jsonText);
            var elements = root["elements"] as JArray;
            if (elements == null) return false;

            double minLat = double.MaxValue, maxLat = double.MinValue;
            double minLon = double.MaxValue, maxLon = double.MinValue;
            bool foundAny = false;

            foreach (var el in elements)
            {
                if (el["lat"] != null && el["lon"] != null)
                {
                    double lat = (double)el["lat"];
                    double lon = (double)el["lon"];
                    if (lat < minLat) minLat = lat;
                    if (lat > maxLat) maxLat = lat;
                    if (lon < minLon) minLon = lon;
                    if (lon > maxLon) maxLon = lon;
                    foundAny = true;
                }

                if (el["geometry"] is JArray geom)
                {
                    foreach (var pt in geom)
                    {
                        if (pt["lat"] != null && pt["lon"] != null)
                        {
                            double lat = (double)pt["lat"];
                            double lon = (double)pt["lon"];
                            if (lat < minLat) minLat = lat;
                            if (lat > maxLat) maxLat = lat;
                            if (lon < minLon) minLon = lon;
                            if (lon > maxLon) maxLon = lon;
                            foundAny = true;
                        }
                    }
                }
            }

            if (!foundAny) return false;

            centerLat = (minLat + maxLat) * 0.5;
            centerLon = (minLon + maxLon) * 0.5;
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[MedinaQuickSetup] Failed to parse coordinates from JSON: {ex.Message}");
            return false;
        }
    }

    static void EnsureMaterialsDirectory()
    {
        if (!Directory.Exists(MaterialsFolder))
        {
            Directory.CreateDirectory(MaterialsFolder);
            AssetDatabase.Refresh();
        }
    }

    static Material GetOrCreateMaterial(string materialName, Color color, float smoothness)
    {
        string assetPath = $"{MaterialsFolder}/{materialName}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (existing != null) return existing;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Diffuse");
        var mat = new Material(shader) { name = materialName };

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        else if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);

        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

        AssetDatabase.CreateAsset(mat, assetPath);
        AssetDatabase.SaveAssets();
        return mat;
    }
}
