using System.Collections.Generic;
using System.IO;
using Tunisia.World.City;
using UnityEditor;
using UnityEngine;

namespace Tunisia.EditorTools.City
{
    /// Turns the CC0 Poly Haven models in Assets/ThirdParty/PolyHaven into street-prop prefabs: a
    /// URP Lit material per model (colour + OpenGL normal map), the parts we want, sized for the
    /// street, and the StreetPropLibrary that maps each StreetPropKind to its prefab.
    public static class PolyHavenProps
    {
        public const string OutDir = "Assets/Generated/City/Props";
        public const string LibraryPath = "Assets/Resources/" + StreetPropLibrary.ResourcePath + ".asset";

        struct Def
        {
            public StreetPropKind kind;
            public string id;
            public float scale, smoothness, yaw;
            public Vector3 offset;
            public string[] skip;
            public bool collider;
        }

        static readonly Def[] Defs =
        {
            new Def { kind = StreetPropKind.Chair,      id = "plastic_monobloc_chair_01", scale = 1f,   smoothness = 0.45f, yaw = 180f },
            new Def { kind = StreetPropKind.Table,      id = "round_wooden_table_02",     scale = 1f,   smoothness = 0.35f, collider = true },
            // Two cans side by side in the source: keep the clean one, without its loose lid.
            new Def { kind = StreetPropKind.Bin,        id = "metal_trash_can",           scale = 1f,   smoothness = 0.35f, offset = new Vector3(0.5f, 0f, 0f), skip = new[] { "rust", "lid" }, collider = true },
            new Def { kind = StreetPropKind.PlanterBox, id = "planter_box_01",            scale = 1.2f, smoothness = 0.15f, collider = true },
            new Def { kind = StreetPropKind.ClayPot,    id = "planter_pot_clay",          scale = 2.4f, smoothness = 0.2f,  collider = true },
            new Def { kind = StreetPropKind.Succulent,  id = "potted_plant_04",           scale = 1f,   smoothness = 0.25f },
            new Def { kind = StreetPropKind.CrateRed,   id = "plastic_crate_01",          scale = 1f,   smoothness = 0.35f },
            new Def { kind = StreetPropKind.CrateWhite, id = "plastic_crate_02",          scale = 1f,   smoothness = 0.35f },
            new Def { kind = StreetPropKind.WoodCrate,  id = "wooden_crate_01",           scale = 1f,   smoothness = 0.2f },
        };

        [MenuItem("Tunisia/City/Build Poly Haven Props")]
        public static StreetPropLibrary Build()
        {
            Directory.CreateDirectory(OutDir);
            var entries = new List<StreetPropLibrary.Entry>();
            foreach (var d in Defs)
            {
                string dir = ThirdPartyTextureImport.PolyHavenRoot + d.id + "/";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(dir + d.id + "_1k.fbx");
                if (model == null) { Debug.LogWarning("[PolyHaven] Missing model " + d.id); continue; }

                var mat = Material(d, dir);
                var root = new GameObject("PH_" + d.kind);
                var inst = Object.Instantiate(model, root.transform);
                inst.name = d.id;
                // Single-mesh models carry the FBX unit fix (scale 100, -90° X) on their root: keep it.
                inst.transform.localRotation = Quaternion.Euler(0f, d.yaw, 0f) * inst.transform.localRotation;
                inst.transform.localScale = inst.transform.localScale * d.scale;
                inst.transform.localPosition = Quaternion.Euler(0f, d.yaw, 0f) * d.offset * d.scale;
                if (d.skip != null)
                    foreach (var t in inst.GetComponentsInChildren<Transform>(true))
                    {
                        if (t == inst.transform || t == null) continue;
                        foreach (var word in d.skip)
                            if (t.name.Contains(word)) { Object.DestroyImmediate(t.gameObject); break; }
                    }
                foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                Bounds b = default; bool any = false;
                foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var arr = r.sharedMaterials;
                    for (int i = 0; i < arr.Length; i++) arr[i] = mat;
                    r.sharedMaterials = arr;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    var mb = mf.sharedMesh.bounds;
                    for (int k = 0; k < 8; k++)
                    {
                        var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                        var w = r.transform.localToWorldMatrix.MultiplyPoint3x4(corner);
                        if (!any) { b = new Bounds(w, Vector3.zero); any = true; } else b.Encapsulate(w);
                    }
                }
                if (d.collider && any)
                {
                    var box = root.AddComponent<BoxCollider>();
                    box.center = b.center - root.transform.position;
                    box.size = b.size;
                }
                string path = $"{OutDir}/PH_{d.kind}.prefab";
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                Object.DestroyImmediate(root);
                entries.Add(new StreetPropLibrary.Entry { kind = d.kind, prefab = prefab, height = any ? b.size.y : 0f });
            }

            var lib = AssetDatabase.LoadAssetAtPath<StreetPropLibrary>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<StreetPropLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }
            lib.entries = entries.ToArray();
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssetIfDirty(lib);
            Debug.Log($"[PolyHaven] {entries.Count} street props built in {OutDir}");
            return lib;
        }

        static Material Material(Def d, string dir)
        {
            string path = $"{OutDir}/PH_{d.id}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(dir + d.id + "_diff_1k.jpg"));
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + d.id + "_nor_gl_1k.png");
            mat.SetTexture("_BumpMap", normal);
            mat.SetFloat("_BumpScale", 1f);
            if (normal != null) mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_Smoothness", d.smoothness);
            mat.SetFloat("_Metallic", 0f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
