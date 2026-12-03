using System.Collections.Generic;
using System.IO;
using System.Linq;
using Tunisia.AI;
using Tunisia.EditorTools.City;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Tunisia.EditorTools.Character
{
    /// The townsfolk: everyday Tunisois for the crowd, the taxi passengers and the street events.
    /// They share the protagonist's CC0 base body, animations and clothing generator, in five
    /// outfits (tee and jeans, shirt and trousers, jacket, an elder in a chechia…) with white
    /// fabrics that TownsfolkLook tints per person, so no two passers-by look alike.
    public static partial class ProtagonistBuilder
    {
        const string TownRoot = "Assets/Characters/Townsfolk";
        const string TownGen = TownRoot + "/Generated";
        const string LibraryPath = "Assets/Resources/" + TownsfolkLibrary.ResourcePath + ".asset";

        sealed class Look
        {
            public string name;
            public string[] hair;
            public bool longSleeves, jacket, denim, chechia;
        }

        static readonly Look[] Looks =
        {
            new Look { name = "TeeJeans",       hair = new[] { "Hair_Buzzed" },                    denim = true },
            new Look { name = "TeeJeansBeard",  hair = new[] { "Hair_SimpleParted", "Hair_Beard" }, denim = true },
            new Look { name = "ShirtTrousers",  hair = new[] { "Hair_SimpleParted" },              longSleeves = true },
            new Look { name = "JacketTrousers", hair = new[] { "Hair_Buzzed", "Hair_Beard" },       longSleeves = true, jacket = true },
            new Look { name = "Elder",          hair = new[] { "Hair_Buzzed", "Hair_Beard" },       longSleeves = true, jacket = true, chechia = true },
        };

        [MenuItem("Tunisia/Character/Build Townsfolk", false, 201)]
        public static void BuildTownsfolkMenu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Townsfolk] Exit Play mode first."); return; }
            BuildTownsfolk();
        }

        public static TownsfolkLibrary BuildTownsfolk()
        {
            try
            {
                Directory.CreateDirectory(TownGen);
                Directory.CreateDirectory(TownGen + "/Textures");
                Directory.CreateDirectory("Assets/Resources");
                AssetDatabase.Refresh();
                EditorUtility.DisplayProgressBar("Townsfolk", "Imports and materials", 0.05f);
                ConfigureTownImports();
                var shared = TownMaterials();
                var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(Root + "/Protagonist.controller");
                if (ctrl == null) throw new System.Exception("Build the protagonist first (its animator is shared).");

                var people = new List<GameObject>();
                var elders = new List<GameObject>();
                for (int i = 0; i < Looks.Length; i++)
                {
                    var l = Looks[i];
                    EditorUtility.DisplayProgressBar("Townsfolk", l.name, 0.15f + 0.8f * i / Looks.Length);
                    var prefab = BuildPerson(l, shared, ctrl);
                    (l.chechia ? elders : people).Add(prefab);
                }

                var lib = AssetDatabase.LoadAssetAtPath<TownsfolkLibrary>(LibraryPath);
                if (lib == null) { lib = ScriptableObject.CreateInstance<TownsfolkLibrary>(); AssetDatabase.CreateAsset(lib, LibraryPath); }
                lib.people = people.ToArray();
                lib.elders = elders.ToArray();
                EditorUtility.SetDirty(lib);
                AssetDatabase.SaveAssets();
                Debug.Log($"<color=#7CFC00>[Townsfolk]</color> Built {people.Count + elders.Count} townsfolk into {LibraryPath}");
                return lib;
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        static void ConfigureTownImports()
        {
            foreach (var h in new[] { "Hair_Buzzed", "Hair_SimpleParted", "Hair_Beard" })
            {
                var imp = (ModelImporter)AssetImporter.GetAtPath($"{Src}/{h}.fbx");
                if (imp.isReadable && !imp.importAnimation && imp.animationType == ModelImporterAnimationType.Generic &&
                    imp.materialImportMode == ModelImporterMaterialImportMode.None) continue;
                imp.isReadable = true;
                imp.importAnimation = false;
                imp.animationType = ModelImporterAnimationType.Generic;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.SaveAndReimport();
            }
        }

        sealed class TownMats { public Material Skin, Eyes, Hair, Top, Jacket, Rib, Denim, Twill, Leather, Sole, Hat; }

        /// White versions of the protagonist's fabrics (same procedural weaves), tinted per person.
        static TownMats TownMaterials()
        {
            Material P(string n) => AssetDatabase.LoadAssetAtPath<Material>($"{Gen}/M_{n}.mat");
            Material White(string name, string from, float smooth, float tile)
            {
                var src = P(from);
                return Mat(name, Color.white, smooth, src != null ? (Texture2D)src.GetTexture("_BaseMap") : null,
                           src != null ? (Texture2D)src.GetTexture("_BumpMap") : null, tile, true, 0f, 0.6f, TownGen);
            }
            var twill = CityTextureFactory.Make("Fabric_Twill", 256, (float u, float v, out Color c, out float h) =>
            {
                float tw = Mathf.Sin((u * 96f + v * 96f) * Mathf.PI);
                float n = CityTextureFactory.Fbm(u, v, 4, 3, 341);
                float g = 0.9f + (tw * 0.5f + 0.5f) * 0.06f - n * 0.06f;
                c = new Color(g, g, g); h = tw * 0.5f + 0.5f;
            }, 1.2f, false, 0, TownGen + "/Textures");

            var m = new TownMats
            {
                Skin = P("Skin"), Eyes = P("Eyes"), Hair = P("Hair"),
                Top = White("Town_Top", "Tee_Cotton", 0.12f, 28f),
                Jacket = White("Town_Jacket", "Bomber_Nylon", 0.25f, 36f),
                Rib = White("Town_Rib", "Bomber_Rib", 0.15f, 30f),
                Denim = White("Town_Denim", "Jeans_Denim", 0.18f, 14f),
                Leather = White("Town_Shoe", "Sneaker_Leather", 0.45f, 18f),
                Sole = P("Sneaker_Sole"),
            };
            m.Twill = Mat("Town_Trousers", Color.white, 0.15f, twill.Albedo, twill.Normal, 18f, true, 0f, 0.6f, TownGen);
            m.Hat = Mat("Town_Chechia", Color.white, 0.06f, null, null, 1f, false, 0f, 1f, TownGen);
            if (m.Skin == null || m.Hair == null || m.Sole == null) throw new System.Exception("Build the protagonist first (its skin and hair materials are shared).");
            return m;
        }

        static GameObject BuildPerson(Look l, TownMats tm, AnimatorController ctrl)
        {
            var o = new Outfit
            {
                Name = "Townsfolk_" + l.name + "_Avatar",
                PrefabPath = $"{TownGen}/Townsfolk_{l.name}_Avatar.prefab",
                MeshPath = $"{TownGen}/Townsfolk_{l.name}_Mesh.asset",
                HairStyles = l.hair, LongSleeves = l.longSleeves, Jacket = l.jacket, Chechia = l.chechia,
                Ease = 0.014f, Relax = 6, Slim = 1f,
                Skin = tm.Skin, Eyes = tm.Eyes, Hair = tm.Hair, Top = tm.Top, JacketMat = tm.Jacket, Rib = tm.Rib,
                Bottom = l.denim ? tm.Denim : tm.Twill, Leather = tm.Leather, Sole = tm.Sole, Hat = tm.Hat,
            };
            var avatar = BuildPrefab(o);

            // The avatar: shared animator, culled off screen, no foot IK (the crowd is many).
            var contents = PrefabUtility.LoadPrefabContents(o.PrefabPath);
            var anim = contents.GetComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.cullingMode = AnimatorCullingMode.CullCompletely;
            foreach (var ik in contents.GetComponents<FootIK>()) Object.DestroyImmediate(ik);
            var smr = contents.GetComponentInChildren<SkinnedMeshRenderer>();
            smr.skinnedMotionVectors = false;
            var slots = smr.sharedMaterials.Select(mat =>
                mat == tm.Skin ? "skin" : mat == tm.Eyes ? "eyes" : mat == tm.Hair ? "hair" : mat == tm.Top ? "top" :
                mat == tm.Jacket ? "jacket" : mat == tm.Rib ? "rib" : mat == tm.Denim ? "denim" : mat == tm.Twill ? "bottom" :
                mat == tm.Leather ? "shoe" : mat == tm.Sole ? "sole" : mat == tm.Hat ? "hat" : "").ToArray();
            PrefabUtility.SaveAsPrefabAsset(contents, o.PrefabPath);
            PrefabUtility.UnloadPrefabContents(contents);
            avatar = AssetDatabase.LoadAssetAtPath<GameObject>(o.PrefabPath);

            // The person: a root facing +Z (the source mesh faces -Z) with the look picker.
            string path = $"{TownRoot}/Townsfolk_{l.name}.prefab";
            var root = new GameObject("Townsfolk_" + l.name);
            try
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(avatar, root.transform);
                inst.name = "Avatar";
                inst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                var look = root.AddComponent<TownsfolkLook>();
                look.slots = slots;
                look.body = inst.GetComponentInChildren<SkinnedMeshRenderer>();
                look.elder = l.chechia;
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        /// A red felt chechia on the crown of the head, skinned to the head bone.
        static void Chechia(Builder b, Vector3[] V, BoneWeight[] W, int head, Material hat)
        {
            var headVerts = new List<Vector3>();
            for (int i = 0; i < V.Length; i++)
                if (W[i].boneIndex0 == head && W[i].weight0 > 0.6f) headVerts.Add(V[i]);
            if (headVerts.Count == 0) return;
            float top = headVerts.Max(p => p.z);
            var crown = headVerts.Where(p => p.z > top - 0.03f).ToList();
            float cx = crown.Average(p => p.x), cy = crown.Average(p => p.y);
            float zb = top - 0.07f;
            float rb = 0f;
            foreach (var p in headVerts)
                if (Mathf.Abs(p.z - zb) < 0.012f) rb = Mathf.Max(rb, new Vector2(p.x - cx, p.y - cy).magnitude);
            if (rb < 0.05f) rb = 0.09f;
            rb += 0.008f;
            float zt = zb + 0.105f, rt = rb * 0.9f;
            const int seg = 24;
            var bw = new BoneWeight { boneIndex0 = head, weight0 = 1f };
            var tris = b.Sub(hat);

            int Ring(float z, float r, float nz)
            {
                int start = b.V.Count;
                for (int k = 0; k < seg; k++)
                {
                    float a = k / (float)seg * Mathf.PI * 2f;
                    var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    b.V.Add(new Vector3(cx, cy, z) + d * r);
                    b.N.Add((d + Vector3.forward * nz).normalized);
                    b.UV.Add(new Vector2(k / (float)seg, z));
                    b.W.Add(bw);
                }
                return start;
            }
            void Tri(int i0, int i1, int i2, Vector3 outward)
            {
                Vector3 n = Vector3.Cross(b.V[i1] - b.V[i0], b.V[i2] - b.V[i0]);
                if (Vector3.Dot(n, outward) < 0f) { int t = i1; i1 = i2; i2 = t; }
                tris.Add(i0); tris.Add(i1); tris.Add(i2);
            }
            int lo = Ring(zb, rb, 0.1f), hi = Ring(zt, rt, 0.1f);
            for (int k = 0; k < seg; k++)
            {
                int k1 = (k + 1) % seg;
                Vector3 outward = b.V[lo + k] - new Vector3(cx, cy, b.V[lo + k].z);
                Tri(lo + k, lo + k1, hi + k1, outward);
                Tri(lo + k, hi + k1, hi + k, outward);
            }
            // Flat top.
            int capRing = Ring(zt, rt, 0f);
            for (int k = 0; k < seg; k++) b.N[capRing + k] = Vector3.forward;
            int c = b.V.Count;
            b.V.Add(new Vector3(cx, cy, zt)); b.N.Add(Vector3.forward); b.UV.Add(new Vector2(0.5f, 0.5f)); b.W.Add(bw);
            for (int k = 0; k < seg; k++) Tri(c, capRing + k, capRing + (k + 1) % seg, Vector3.forward);
        }
    }
}
