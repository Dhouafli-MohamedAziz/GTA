using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

[System.Serializable]
public class StyleZone
{
    public string name = "Zone";
    public double latitude;
    public double longitude;
    public float radiusMeters = 60f;
    public Material styleMaterial;
    public int heightFloors = 6;
}

/// Builds the Medina from an Overpass (OpenStreetMap) JSON export:
///  - buildings are extruded from their footprints with diverse procedural facades
///  - alleys and streets become flat ribbons with cobblestone UVs
///  - a NavMesh is baked on the streets only, so pedestrians stay on them
public class MedinaBuilder : MonoBehaviour
{
    [Header("Data")]
    public TextAsset overpassJson;
    public double originLat = 36.7983;
    public double originLon = 10.1714;
    public bool buildOnStart;

    [Header("Materials")]
    public Material[] wallMaterials;
    public Material roofMaterial;
    public Material roadMaterial;
    public Material pavementMaterial;
    public Material groundMaterial;

    [Header("Buildings")]
    public float floorHeight = 3.2f;
    public Vector2 randomHeightRange = new Vector2(6f, 10f);
    public float textureTileSize = 3.2f;   // meters per texture repeat

    [Header("Downtown & Medina")]
    public bool downtownMode = true;
    public double medinaCenterLat = 36.7983;
    public double medinaCenterLon = 10.1714;
    public float medinaRadius = 250f;
    public float medinaTransitionWidth = 350f;
    public Vector2 downtownHeightRange = new Vector2(15f, 28f);

    [Header("Style Zones")]
    public List<StyleZone> styleZones = new List<StyleZone>();

    [Header("Roads")]
    public float roadY = 0.02f;
    public bool bakeNavMesh = true;

    Transform buildingsRoot, roadsRoot;
    [HideInInspector] public float minX, maxX, minZ, maxZ;

    void Start()
    {
        if (buildOnStart) Build();
    }

    void EnsureDefaults()
    {
        if (overpassJson == null)
        {
            overpassJson = Resources.Load<TextAsset>("medina");
#if UNITY_EDITOR
            if (overpassJson == null)
            {
                overpassJson = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/medina.json");
            }
#endif
        }

        if (wallMaterials == null || wallMaterials.Length == 0)
        {
#if UNITY_EDITOR
            var f1 = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Facades/Colonial_BeauxArts_Facade.mat")
                     ?? UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Facades/Mat_Colonial.mat");
            var f2 = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Facades/Modern_DarkGlass_Facade.mat")
                     ?? UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Facades/Mat_Modern.mat");
            var f3 = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Facades/Brown_BandedConcrete_Facade.mat")
                     ?? UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Facades/Mat_Haussmann.mat");
            var f4 = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Facades/White_ArtDeco_Facade.mat")
                     ?? UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Facades/Mat_Medina.mat");
            if (f1 != null && f2 != null && f3 != null && f4 != null)
            {
                wallMaterials = new[] { f1, f2, f3, f4 };
            }
#endif
            if (wallMaterials == null || wallMaterials.Length == 0)
            {
                Debug.LogWarning("[MedinaBuilder] wallMaterials is empty! Please assign materials or run Tunisia > Generate Facade Materials.");
                wallMaterials = new[] { CreateFallbackMaterial("Medina_Wall_Plaster", new Color(0.95f, 0.94f, 0.90f), 0.85f) };
            }
        }

        if (roofMaterial == null) roofMaterial = CreateFallbackMaterial("Medina_Roof_Terracotta", new Color(0.76f, 0.52f, 0.38f), 0.7f);
#if UNITY_EDITOR
        if (roadMaterial == null) roadMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Materials/Mat_Road.mat");
        if (pavementMaterial == null) pavementMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Materials/Mat_Pavement.mat");
        if (groundMaterial == null) groundMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Materials/Mat_Ground.mat");
#endif
        if (roadMaterial == null) roadMaterial = CreateFallbackMaterial("Medina_Road_Asphalt", new Color(0.22f, 0.22f, 0.23f), 0.9f);
        if (groundMaterial == null) groundMaterial = CreateFallbackMaterial("Medina_Ground_Pavement", new Color(0.72f, 0.70f, 0.66f), 0.9f);
        if (pavementMaterial == null) pavementMaterial = groundMaterial;
    }

    Material CreateFallbackMaterial(string name, Color color, float roughness = 0.8f)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Diffuse");
        Material mat = new Material(shader) { name = name };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        else if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 1f - roughness);
        return mat;
    }

    [ContextMenu("Build")]
    public void Build()
    {
        EnsureDefaults();
        if (overpassJson == null)
        {
            Debug.LogError("[MedinaBuilder] No overpassJson assigned or found in Assets/medina.json!");
            return;
        }

        Clear();
        GeoUtils.SetOrigin(originLat, originLon);
        minX = minZ = float.MaxValue;
        maxX = maxZ = float.MinValue;

        buildingsRoot = new GameObject("Buildings").transform;
        buildingsRoot.SetParent(transform, false);
        roadsRoot = new GameObject("Roads").transform;
        roadsRoot.SetParent(transform, false);

        var root = JObject.Parse(overpassJson.text);
        foreach (var el in root["elements"])
        {
            if ((string)el["type"] != "way" || el["geometry"] == null) continue;
            var tags = el["tags"] as JObject;
            if (tags == null) continue;

            long id = (long)el["id"];
            var pts = ReadPoints(el["geometry"]);

            if (tags["building"] != null) BuildBuilding(id, pts, tags);
            else if (tags["highway"] != null) BuildRoad(id, pts, (string)tags["highway"]);
        }

        CreateGround();

        if (bakeNavMesh)
        {
            var surface = roadsRoot.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
        }
    }

    void Clear()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var c = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
        }
    }

    List<Vector2> ReadPoints(JToken geometry)
    {
        var list = new List<Vector2>();
        foreach (var g in geometry)
        {
            if (g == null || g.Type != JTokenType.Object || g["lat"] == null || g["lon"] == null)
                continue;

            Vector3 w = GeoUtils.ToWorld((double)g["lat"], (double)g["lon"]);
            list.Add(new Vector2(w.x, w.z));
            minX = Mathf.Min(minX, w.x); maxX = Mathf.Max(maxX, w.x);
            minZ = Mathf.Min(minZ, w.z); maxZ = Mathf.Max(maxZ, w.z);
        }
        return list;
    }

    // ---------------------------------------------------------------- buildings

    void BuildBuilding(long id, List<Vector2> p, JObject tags)
    {
        if (p.Count > 1 && Vector2.Distance(p[0], p[p.Count - 1]) < 0.01f) p.RemoveAt(p.Count - 1);
        if (p.Count < 3) return;
        if (SignedArea(p) < 0f) p.Reverse();   // make counter-clockwise

        // The closest matching zone wins when landmark areas overlap.
        StyleZone matchedZone = null;
        float matchedZoneDistance = float.MaxValue;
        if (p != null && p.Count > 0 && styleZones != null && styleZones.Count > 0)
        {
            Vector2 center = Vector2.zero;
            for (int i = 0; i < p.Count; i++) center += p[i];
            center /= p.Count;

            foreach (var zone in styleZones)
            {
                if (zone == null) continue;
                Vector3 zoneWorld = GeoUtils.ToWorld(zone.latitude, zone.longitude);
                float dist = Vector2.Distance(center, new Vector2(zoneWorld.x, zoneWorld.z));
                if (dist <= zone.radiusMeters && dist < matchedZoneDistance)
                {
                    matchedZone = zone;
                    matchedZoneDistance = dist;
                }
            }
        }

        float h = (matchedZone != null && matchedZone.heightFloors > 0)
            ? (matchedZone.heightFloors * floorHeight)
            : GetHeight(id, tags, p);

        float t = textureTileSize;

        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var wallTris = new List<int>();
        var roofTris = new List<int>();

        for (int i = 0; i < p.Count; i++)
        {
            Vector2 a = p[i], b = p[(i + 1) % p.Count];
            float len = Vector2.Distance(a, b);
            if (len < 0.05f) continue;
            int s = verts.Count;
            verts.Add(new Vector3(a.x, 0, a.y)); uvs.Add(new Vector2(0, 0));
            verts.Add(new Vector3(a.x, h, a.y)); uvs.Add(new Vector2(0, h / t));
            verts.Add(new Vector3(b.x, h, b.y)); uvs.Add(new Vector2(len / t, h / t));
            verts.Add(new Vector3(b.x, 0, b.y)); uvs.Add(new Vector2(len / t, 0));
            wallTris.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 });
        }

        int roofStart = verts.Count;
        foreach (var v in p)
        {
            verts.Add(new Vector3(v.x, h, v.y));
            uvs.Add(v / t);
        }
        foreach (int idx in Triangulate(p)) roofTris.Add(roofStart + idx);

        var mesh = new Mesh { name = "Building_" + id };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(wallTris, 0);
        mesh.SetTriangles(roofTris, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        // Select wall material (StyleZone or cyclic default)
        Material selectedWallMat = null;
        if (matchedZone != null && matchedZone.styleMaterial != null)
        {
            selectedWallMat = matchedZone.styleMaterial;
        }
        else if (wallMaterials != null && wallMaterials.Length > 0)
        {
            int index = (int)(System.Math.Abs(id) % wallMaterials.Length);
            selectedWallMat = wallMaterials[index];
        }

        if (selectedWallMat == null)
        {
            Debug.LogWarning("[MedinaBuilder] wallMaterials array is empty! Assign materials or run Tunisia > Generate Facade Materials.");
            selectedWallMat = CreateFallbackMaterial("Medina_Wall_Plaster", new Color(0.95f, 0.94f, 0.90f), 0.85f);
        }

        string label = tags["name"] != null ? (string)tags["name"] : "Building_" + id;
        var go = new GameObject(label);
        go.transform.SetParent(buildingsRoot, false);
        go.isStatic = true;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = new[] { selectedWallMat, roofMaterial };
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
    }

    float GetHeight(long id, JObject tags, List<Vector2> p)
    {
        if (tags["height"] != null &&
            float.TryParse(((string)tags["height"]).Replace("m", "").Trim(),
                NumberStyles.Float, CultureInfo.InvariantCulture, out var h) && h > 1f)
            return h;

        if (tags["building:levels"] != null &&
            float.TryParse((string)tags["building:levels"],
                NumberStyles.Float, CultureInfo.InvariantCulture, out var lv) && lv > 0f)
            return lv * floorHeight;

        var rng = new System.Random((int)(id % int.MaxValue));
        float randomValue = (float)rng.NextDouble();
        float medinaHeight = Mathf.Lerp(randomHeightRange.x, randomHeightRange.y, randomValue);

        if (downtownMode && p != null && p.Count > 0)
        {
            Vector2 center = Vector2.zero;
            for (int i = 0; i < p.Count; i++) center += p[i];
            center /= p.Count;

            Vector3 medinaWorld = GeoUtils.ToWorld(medinaCenterLat, medinaCenterLon);
            float distanceFromMedina = Vector2.Distance(center, new Vector2(medinaWorld.x, medinaWorld.z));
            float downtownBlend = distanceFromMedina <= medinaRadius
                ? 0f
                : medinaTransitionWidth <= 0f
                    ? 1f
                    : Mathf.InverseLerp(medinaRadius, medinaRadius + medinaTransitionWidth, distanceFromMedina);
            float downtownHeight = Mathf.Lerp(downtownHeightRange.x, downtownHeightRange.y, randomValue);
            return Mathf.Lerp(medinaHeight, downtownHeight, downtownBlend);
        }

        return medinaHeight;
    }

    static float SignedArea(List<Vector2> p)
    {
        float a = 0f;
        for (int i = 0; i < p.Count; i++)
        {
            Vector2 c = p[i], n = p[(i + 1) % p.Count];
            a += c.x * n.y - n.x * c.y;
        }
        return a * 0.5f;
    }

    // Ear clipping for a counter-clockwise polygon. Returns clockwise triangles (Unity front faces).
    static List<int> Triangulate(List<Vector2> p)
    {
        var idx = new List<int>();
        for (int i = 0; i < p.Count; i++) idx.Add(i);
        var tris = new List<int>();
        int guard = 0;

        while (idx.Count > 3 && guard++ < 10000)
        {
            bool clipped = false;
            for (int i = 0; i < idx.Count; i++)
            {
                int ia = idx[(i + idx.Count - 1) % idx.Count];
                int ib = idx[i];
                int ic = idx[(i + 1) % idx.Count];
                Vector2 a = p[ia], b = p[ib], c = p[ic];

                if (Cross(b - a, c - b) <= 0f) continue;   // reflex corner

                bool inside = false;
                for (int j = 0; j < idx.Count; j++)
                {
                    int k = idx[j];
                    if (k == ia || k == ib || k == ic) continue;
                    if (PointInTriangle(p[k], a, b, c)) { inside = true; break; }
                }
                if (inside) continue;

                tris.Add(ia); tris.Add(ic); tris.Add(ib);
                idx.RemoveAt(i);
                clipped = true;
                break;
            }
            if (!clipped) break;   // degenerate polygon, give up cleanly
        }
        if (idx.Count == 3) { tris.Add(idx[0]); tris.Add(idx[2]); tris.Add(idx[1]); }
        return tris;
    }

    static float Cross(Vector2 a, Vector2 b) { return a.x * b.y - a.y * b.x; }

    static bool PointInTriangle(Vector2 pt, Vector2 a, Vector2 b, Vector2 c)
    {
        return Cross(b - a, pt - a) >= 0f && Cross(c - b, pt - b) >= 0f && Cross(a - c, pt - c) >= 0f;
    }

    // -------------------------------------------------------------------- roads

    static float RoadWidth(string type)
    {
        switch (type)
        {
            case "pedestrian": return 3.5f;
            case "footway":
            case "path":
            case "steps": return 2.2f;
            case "service": return 3.0f;
            case "residential":
            case "living_street": return 4.0f;
            case "tertiary":
            case "secondary": return 7f;
            case "primary": return 9f;
            default: return 3.0f;
        }
    }

    void BuildRoad(long id, List<Vector2> p, string type)
    {
        if (p.Count < 2) return;
        float width = RoadWidth(type);
        float t = textureTileSize;

        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        float dist = 0f;

        for (int i = 0; i < p.Count; i++)
        {
            Vector2 dir = Vector2.zero;
            if (i > 0) dir += (p[i] - p[i - 1]).normalized;
            if (i < p.Count - 1) dir += (p[i + 1] - p[i]).normalized;
            if (dir.sqrMagnitude < 1e-6f) dir = Vector2.up;
            dir.Normalize();

            Vector2 right = new Vector2(dir.y, -dir.x);
            Vector2 l = p[i] - right * width * 0.5f;
            Vector2 r = p[i] + right * width * 0.5f;

            if (i > 0) dist += Vector2.Distance(p[i], p[i - 1]);

            verts.Add(new Vector3(l.x, roadY, l.y)); uvs.Add(new Vector2(0, dist / t));
            verts.Add(new Vector3(r.x, roadY, r.y)); uvs.Add(new Vector2(width / t, dist / t));

            if (i < p.Count - 1)
            {
                int a = i * 2, b = (i + 1) * 2;
                tris.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
            }
        }

        var mesh = new Mesh { name = "Road_" + id };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        var normals = new Vector3[verts.Count];
        for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
        mesh.normals = normals;
        mesh.RecalculateBounds();

        var go = new GameObject(type + "_" + id);
        go.transform.SetParent(roadsRoot, false);
        go.isStatic = true;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        bool isPedestrianSurface = type == "pedestrian" || type == "footway" ||
                                   type == "path" || type == "steps";
        go.AddComponent<MeshRenderer>().sharedMaterial = isPedestrianSurface
            ? pavementMaterial
            : roadMaterial;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
    }

    // ------------------------------------------------------------------- ground

    void CreateGround()
    {
        if (minX > maxX) return;   // nothing was loaded
        var g = GameObject.CreatePrimitive(PrimitiveType.Plane);
        g.name = "Ground";
        g.transform.SetParent(transform, false);
        float w = (maxX - minX) + 40f;
        float d = (maxZ - minZ) + 40f;
        g.transform.position = new Vector3((minX + maxX) * 0.5f, 0f, (minZ + maxZ) * 0.5f);
        g.transform.localScale = new Vector3(w / 10f, 1f, d / 10f);
        if (groundMaterial) g.GetComponent<Renderer>().sharedMaterial = groundMaterial;
    }
}
