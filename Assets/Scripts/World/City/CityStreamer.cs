using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.World.City
{
    /// GTA-style detail streaming: every building keeps a lightweight silhouette (LOD1) and a
    /// collider in the scene; its full-detail facade (LOD0: recessed windows, shutters,
    /// balconies, shopfronts, rooftop clutter) is regenerated deterministically when the
    /// camera comes close, and released when it leaves. Works in Edit mode (Scene view) and Play mode.
    [ExecuteAlways]
    [DefaultExecutionOrder(-50)]
    public sealed class CityStreamer : MonoBehaviour
    {
        public CityMaterialSet materialSet;
        [Tooltip("Buildings closer than this get full detail.")]
        public float loadRadius = 260f;
        [Tooltip("Detail is released beyond this distance (hysteresis).")]
        public float unloadRadius = 330f;
        [Tooltip("Max milliseconds per frame spent generating detail.")]
        public float frameBudgetMs = 6f;
        [Tooltip("Screen height where LOD0 hands over to the silhouette.")]
        public float lod0ScreenHeight = 0.11f;
        public float cullScreenHeight = 0.004f;
        [Tooltip("Radius loaded synchronously when Play starts.")]
        public float warmupRadius = 180f;

        [SerializeField, HideInInspector] List<BuildingRecord> records = new List<BuildingRecord>();
        [SerializeField, HideInInspector] List<LODGroup> groups = new List<LODGroup>();
        [SerializeField, HideInInspector] List<Renderer> silhouettes = new List<Renderer>();
        [SerializeField, HideInInspector] List<Vector3> centers = new List<Vector3>();

        GameObject[] loaded;
        readonly List<int> queue = new List<int>();
        static readonly List<CityStreamer> active = new List<CityStreamer>();

        public int Count => records.Count;
        public int LoadedCount { get; private set; }

        /// Optional override for the focus point (e.g. a player transform).
        public Transform focus;

        public void Register(BuildingRecord rec, LODGroup group, Renderer silhouette)
        {
            records.Add(rec);
            groups.Add(group);
            silhouettes.Add(silhouette);
            Vector2 c = CityMath.Centroid(rec.Poly);
            centers.Add(new Vector3(c.x, 0f, c.y));
        }

        void OnEnable()
        {
            if (!active.Contains(this)) active.Add(this);
            loaded = new GameObject[records.Count];
            ResetLods();
#if UNITY_EDITOR
            if (!Application.isPlaying) UnityEditor.EditorApplication.update += EditorTick;
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaving += OnSceneSaving;
#endif
        }

#if UNITY_EDITOR
        // Streamed LOD0 is DontSave: drop it before a save so LOD groups are not written with
        // dangling LOD0 entries. The editor tick reloads it on the next frames.
        void OnSceneSaving(UnityEngine.SceneManagement.Scene scene, string path)
        {
            if (this != null && gameObject.scene == scene) UnloadAll();
        }
#endif

        void OnDisable()
        {
            active.Remove(this);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update -= EditorTick;
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaving -= OnSceneSaving;
#endif
            UnloadAll();
        }

        void ResetLods()
        {
            for (int i = 0; i < groups.Count; i++)
                if (groups[i] != null && silhouettes[i] != null)
                    groups[i].SetLODs(new[] { new LOD(cullScreenHeight, new[] { silhouettes[i] }) });
        }

#if UNITY_EDITOR
        void EditorTick()
        {
            if (this == null || Application.isPlaying) return;
            Tick(FocusPoint());
        }
#endif

        void Start()
        {
            // Play mode: load full detail around the player before the first frame is shown,
            // so nearby buildings never appear as flat silhouettes when the game starts.
            if (Application.isPlaying) ForceLoadAround(FocusPoint(), warmupRadius);
        }

        void Update()
        {
            if (Application.isPlaying) Tick(FocusPoint());
        }

        Vector3 FocusPoint()
        {
            if (focus != null) return focus.position;
            if (Application.isPlaying)
            {
                var cam = Camera.main;
                if (cam != null) return cam.transform.position;
            }
#if UNITY_EDITOR
            var sv = UnityEditor.SceneView.lastActiveSceneView;
            if (sv != null && sv.camera != null) return sv.camera.transform.position;
#endif
            return Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        }

        void Tick(Vector3 p)
        {
            if (loaded == null || loaded.Length != records.Count) { UnloadAll(); loaded = new GameObject[records.Count]; }
            float lr2 = loadRadius * loadRadius, ur2 = unloadRadius * unloadRadius;
            queue.Clear();
            for (int i = 0; i < records.Count; i++)
            {
                float d2 = Flat2(centers[i], p);
                if (loaded[i] == null) { if (d2 < lr2) queue.Add(i); }
                else if (d2 > ur2) Unload(i);
            }
            if (queue.Count == 0) return;
            queue.Sort((a, b) => Flat2(centers[a], p).CompareTo(Flat2(centers[b], p)));
            var sw = System.Diagnostics.Stopwatch.StartNew();
            foreach (int i in queue)
            {
                Load(i);
                if (sw.Elapsed.TotalMilliseconds > frameBudgetMs) break;
            }
        }

        static float Flat2(Vector3 a, Vector3 b) { float dx = a.x - b.x, dz = a.z - b.z; return dx * dx + dz * dz; }

        /// Synchronously loads every building within radius (used for captures and teleports).
        public static void ForceLoadAround(Vector3 p, float radius)
        {
            foreach (var s in active)
            {
                if (s.loaded == null || s.loaded.Length != s.records.Count) s.loaded = new GameObject[s.records.Count];
                for (int i = 0; i < s.records.Count; i++)
                    if (s.loaded[i] == null && Flat2(s.centers[i], p) < radius * radius) s.Load(i);
            }
        }

        void Load(int i)
        {
            var g = groups[i];
            if (g == null || materialSet == null) return;
            var spec = records[i].ToSpec();
            var mb = new MeshBuffer();
            try { BuildingGenerator.Build(spec, mb, null, null); }
            catch (Exception e) { Debug.LogWarning($"[CityStreamer] {g.name}: {e.Message}"); return; }
            var mesh = mb.ToMesh(g.name + "_LOD0", out var mats);
            mesh.hideFlags = HideFlags.DontSave;
            var go = new GameObject(g.name + "_LOD0") { hideFlags = HideFlags.DontSave | HideFlags.NotEditable };
            go.transform.SetParent(g.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var arr = new Material[mats.Length];
            for (int k = 0; k < mats.Length; k++) arr[k] = materialSet.Get(mats[k]);
            mr.sharedMaterials = arr;
            g.SetLODs(new[]
            {
                new LOD(lod0ScreenHeight, new Renderer[] { mr }),
                new LOD(cullScreenHeight, new[] { silhouettes[i] })
            });
            loaded[i] = go;
            LoadedCount++;
        }

        void Unload(int i)
        {
            var go = loaded[i];
            loaded[i] = null;
            if (go == null) return;
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            if (groups[i] != null && silhouettes[i] != null)
                groups[i].SetLODs(new[] { new LOD(cullScreenHeight, new[] { silhouettes[i] }) });
            if (Application.isPlaying) { Destroy(go); Destroy(mesh); }
            else { DestroyImmediate(go); DestroyImmediate(mesh); }
            LoadedCount--;
        }

        public void UnloadAll()
        {
            if (loaded == null) return;
            for (int i = 0; i < loaded.Length; i++) if (loaded[i] != null) Unload(i);
            LoadedCount = 0;
        }
    }
}
