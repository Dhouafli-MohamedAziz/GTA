using System.IO;
using UnityEngine;
using UnityEditor;

/// <summary>
/// Recreates the asphalt roadways, painted lane markings, circular roundabout rings,
/// and zebra pedestrian crosswalks for Avenue Habib Bourguiba and Place du 14-Janvier.
/// </summary>
public static class TunisRoadMarkingsBuilder
{
    private const string RoadDir = "Assets/Generated/Roads/";

    [MenuItem("Tunisia/Build Roads and Markings")]
    public static void BuildRoadsAndMarkings()
    {
        if (!Directory.Exists(RoadDir)) Directory.CreateDirectory(RoadDir);

        // --- Materials ---
        var asphaltMat = GetOrCreateMat("Road_Asphalt_Smooth.mat",
            new Color(0.18f, 0.18f, 0.19f), smoothness: 0.12f);
        var whitePaintMat = GetOrCreateMat("Road_Paint_White.mat",
            new Color(0.96f, 0.96f, 0.95f), smoothness: 0.25f);
        var yellowPaintMat = GetOrCreateMat("Road_Paint_Yellow.mat",
            new Color(0.95f, 0.78f, 0.10f), smoothness: 0.25f);
        var curbMat = GetOrCreateMat("Road_Curb_Concrete.mat",
            new Color(0.55f, 0.54f, 0.52f), smoothness: 0.15f);

        // Find or create root
        var existing = GameObject.Find("Tunis_Road_Network");
        if (existing != null) Undo.DestroyObjectImmediate(existing);

        var root = new GameObject("Tunis_Road_Network");
        Undo.RegisterCreatedObjectUndo(root, "Build Roads and Markings");

        // 1. Clock Tower Roundabout Roadway & Markings (Place du 14-Janvier)
        BuildRoundaboutRoadway(root.transform, asphaltMat, whitePaintMat, curbMat);

        // 2. Avenue Habib Bourguiba Dual Carriageways (North and South)
        BuildAvenueCarriageways(root.transform, asphaltMat, whitePaintMat, yellowPaintMat);

        // 3. Zebra Pedestrian Crossings
        BuildZebraCrossings(root.transform, whitePaintMat);

        EditorUtility.SetDirty(root);
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
        Debug.Log("<color=green>[TunisRoadMarkingsBuilder] Roads, lane markings, and zebra crosswalks successfully generated!</color>");
    }

    // -------------------------------------------------------------------------
    // 1. CLOCK TOWER ROUNDABOUT (Place du 14-Janvier)
    // -------------------------------------------------------------------------
    private static void BuildRoundaboutRoadway(Transform parent, Material asphaltMat, Material whitePaintMat, Material curbMat)
    {
        var roundRoot = new GameObject("ClockTower_Roundabout_Road");
        roundRoot.transform.SetParent(parent, false);

        int segments = 48;
        float innerR = 11.8f;
        float outerR = 27.5f;
        float midR = (innerR + outerR) * 0.5f;

        // Asphalt mesh for roundabout ring
        var roadMesh = new Mesh();
        roadMesh.name = "Roundabout_Asphalt_Mesh";

        var verts = new Vector3[segments * 2];
        var uvs = new Vector2[segments * 2];
        var tris = new int[segments * 6];

        for (int i = 0; i < segments; i++)
        {
            float angle = (i / (float)segments) * Mathf.PI * 2f;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);

            verts[i * 2] = new Vector3(cos * innerR, 0.04f, sin * innerR);
            verts[i * 2 + 1] = new Vector3(cos * outerR, 0.04f, sin * outerR);

            uvs[i * 2] = new Vector2(0f, i / 4f);
            uvs[i * 2 + 1] = new Vector2(1f, i / 4f);

            int next = (i + 1) % segments;
            int t = i * 6;
            tris[t + 0] = i * 2;
            tris[t + 1] = next * 2;
            tris[t + 2] = i * 2 + 1;

            tris[t + 3] = i * 2 + 1;
            tris[t + 4] = next * 2;
            tris[t + 5] = next * 2 + 1;
        }

        roadMesh.vertices = verts;
        roadMesh.uv = uvs;
        roadMesh.triangles = tris;
        roadMesh.RecalculateNormals();

        var roadObj = new GameObject("Roundabout_Asphalt_Surface");
        roadObj.transform.SetParent(roundRoot.transform, false);
        var mf = roadObj.AddComponent<MeshFilter>();
        var mr = roadObj.AddComponent<MeshRenderer>();
        mf.sharedMesh = roadMesh;
        mr.sharedMaterial = asphaltMat;
        var mc = roadObj.AddComponent<MeshCollider>();
        mc.sharedMesh = roadMesh;

        // Dashed Lane Markings on Roundabout (2 concentric dashed circular rings)
        float[] laneRadius = new float[] { innerR + (outerR - innerR) * 0.35f, innerR + (outerR - innerR) * 0.68f };
        for (int l = 0; l < laneRadius.Length; l++)
        {
            float r = laneRadius[l];
            int dashCount = 28;
            for (int d = 0; d < dashCount; d++)
            {
                // Each dash is ~2.5m long with 3.5m gap
                float a1 = (d / (float)dashCount) * Mathf.PI * 2f;
                float a2 = a1 + (1.2f / r);
                float am = (a1 + a2) * 0.5f;

                var dash = Prim(PrimitiveType.Cube, roundRoot.transform, $"Roundabout_Dash_{l}_{d}",
                    new Vector3(Mathf.Cos(am) * r, 0.055f, Mathf.Sin(am) * r),
                    new Vector3(2.2f, 0.015f, 0.22f), whitePaintMat,
                    Quaternion.Euler(0f, -am * Mathf.Rad2Deg + 90f, 0f));
            }
        }

        // Solid Outer White Border Ring
        int outerSegs = 36;
        for (int s = 0; s < outerSegs; s++)
        {
            float a = (s / (float)outerSegs) * Mathf.PI * 2f;
            // Leave gaps for avenue entrances
            float z = Mathf.Sin(a) * outerR;
            float x = Mathf.Cos(a) * outerR;
            if (x < -18f && Mathf.Abs(z) < 18f) continue; // Gap for Avenue Bourguiba entry

            var line = Prim(PrimitiveType.Cube, roundRoot.transform, $"Roundabout_OuterLine_{s}",
                new Vector3(x, 0.055f, z),
                new Vector3(outerR * Mathf.PI * 2f / outerSegs * 1.05f, 0.015f, 0.28f), whitePaintMat,
                Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f));
        }
    }

    // -------------------------------------------------------------------------
    // 2. AVENUE BOURGUIBA DUAL CARRIAGEWAYS
    // North Carriageway: Z = +7.8m to +17.6m (width 9.8m), flowing West
    // South Carriageway: Z = -17.6m to -7.8m (width 9.8m), flowing East
    // -------------------------------------------------------------------------
    private static void BuildAvenueCarriageways(Transform parent, Material asphaltMat, Material whitePaintMat, Material yellowPaintMat)
    {
        var aveRoads = new GameObject("AvenueBourguiba_Carriageways");
        aveRoads.transform.SetParent(parent, false);

        float startX = -26f;
        float endX = -320f;
        float length = Mathf.Abs(endX - startX);
        float centerX = (startX + endX) * 0.5f;

        float northZ = 12.7f;
        float southZ = -12.7f;
        float roadWidth = 9.8f;

        // North Road Surface
        var northRoad = Prim(PrimitiveType.Cube, aveRoads.transform, "Carriageway_North_Surface",
            new Vector3(centerX, 0.04f, northZ), new Vector3(length, 0.06f, roadWidth), asphaltMat);
        AddBoxCollider(northRoad);

        // South Road Surface
        var southRoad = Prim(PrimitiveType.Cube, aveRoads.transform, "Carriageway_South_Surface",
            new Vector3(centerX, 0.04f, southZ), new Vector3(length, 0.06f, roadWidth), asphaltMat);
        AddBoxCollider(southRoad);

        // Dashed Center Lane Dividers down both roadways (every 9m: 4.5m paint, 4.5m gap)
        for (float x = -30f; x >= -315f; x -= 9.0f)
        {
            // North dashed divider (dividing the 2 lanes)
            Prim(PrimitiveType.Cube, aveRoads.transform, $"Dash_North_{x}",
                new Vector3(x, 0.055f, northZ), new Vector3(4.5f, 0.015f, 0.20f), whitePaintMat);

            // South dashed divider
            Prim(PrimitiveType.Cube, aveRoads.transform, $"Dash_South_{x}",
                new Vector3(x, 0.055f, southZ), new Vector3(4.5f, 0.015f, 0.20f), whitePaintMat);
        }

        // Solid White Outer Edge Lines
        Prim(PrimitiveType.Cube, aveRoads.transform, "EdgeLine_North_Outer",
            new Vector3(centerX, 0.055f, northZ + (roadWidth * 0.5f) - 0.15f),
            new Vector3(length, 0.015f, 0.22f), whitePaintMat);
        Prim(PrimitiveType.Cube, aveRoads.transform, "EdgeLine_North_Inner",
            new Vector3(centerX, 0.055f, northZ - (roadWidth * 0.5f) + 0.15f),
            new Vector3(length, 0.015f, 0.22f), whitePaintMat);

        Prim(PrimitiveType.Cube, aveRoads.transform, "EdgeLine_South_Outer",
            new Vector3(centerX, 0.055f, southZ - (roadWidth * 0.5f) + 0.15f),
            new Vector3(length, 0.015f, 0.22f), whitePaintMat);
        Prim(PrimitiveType.Cube, aveRoads.transform, "EdgeLine_South_Inner",
            new Vector3(centerX, 0.055f, southZ + (roadWidth * 0.5f) - 0.15f),
            new Vector3(length, 0.015f, 0.22f), whitePaintMat);
    }

    // -------------------------------------------------------------------------
    // 3. ZEBRA PEDESTRIAN CROSSWALKS
    // -------------------------------------------------------------------------
    private static void BuildZebraCrossings(Transform parent, Material whitePaintMat)
    {
        var crossRoot = new GameObject("Pedestrian_Crosswalks");
        crossRoot.transform.SetParent(parent, false);

        // Key crossing locations along Avenue Bourguiba connecting promenade to sidewalks:
        // - At Memorial Plaza mouth: X = -38m
        // - Midway near Ministry of Interior: X = -110m
        // - Near Rue Hedi Nouira cross: X = -180m
        // - In front of Hotel Africa: X = -250m
        float[] crossX = new float[] { -38f, -110f, -180f, -250f };

        foreach (float cx in crossX)
        {
            // North Roadway Crosswalk (from Z = 7.8m to 17.6m)
            BuildZebraStripeSet(crossRoot.transform, cx, 12.7f, 9.6f, whitePaintMat);

            // South Roadway Crosswalk (from Z = -17.6m to -7.8m)
            BuildZebraStripeSet(crossRoot.transform, cx, -12.7f, 9.6f, whitePaintMat);
        }
    }

    private static void BuildZebraStripeSet(Transform parent, float x, float centerZ, float width, Material paintMat)
    {
        int stripeCount = 12;
        float step = width / stripeCount;
        float startZ = centerZ - (width * 0.5f) + (step * 0.5f);

        for (int i = 0; i < stripeCount; i++)
        {
            float z = startZ + (i * step);
            // Zebra stripe is 3.5m long across the road, 0.45m wide
            Prim(PrimitiveType.Cube, parent, $"ZebraStripe_{x}_{i}",
                new Vector3(x, 0.058f, z), new Vector3(3.6f, 0.016f, 0.45f), paintMat);
        }
    }

    // -------------------------------------------------------------------------
    // HELPERS
    // -------------------------------------------------------------------------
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

    private static void AddBoxCollider(GameObject obj)
    {
        var bc = obj.AddComponent<BoxCollider>();
        bc.size = Vector3.one;
    }

    private static Material GetOrCreateMat(string fileName, Color color, float smoothness, float metallic = 0f)
    {
        string path = RoadDir + fileName;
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
