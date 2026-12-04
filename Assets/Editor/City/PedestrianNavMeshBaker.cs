using System.Collections.Generic;
using Tunisia.World.City;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Tunisia.EditorTools.City
{
    /// Bakes the pedestrian NavMesh from the generated city: sidewalks, plazas, kerbs and Medina
    /// alleys are walkable; asphalt is the expensive "Road" area (people cross, but prefer the
    /// pavement); buildings and landmarks block. The data is loaded at runtime by a NavMeshSurface
    /// on the CitySimulation object.
    public static class PedestrianNavMeshBaker
    {
        public const string DataPath = "Assets/Generated/City/TunisCity_PedestrianNavMesh.asset";
        public const string CrossingsPath = "Assets/Generated/City/TunisCity_Crossings.asset";
        public const int RoadArea = 3, CrossingArea = 4;
        /// Open asphalt is expensive and zebra crossings nearly free, so people walk to the
        /// crossing instead of cutting across the carriageway.
        public const float RoadCost = 12f, CrossingCost = 1.5f;
        const string CityRoot = "TunisCentreVille";

        [MenuItem("Tunisia/City/Bake Pedestrian NavMesh", false, 122)]
        public static void BakeMenu() => Bake();

        /// Keeps the crossings of a city build for later bakes.
        public static void SaveCrossings(List<Vector4> crossings)
        {
            var set = AssetDatabase.LoadAssetAtPath<CrossingSet>(CrossingsPath);
            if (set == null) { set = ScriptableObject.CreateInstance<CrossingSet>(); AssetDatabase.CreateAsset(set, CrossingsPath); }
            set.crossings = new List<Vector4>(crossings);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
        }

        /// A box over each zebra crossing, a little wider than the road so it meets both kerbs.
        public static void CrossingBox(Vector4 c, out Vector3 centre, out Quaternion rotation, out Vector3 size)
        {
            centre = new Vector3(c.x, 0f, c.y);
            rotation = Quaternion.Euler(0f, c.z, 0f);
            size = new Vector3(c.w * 2f + 1.5f, 3f, StreetMesher.ZebraHalfLength * 2f + 0.4f);
        }

        public static NavMeshData Bake()
        {
            EnsureRoadArea();
            var root = GameObject.Find(CityRoot);
            if (root == null) { Debug.LogError("[TunisCity] Build the city before baking the NavMesh."); return null; }

            var sources = new List<NavMeshBuildSource>();
            var temp = new List<Mesh>();
            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            bool first = true;
            try
            {
                // Ground: one source per submesh, so asphalt can get its own area.
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!mf.name.StartsWith("Ground_") || mf.sharedMesh == null) continue;
                    var mr = mf.GetComponent<MeshRenderer>();
                    var mesh = mf.sharedMesh;
                    for (int s = 0; s < mesh.subMeshCount; s++)
                    {
                        var sub = ExtractSubmesh(mesh, s);
                        temp.Add(sub);
                        string mat = mr != null && s < mr.sharedMaterials.Length && mr.sharedMaterials[s] != null ? mr.sharedMaterials[s].name : "";
                        sources.Add(new NavMeshBuildSource
                        {
                            shape = NavMeshBuildSourceShape.Mesh, sourceObject = sub,
                            transform = mf.transform.localToWorldMatrix, area = AreaForMaterial(mat)
                        });
                    }
                    var b = mr != null ? mr.bounds : new Bounds(mf.transform.position, Vector3.one);
                    if (first) { bounds = b; first = false; } else bounds.Encapsulate(b);
                }

                // Buildings and landmarks block (their colliders, marked not walkable so roofs stay out).
                foreach (var col in root.GetComponentsInChildren<Collider>(true))
                {
                    if (col.name.StartsWith("Ground_") || !(col is MeshCollider mc) || mc.sharedMesh == null) continue;
                    sources.Add(new NavMeshBuildSource
                    {
                        shape = NavMeshBuildSourceShape.Mesh, sourceObject = mc.sharedMesh,
                        transform = mc.transform.localToWorldMatrix, area = 1
                    });
                }

                // Zebra crossings: cheap strips across the expensive asphalt.
                var set = AssetDatabase.LoadAssetAtPath<CrossingSet>(CrossingsPath);
                if (set == null || set.crossings.Count == 0)
                    Debug.LogWarning("[TunisCity] No zebra crossings saved: rebuild the city so pedestrians use them.");
                else
                    foreach (var c in set.crossings)
                    {
                        CrossingBox(c, out var centre, out var rot, out var size);
                        sources.Add(new NavMeshBuildSource
                        {
                            shape = NavMeshBuildSourceShape.ModifierBox, size = size,
                            transform = Matrix4x4.TRS(centre, rot, Vector3.one), area = CrossingArea
                        });
                    }

                var settings = NavMesh.GetSettingsByID(0);
                settings.agentRadius = 0.35f;
                settings.agentHeight = 1.8f;
                settings.agentClimb = 0.25f;     // kerbs are 15 cm
                settings.agentSlope = 30f;
                settings.overrideVoxelSize = true;
                settings.voxelSize = 0.175f;   // two voxels per agent radius; finer meshes exhaust the path search on long routes
                settings.overrideTileSize = true;
                settings.tileSize = 1024;
                settings.minRegionArea = 4f;
                bounds.Expand(new Vector3(2f, 20f, 2f));

                var data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
                data.name = "TunisCity_PedestrianNavMesh";
                var existing = AssetDatabase.LoadAssetAtPath<NavMeshData>(DataPath);
                if (existing != null) AssetDatabase.DeleteAsset(DataPath);
                AssetDatabase.CreateAsset(data, DataPath);
                AssetDatabase.SaveAssets();
                AttachToScene(data);
                Debug.Log($"[TunisCity] Pedestrian NavMesh baked from {sources.Count} sources.");
                return data;
            }
            finally
            {
                foreach (var m in temp) Object.DestroyImmediate(m);
            }
        }

        static int AreaForMaterial(string material) => material.Contains("Asphalt") || material.Contains("Marking") ? RoadArea : 0;

        static Mesh ExtractSubmesh(Mesh mesh, int submesh)
        {
            var sub = new Mesh { indexFormat = mesh.indexFormat, hideFlags = HideFlags.DontSave };
            sub.vertices = mesh.vertices;
            sub.SetTriangles(mesh.GetTriangles(submesh), 0);
            return sub;
        }

        /// Loads the baked data through a NavMeshSurface (it adds the data on enable).
        static void AttachToScene(NavMeshData data)
        {
            var sim = GameObject.Find("CitySimulation");
            if (sim == null) { Debug.LogWarning("[TunisCity] No CitySimulation object; run Set Up Clock, Sun and POIs."); return; }
            var surface = sim.GetComponent<NavMeshSurface>();
            if (surface == null) surface = sim.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;   // never baked from here; the data comes from Bake()
            surface.navMeshData = data;
            surface.enabled = false; surface.enabled = true;   // reload
            EditorUtility.SetDirty(surface);
            EditorSceneManager.MarkSceneDirty(sim.scene);
        }

        /// Names NavMesh area 3 "Road" (expensive) and area 4 "Crossing" (cheap) in
        /// Project Settings > Navigation > Areas.
        public static void EnsureRoadArea()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var areas = so.FindProperty("areas");
            bool changed = SetArea(areas, RoadArea, "Road", RoadCost) | SetArea(areas, CrossingArea, "Crossing", CrossingCost);
            if (!changed) return;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        static bool SetArea(SerializedProperty areas, int index, string name, float cost)
        {
            var a = areas.GetArrayElementAtIndex(index);
            if (a.FindPropertyRelative("name").stringValue == name && Mathf.Approximately(a.FindPropertyRelative("cost").floatValue, cost)) return false;
            a.FindPropertyRelative("name").stringValue = name;
            a.FindPropertyRelative("cost").floatValue = cost;
            return true;
        }
    }
}
