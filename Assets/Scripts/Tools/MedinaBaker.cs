using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Tunisia.Tools
{
    public static class MedinaBaker
    {
        const string BakedFolder = "Assets/Baked";
        const string CityMeshesFolder = BakedFolder + "/CityMeshes";
        const string BuildingsFolder = CityMeshesFolder + "/Buildings";
        const string RoadsFolder = CityMeshesFolder + "/Roads";

        [MenuItem("Tunisia/2 Save City Meshes As Assets", false, 2)]
        public static void SaveCityMeshesAsAssets()
        {
            if (!TryGetCity(out var builder, out var buildings, out var roads))
                return;

            EnsureFolders();

            int savedCount = 0;
            int existingCount = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                BakeRoot(buildings, BuildingsFolder, ref savedCount, ref existingCount);
                BakeRoot(roads, RoadsFolder, ref savedCount, ref existingCount);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(builder.gameObject.scene);
            EditorSceneManager.SaveScene(builder.gameObject.scene);
            Debug.Log($"[MedinaBaker] Saved {savedCount} city meshes as assets. {existingCount} meshes were already assets.");
        }

        [MenuItem("Tunisia/3 Add NavMesh Surface To Roads", false, 3)]
        public static void AddNavMeshSurfaceToRoads()
        {
            if (!TryGetCity(out var builder, out _, out var roads))
                return;

            var surface = roads.GetComponent<NavMeshSurface>();
            if (surface == null)
                surface = Undo.AddComponent<NavMeshSurface>(roads.gameObject);
            else
                Undo.RecordObject(surface, "Configure road NavMesh surface");

            surface.agentTypeID = 0;
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~0;
            surface.defaultArea = 0;
            surface.ignoreNavMeshAgent = true;
            surface.ignoreNavMeshObstacle = true;
            surface.overrideTileSize = false;
            surface.overrideVoxelSize = false;
            surface.buildHeightMesh = false;

            EditorUtility.SetDirty(surface);
            EditorSceneManager.MarkSceneDirty(builder.gameObject.scene);
            EditorSceneManager.SaveScene(builder.gameObject.scene);
            Selection.activeGameObject = roads.gameObject;
            EditorGUIUtility.PingObject(roads.gameObject);

            Debug.Log("[MedinaBaker] Road-only NavMeshSurface configured. Select Roads, click Bake in its Inspector, then verify blue appears only on streets.");
        }

        [MenuItem("Tunisia/Validate M1 Step 1.10 Setup", false, 10)]
        public static void ValidateSetup()
        {
            if (!TryGetCity(out _, out var buildings, out var roads))
                return;

            int embeddedMeshes = CountEmbeddedMeshes(buildings) + CountEmbeddedMeshes(roads);
            var surface = roads.GetComponent<NavMeshSurface>();
            bool surfaceReady = surface != null &&
                                surface.agentTypeID == 0 &&
                                surface.collectObjects == CollectObjects.Children &&
                                surface.useGeometry == NavMeshCollectGeometry.PhysicsColliders;

            if (embeddedMeshes == 0 && surfaceReady)
                Debug.Log("[MedinaBaker] M1 step 1.10 setup validation passed.");
            else
                Debug.LogError($"[MedinaBaker] M1 step 1.10 setup validation failed. Embedded meshes: {embeddedMeshes}, road surface ready: {surfaceReady}.");

            if (surfaceReady && surface.navMeshData == null)
                Debug.LogWarning("[MedinaBaker] Setup is complete, but the road NavMesh still needs to be baked in the Roads Inspector.");
        }

        static void BakeRoot(Transform root, string targetFolder, ref int savedCount, ref int existingCount)
        {
            var filters = root.GetComponentsInChildren<MeshFilter>(true)
                .Where(filter => filter.sharedMesh != null)
                .OrderBy(filter => GetHierarchyPath(filter.transform))
                .ToArray();
            var duplicateNames = new Dictionary<string, int>();

            foreach (var filter in filters)
            {
                var sourceMesh = filter.sharedMesh;
                if (!string.IsNullOrEmpty(AssetDatabase.GetAssetPath(sourceMesh)))
                {
                    existingCount++;
                    continue;
                }

                string baseName = SanitizeFileName(sourceMesh.name);
                if (string.IsNullOrEmpty(baseName))
                    baseName = SanitizeFileName(filter.name);

                duplicateNames.TryGetValue(baseName, out int duplicateIndex);
                duplicateNames[baseName] = duplicateIndex + 1;
                string assetName = duplicateIndex == 0 ? baseName : $"{baseName}_{duplicateIndex + 1}";
                string assetPath = $"{targetFolder}/{assetName}.asset";

                var bakedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
                if (bakedMesh == null)
                {
                    bakedMesh = Object.Instantiate(sourceMesh);
                    bakedMesh.name = sourceMesh.name;
                    bakedMesh.hideFlags = HideFlags.None;
                    AssetDatabase.CreateAsset(bakedMesh, assetPath);
                }
                else
                {
                    EditorUtility.CopySerialized(sourceMesh, bakedMesh);
                    bakedMesh.name = sourceMesh.name;
                    EditorUtility.SetDirty(bakedMesh);
                }

                Undo.RecordObject(filter, "Assign baked city mesh");
                filter.sharedMesh = bakedMesh;
                EditorUtility.SetDirty(filter);

                foreach (var collider in filter.GetComponents<MeshCollider>())
                {
                    if (collider.sharedMesh != sourceMesh)
                        continue;

                    Undo.RecordObject(collider, "Assign baked city collision mesh");
                    collider.sharedMesh = bakedMesh;
                    EditorUtility.SetDirty(collider);
                }

                savedCount++;
            }
        }

        static int CountEmbeddedMeshes(Transform root)
        {
            return root.GetComponentsInChildren<MeshFilter>(true)
                .Count(filter => filter.sharedMesh != null &&
                                 string.IsNullOrEmpty(AssetDatabase.GetAssetPath(filter.sharedMesh)));
        }

        static bool TryGetCity(out MedinaBuilder builder, out Transform buildings, out Transform roads)
        {
            builder = null;
            buildings = null;
            roads = null;

            if (Application.isPlaying)
            {
                Debug.LogError("[MedinaBaker] Stop Play mode before changing baked city assets.");
                return false;
            }

            builder = Object.FindAnyObjectByType<MedinaBuilder>(FindObjectsInactive.Include);
            if (builder == null)
            {
                Debug.LogError("[MedinaBaker] No MedinaBuilder was found in the active scene.");
                return false;
            }

            buildings = builder.transform.Find("Buildings");
            roads = builder.transform.Find("Roads");
            if (buildings == null || roads == null)
            {
                Debug.LogError("[MedinaBaker] Build the city before baking. Buildings or Roads is missing.");
                return false;
            }

            return true;
        }

        static string GetHierarchyPath(Transform transform)
        {
            var names = new Stack<string>();
            while (transform != null)
            {
                names.Push(transform.name);
                transform = transform.parent;
            }
            return string.Join("/", names);
        }

        static string SanitizeFileName(string fileName)
        {
            foreach (char invalidCharacter in Path.GetInvalidFileNameChars())
                fileName = fileName.Replace(invalidCharacter, '_');
            return fileName.Trim();
        }

        static void EnsureFolders()
        {
            EnsureFolder("Assets", "Baked");
            EnsureFolder(BakedFolder, "CityMeshes");
            EnsureFolder(CityMeshesFolder, "Buildings");
            EnsureFolder(CityMeshesFolder, "Roads");
        }

        static void EnsureFolder(string parent, string child)
        {
            string path = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
