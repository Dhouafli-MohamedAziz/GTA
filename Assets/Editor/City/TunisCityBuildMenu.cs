using System.Collections.Generic;
using System.IO;
using Tunisia.World.City;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Tunisia.EditorTools.City
{
    /// Tunisia ▸ City menu: builds the whole Tunis centre-ville and applies the GTA look.
    public static class TunisCityBuildMenu
    {
        public const string JsonPath = "Assets/tunis_centreville.json";
        public const string MeshFolder = "Assets/Generated/City/Meshes";
        public const string RootName = "TunisCentreVille";
        static readonly string[] LegacyRoots = { "MedinaCity", "ClockTower", "AvenueBourguiba", "Tunis_Streetscape_Props" };

        [MenuItem("Tunisia/City/Build Tunis Centre-Ville (GTA)", false, 100)]
        public static void BuildMenu() => Build(false);

        [MenuItem("Tunisia/City/Rebuild Textures + Centre-Ville", false, 101)]
        public static void RebuildAllMenu() => Build(true);

        [MenuItem("Tunisia/City/Apply GTA Look (Light + Post)", false, 120)]
        public static void LookMenu() => CityLook.Apply();

        public static CityStats Build(bool regenerateTextures)
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(JsonPath);
            if (json == null) { Debug.LogError($"[TunisCity] Missing {JsonPath}. See Assets/Data/OSM_EXPORT.md."); return null; }

            var sw = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                var mats = CityMaterialLibrary.Ensure(regenerateTextures);
                const string setPath = "Assets/Generated/City/CityMaterialSet.asset";
                var set = AssetDatabase.LoadAssetAtPath<CityMaterialSet>(setPath);
                if (set == null) { set = ScriptableObject.CreateInstance<CityMaterialSet>(); AssetDatabase.CreateAsset(set, setPath); }
                set.materials = mats;
                EditorUtility.SetDirty(set);

                var old = GameObject.Find(RootName);
                if (old != null) Object.DestroyImmediate(old);
                foreach (var name in LegacyRoots)
                {
                    var go = GameObject.Find(name);
                    if (go != null) { go.SetActive(false); EditorUtility.SetDirty(go); }
                }

                ResetMeshFolder();
                var store = new MeshStore();
                var root = new GameObject(RootName);
                root.isStatic = true;
                var ctx = new CityContext
                {
                    Root = root.transform,
                    Mat = m => mats[(int)m],
                    MaterialSet = set,
                    Persist = store.Add,
                    Progress = (msg, p) => EditorUtility.DisplayProgressBar("Tunis Centre-Ville", msg, p)
                };
                var stats = TunisCityGenerator.Build(json.text, ctx);
                EditorUtility.DisplayProgressBar("Tunis Centre-Ville", "Saving meshes", 0.97f);
                store.Flush();

                PlaceMemorial(root.transform, stats.MemorialSpot);
                DisableStaticBatching(root);
                CitySimulationSetup.SavePoiDatabase(stats.Pois);
                CitySimulationSetup.SaveStreetLights(stats.StreetLights);
                CitySimulationSetup.SaveParking(stats.Parking);
                CitySimulationSetup.SaveCanopies(stats.Canopies);
                PedestrianNavMeshBaker.SaveCrossings(stats.Crossings);
                CitySimulationSetup.SaveLaneGraph(json.text);
                CitySimulationSetup.EnsureSceneObjects();
                EditorUtility.DisplayProgressBar("Tunis Centre-Ville", "Baking the pedestrian NavMesh", 0.99f);
                PedestrianNavMeshBaker.Bake();
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                Debug.Log($"<color=#7CFC00>[TunisCity]</color> Built in {sw.Elapsed.TotalSeconds:F1}s — {stats}");
                return stats;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        /// Static batching re-packs meshes when Play starts. With the GPU Resident Drawer and the
        /// compact 8-bit normal/tangent vertex format it produced black, unlit surfaces in Play mode.
        /// The GPU Resident Drawer already instances these meshes, so batching is not needed:
        /// keep every other static flag (occlusion, navigation, reflection probes) and drop this one.
        static void DisableStaticBatching(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                var flags = GameObjectUtility.GetStaticEditorFlags(t.gameObject);
                if ((flags & StaticEditorFlags.BatchingStatic) != 0)
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags & ~StaticEditorFlags.BatchingStatic);
            }
        }

        [MenuItem("Tunisia/City/Fix Black Screen In Play Mode (disable static batching)", false, 130)]
        static void FixBlackPlayMode()
        {
            var root = GameObject.Find(RootName);
            if (root == null) { Debug.LogWarning("[TunisCity] No TunisCentreVille in the open scene."); return; }
            DisableStaticBatching(root);
            EditorSceneManager.MarkSceneDirty(root.scene);
            Debug.Log("[TunisCity] Static batching disabled on the city. Save the scene, then press Play.");
        }

        /// The Bourguiba equestrian statue stands on the clock-tower island, right in front of the
        /// clock on the avenue side, saluting down Avenue Habib Bourguiba with the clock behind it.
        static void PlaceMemorial(Transform root, Vector2 spot)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BourguibaMemorial.prefab");
            if (prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.Find("Landmarks") ?? root);
            go.name = "Statue_Habib_Bourguiba";
            go.transform.SetPositionAndRotation(new Vector3(spot.x, StreetMesher.CurbH, spot.y), Quaternion.Euler(0f, 270f, 0f));

            // The prefab's 12 x 16 m terrace (with crowd barriers) does not fit on the island ring:
            // the pedestal stands straight on the paving.
            var terrace = go.transform.Find("Plaza_Foundation");
            if (terrace != null) terrace.gameObject.SetActive(false);
            var pedestal = go.transform.Find("Pedestal_Architecture");
            if (pedestal == null) return;
            var b = Bounds(pedestal);
            go.transform.position += Vector3.up * (StreetMesher.CurbH - b.min.y);

            // Solid for the player, the camera and the pedestrian NavMesh bake.
            b = Bounds(pedestal);
            var box = go.AddComponent<BoxCollider>();
            box.center = go.transform.InverseTransformPoint(b.center);
            var local = go.transform.InverseTransformVector(b.size);
            box.size = new Vector3(Mathf.Abs(local.x), Mathf.Abs(local.y), Mathf.Abs(local.z));
        }

        static Bounds Bounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            var b = rs.Length > 0 ? rs[0].bounds : new Bounds(t.position, Vector3.zero);
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static void ResetMeshFolder()
        {
            if (AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.DeleteAsset(MeshFolder);
            Directory.CreateDirectory(MeshFolder);
            AssetDatabase.Refresh();
        }

        /// Packs generated meshes into a few large .asset files instead of thousands of tiny ones.
        sealed class MeshStore
        {
            const int PerFile = 600;
            readonly List<Mesh> pending = new List<Mesh>();
            int file;

            public void Add(Mesh m)
            {
                pending.Add(m);
                if (pending.Count >= PerFile) Flush();
            }

            public void Flush()
            {
                if (pending.Count == 0) return;
                string path = $"{MeshFolder}/CityMeshes_{file++:000}.asset";
                AssetDatabase.CreateAsset(pending[0], path);
                for (int i = 1; i < pending.Count; i++) AssetDatabase.AddObjectToAsset(pending[i], path);
                pending.Clear();
                AssetDatabase.SaveAssets();
            }
        }
    }

    /// Late-afternoon Mediterranean grade: warm low sun, long soft shadows, ACES, light haze.
    public static class CityLook
    {
        public static void Apply()
        {
            // Sun
            Light sun = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null) sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(46f, -128f, 0f);
            sun.color = new Color(1f, 0.9f, 0.76f);
            sun.intensity = 2.3f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.92f;
            sun.shadowBias = 0.04f; sun.shadowNormalBias = 0.3f;
            RenderSettings.sun = sun;
            EditorUtility.SetDirty(sun);

            // Ambient and haze
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.66f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.59f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.33f, 0.29f, 0.25f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.74f, 0.79f, 0.83f);
            RenderSettings.fogDensity = 0.0014f;
            // Clear Mediterranean sky (a thick atmosphere + low sun turns the horizon green under ACES)
            var sky = RenderSettings.skybox;
            if (sky == null || sky.shader.name != "Skybox/Procedural")
            {
                const string skyPath = "Assets/Generated/City/TunisCity_Sky.mat";
                sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                if (sky == null) { sky = new Material(Shader.Find("Skybox/Procedural")); AssetDatabase.CreateAsset(sky, skyPath); }
                RenderSettings.skybox = sky;
            }
            sky.SetFloat("_SunDisk", 2f);
            sky.SetFloat("_SunSize", 0.035f);
            sky.SetFloat("_AtmosphereThickness", 0.85f);
            sky.SetColor("_SkyTint", new Color(0.46f, 0.55f, 0.72f));
            sky.SetColor("_GroundColor", new Color(0.74f, 0.79f, 0.83f));
            sky.SetFloat("_Exposure", 1.25f);
            EditorUtility.SetDirty(sky);

            // Reflections: capture the sky into a cubemap so glass and water reflect it everywhere.
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = CaptureSkyCubemap();
            RenderSettings.reflectionIntensity = 1f;
            DynamicGI.UpdateEnvironment();

            // URP shadows reach far enough for city canyons
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.shadowDistance = 320f;
                urp.shadowCascadeCount = 4;
                urp.cascade4Split = new Vector3(0.04f, 0.12f, 0.35f);
                urp.supportsCameraDepthTexture = true;
                EditorUtility.SetDirty(urp);
            }

            // Post-processing profile
            var vol = Object.FindAnyObjectByType<Volume>();
            if (vol == null)
            {
                var go = new GameObject("Global Volume");
                vol = go.AddComponent<Volume>();
                vol.isGlobal = true;
            }
            const string profilePath = "Assets/Generated/City/TunisCity_PostProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(profilePath));
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }
            vol.sharedProfile = profile;

            var tone = Get<Tonemapping>(profile);
            tone.mode.Override(TonemappingMode.ACES);
            var bloom = Get<Bloom>(profile);
            bloom.threshold.Override(1.05f); bloom.intensity.Override(0.55f); bloom.scatter.Override(0.68f);
            var ca = Get<ColorAdjustments>(profile);
            ca.postExposure.Override(0.3f); ca.contrast.Override(12f); ca.saturation.Override(6f);
            ca.colorFilter.Override(new Color(1f, 0.985f, 0.95f));
            var wb = Get<WhiteBalance>(profile);
            wb.temperature.Override(4f); wb.tint.Override(0f);
            var smh = Get<ShadowsMidtonesHighlights>(profile);
            smh.shadows.Override(new Vector4(0.96f, 0.98f, 1.06f, 0f));
            smh.highlights.Override(new Vector4(1.04f, 1.0f, 0.94f, 0f));
            var vig = Get<Vignette>(profile);
            vig.intensity.Override(0.22f); vig.smoothness.Override(0.45f);
            EditorUtility.SetDirty(profile);

            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                cam.farClipPlane = Mathf.Max(cam.farClipPlane, 2500f);
                EditorUtility.SetDirty(cam);
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[TunisCity] GTA look applied (sun, trilight ambient, haze, ACES, bloom, grading).");
        }

        static Cubemap CaptureSkyCubemap()
        {
            const string path = "Assets/Generated/City/TunisCity_SkyReflection.cubemap";
            var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(path);
            if (cube == null)
            {
                cube = new Cubemap(256, TextureFormat.RGBAHalf, true);
                AssetDatabase.CreateAsset(cube, path);
            }
            var go = new GameObject("SkyCapture");
            try
            {
                var cam = go.AddComponent<Camera>();
                cam.cullingMask = 0;
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.transform.position = new Vector3(0f, 30f, 0f);
                cam.RenderToCubemap(cube);
            }
            finally { Object.DestroyImmediate(go); }
            EditorUtility.SetDirty(cube);
            return cube;
        }

        static T Get<T>(VolumeProfile p) where T : VolumeComponent
        {
            if (!p.TryGet(out T c))
            {
                c = p.Add<T>(true);
                c.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(c, p);
            }
            c.active = true;
            return c;
        }
    }

    /// Renders showcase views of the city to PNG (used for design review).
    public static class CityShowcase
    {
        public static string Capture(string file, Vector3 pos, Vector3 lookAt, float fov = 60f, int w = 1600, int h = 900)
        {
            CityStreamer.ForceLoadAround(pos, 260f);
            var go = new GameObject("ShowcaseCapture");
            try
            {
                var cam = go.AddComponent<Camera>();
                cam.transform.position = pos;
                cam.transform.LookAt(lookAt);
                cam.fieldOfView = fov;
                cam.nearClipPlane = 0.2f;
                cam.farClipPlane = 9000f;
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllBytes(file, tex.EncodeToPNG());
                cam.targetTexture = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
                return file;
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
