using System.Collections.Generic;
using System.IO;
using System.Linq;
using Tunisia.EditorTools.City;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tunisia.EditorTools.Character
{
    /// Builds the playable protagonist: an original Tunisian character on the CC0 Quaternius
    /// Universal Base Character (male), with procedurally generated, skinned clothing
    /// (tee, open bomber jacket, jeans, sneakers), hair, beard, pistol, a full animator
    /// using the 46-clip Universal Animation Library, and installs it on the scene Player.
    public static partial class ProtagonistBuilder
    {
        const string Root = "Assets/Characters/Protagonist";
        const string Src = Root + "/Source";
        const string Gen = Root + "/Generated";
        const string BodyFbx = Src + "/Superhero_Male_FullBody.fbx";
        const string AnimFbx = "Assets/Characters/Quaternius/AnimationLibrary_Unity_Standard.fbx";
        const string PrefabPath = Root + "/Protagonist.prefab";

        // Mesh-space conventions of the source rig (measured): meters, +Z up, character faces -Y.
        static readonly Vector3 Up = Vector3.forward;
        static readonly Vector3 Fwd = Vector3.down;

        [MenuItem("Tunisia/Character/Build Protagonist (Tunis)", false, 200)]
        public static void BuildMenu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Protagonist] Exit Play mode first."); return; }
            Build(true);
        }

        public static GameObject Build(bool install)
        {
            try
            {
                Directory.CreateDirectory(Gen);
                Directory.CreateDirectory(Gen + "/Textures");
                EditorUtility.DisplayProgressBar("Protagonist", "Import settings", 0.05f);
                ConfigureImports();
                EditorUtility.DisplayProgressBar("Protagonist", "Materials", 0.15f);
                var mats = BuildMaterials();
                EditorUtility.DisplayProgressBar("Protagonist", "Body, hair and clothing", 0.35f);
                var prefab = BuildPrefab(ProtagonistOutfit(mats));
                EditorUtility.DisplayProgressBar("Protagonist", "Animator", 0.75f);
                var ctrl = BuildAnimator();
                var root = PrefabUtility.LoadPrefabContents(PrefabPath);
                root.GetComponent<Animator>().runtimeAnimatorController = ctrl;
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                PrefabUtility.UnloadPrefabContents(root);
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if (install) Install(prefab);
                AssetDatabase.SaveAssets();
                Debug.Log("<color=#7CFC00>[Protagonist]</color> Built " + PrefabPath);
                return prefab;
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        // ================================================================ imports

        static void ConfigureImports()
        {
            foreach (var path in new[] { BodyFbx, Src + "/Hair_SimpleParted.fbx", Src + "/Hair_Beard.fbx" })
            {
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                bool body = path == BodyFbx;
                imp.isReadable = true;
                imp.importAnimation = false;
                imp.animationType = body ? ModelImporterAnimationType.Human : ModelImporterAnimationType.Generic;
                if (body) imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.SaveAndReimport();
            }
            foreach (var n in new[] { "T_Superhero_Male_Normal", "T_Eye_Normal", "T_Hair_1_Normal" })
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath($"{Src}/Textures/{n}.png");
                if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
            }
            var rough = (TextureImporter)AssetImporter.GetAtPath($"{Src}/Textures/T_Superhero_Male_Roughness.png");
            if (!rough.isReadable || rough.sRGBTexture) { rough.isReadable = true; rough.sRGBTexture = false; rough.SaveAndReimport(); }

            // Animation library: bake root motion into the pose (CharacterController moves the player),
            // keep original orientation/height, loop the *_Loop clips.
            var ai = (ModelImporter)AssetImporter.GetAtPath(AnimFbx);
            var clips = ai.defaultClipAnimations;
            foreach (var c in clips)
            {
                bool loop = c.name.Contains("_Loop") || c.name.Contains("Driving");
                c.loopTime = loop;
                c.lockRootRotation = true;
                c.lockRootHeightY = true;
                c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = true;
                // Height based on the feet: keeps soles on the ground for any body proportions
                // ("Original" floated the character ~35 cm above the floor).
                c.keepOriginalPositionY = false;
                c.heightFromFeet = true;
                c.keepOriginalPositionXZ = false;
            }
            ai.clipAnimations = clips;
            ai.SaveAndReimport();
        }

        // ================================================================ materials

        sealed class Mats
        {
            public Material Skin, Eyes, Hair, Tee, Jacket, Rib, Denim, Leather, Sole, GunMetal, GunGrip;
        }

        /// What a character wears and looks like: the protagonist, or one of the townsfolk.
        sealed class Outfit
        {
            public string Name, PrefabPath, MeshPath;
            public string[] HairStyles = { "Hair_SimpleParted", "Hair_Beard" };
            public bool LongSleeves, Jacket, Chechia;
            /// Extra room in the clothes (m) and extra smoothing passes: everyday clothes hang
            /// looser than the protagonist's fitted ones and hide the base body's muscles.
            public float Ease;
            public int Relax;
            /// 0 = the base body as is; 1 = an everyday build instead of the CC0 base's
            /// bodybuilder (limbs and torso pulled toward their bones).
            public float Slim;
            public Material Skin, Eyes, Hair, Top, JacketMat, Rib, Bottom, Leather, Sole, Hat;
        }

        static Outfit ProtagonistOutfit(Mats m) => new Outfit
        {
            Name = "Protagonist_Tunis", PrefabPath = PrefabPath, MeshPath = Gen + "/Protagonist_Tunis_Mesh.asset",
            Jacket = true, Skin = m.Skin, Eyes = m.Eyes, Hair = m.Hair, Top = m.Tee, JacketMat = m.Jacket, Rib = m.Rib,
            Bottom = m.Denim, Leather = m.Leather, Sole = m.Sole,
        };

        static Material Mat(string name, Color c, float smooth, Texture2D albedo = null, Texture2D normal = null,
                            float tile = 1f, bool twoSided = false, float metal = 0f, float bump = 1f, string folder = Gen)
        {
            string path = $"{folder}/M_{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find("Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            m.SetTexture("_BaseMap", albedo);
            m.SetTextureScale("_BaseMap", Vector2.one * tile);
            if (normal != null) { m.SetTexture("_BumpMap", normal); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP"); }
            else { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
            m.SetFloat("_Cull", twoSided ? (float)CullMode.Off : (float)CullMode.Back);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Src}/Textures/{n}.png");

        static Mats BuildMaterials()
        {
            string tdir = Gen + "/Textures";
            var mats = new Mats();

            // Skin: smoothness from the roughness map (URP reads it from the metallic map alpha).
            var rough = Tex("T_Superhero_Male_Roughness");
            string msPath = $"{tdir}/T_Skin_MetallicSmoothness.png";
            {
                var src = rough.GetPixels();
                var px = new Color[src.Length];
                for (int i = 0; i < src.Length; i++) px[i] = new Color(0f, 0f, 0f, Mathf.Clamp01(1f - src[i].r));
                var t = new Texture2D(rough.width, rough.height, TextureFormat.RGBA32, false, true);
                t.SetPixels(px); t.Apply();
                File.WriteAllBytes(msPath, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(msPath, ImportAssetOptions.ForceSynchronousImport);
                var ti = (TextureImporter)AssetImporter.GetAtPath(msPath);
                ti.sRGBTexture = false; ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.SaveAndReimport();
            }
            mats.Skin = Mat("Skin", new Color(0.9f, 0.84f, 0.81f), 0.62f, Tex("T_Superhero_Male_Dark"), Tex("T_Superhero_Male_Normal"));
            mats.Skin.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(msPath));
            mats.Skin.EnableKeyword("_METALLICSPECGLOSSMAP");
            mats.Skin.SetFloat("_SmoothnessTextureChannel", 0f);

            mats.Eyes = Mat("Eyes", Color.white, 0.9f, Tex("T_Eye_Brown"), Tex("T_Eye_Normal"));
            mats.Hair = Mat("Hair", new Color(0.23f, 0.17f, 0.14f), 0.35f, Tex("T_Hair_1_BaseColor"), Tex("T_Hair_1_Normal"), 1f, true);

            // ---- fabrics (procedural, tileable; tiling is over the body UV atlas)
            var jersey = CityTextureFactory.Make("Fabric_Jersey", 256, (float u, float v, out Color c, out float h) =>
            {
                float loops = Mathf.Abs(Mathf.Sin(u * 64f * Mathf.PI)) * Mathf.Abs(Mathf.Sin(v * 96f * Mathf.PI));
                float n = CityTextureFactory.Fbm(u, v, 4, 3, 301);
                float g = 0.9f + loops * 0.06f - n * 0.05f;
                c = new Color(g, g, g); h = loops;
            }, 1.2f, false, 0, tdir);
            var ripstop = CityTextureFactory.Make("Fabric_Nylon", 256, (float u, float v, out Color c, out float h) =>
            {
                float weave = Mathf.Abs(Mathf.Sin(u * 128f * Mathf.PI)) * 0.5f + Mathf.Abs(Mathf.Sin(v * 128f * Mathf.PI)) * 0.5f;
                float n = CityTextureFactory.Fbm(u, v, 4, 4, 311);
                float g = 0.93f + weave * 0.04f - n * 0.07f;
                c = new Color(g, g, g); h = weave * 0.3f + n * 0.7f;
            }, 1.2f, false, 0, tdir);
            var rib = CityTextureFactory.Make("Fabric_Rib", 256, (float u, float v, out Color c, out float h) =>
            {
                float r = Mathf.Abs(Mathf.Sin(u * 48f * Mathf.PI));
                c = new Color(0.75f + r * 0.25f, 0.75f + r * 0.25f, 0.75f + r * 0.25f); h = r;
            }, 3f, false, 0, tdir);
            var denim = CityTextureFactory.Make("Fabric_Denim", 512, (float u, float v, out Color c, out float h) =>
            {
                float tw = Mathf.Sin((u * 160f + v * 160f) * Mathf.PI);          // 2/1 twill diagonal
                float slub = CityTextureFactory.Noise(u, v * 0.1f, 64, 321);
                float fade = CityTextureFactory.Fbm(u, v, 3, 4, 322);
                float white = Mathf.Clamp01(tw * 0.5f + 0.5f) * 0.22f + fade * 0.25f + (slub - 0.5f) * 0.08f;
                c = Color.Lerp(new Color(0.19f, 0.29f, 0.47f), new Color(0.72f, 0.78f, 0.86f), white);
                h = tw * 0.5f + 0.5f;
            }, 2.5f, false, 0, tdir);
            var leather = CityTextureFactory.Make("Leather_Grain", 256, (float u, float v, out Color c, out float h) =>
            {
                var vr = CityTextureFactory.Voronoi(u, v, 40, 331);
                float g = 0.93f + (vr.y - vr.x) * 0.08f;
                c = new Color(g, g, g * 0.99f); h = vr.y - vr.x;
            }, 2f, false, 0, tdir);

            mats.Tee = Mat("Tee_Cotton", new Color(0.93f, 0.92f, 0.89f), 0.12f, jersey.Albedo, jersey.Normal, 28f, true);
            mats.Jacket = Mat("Bomber_Nylon", new Color(0.31f, 0.34f, 0.24f), 0.3f, ripstop.Albedo, ripstop.Normal, 36f, true, 0f, 0.5f);
            mats.Rib = Mat("Bomber_Rib", new Color(0.2f, 0.22f, 0.16f), 0.15f, rib.Albedo, rib.Normal, 30f, true);
            mats.Denim = Mat("Jeans_Denim", Color.white, 0.18f, denim.Albedo, denim.Normal, 14f, true);
            mats.Leather = Mat("Sneaker_Leather", new Color(0.95f, 0.95f, 0.93f), 0.5f, leather.Albedo, leather.Normal, 18f, true);
            mats.Sole = Mat("Sneaker_Sole", new Color(0.62f, 0.62f, 0.6f), 0.3f);
            mats.GunMetal = Mat("Pistol_Steel", new Color(0.12f, 0.12f, 0.13f), 0.6f, null, null, 1f, false, 0.85f);
            mats.GunGrip = Mat("Pistol_Grip", new Color(0.07f, 0.07f, 0.07f), 0.25f);
            AssetDatabase.SaveAssets();
            return mats;
        }

        // ================================================================ geometry

        sealed class Builder
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Vector3> N = new List<Vector3>();
            public readonly List<Vector2> UV = new List<Vector2>();
            public readonly List<BoneWeight> W = new List<BoneWeight>();
            public readonly List<(Material mat, List<int> tris)> Subs = new List<(Material, List<int>)>();

            public List<int> Sub(Material m)
            {
                foreach (var s in Subs) if (s.mat == m) return s.tris;
                var l = new List<int>(); Subs.Add((m, l)); return l;
            }
        }

        static GameObject BuildPrefab(Outfit o)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(BodyFbx);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = o.Name;
            try
            {
                var smrs = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var body = smrs.First(s => s.name.StartsWith("SuperHero"));
                var bones = body.bones;
                var bp = body.sharedMesh.bindposes;
                var boneIdx = new Dictionary<string, int>();
                for (int i = 0; i < bones.Length; i++) boneIdx[bones[i].name] = i;

                var b = new Builder();
                // ---- body + clothing
                AddBodyAndClothes(b, body.sharedMesh, bones, bp, o);
                // ---- eyes / eyebrows from the body FBX
                foreach (var s in smrs)
                {
                    if (s == body) continue;
                    AddPart(b, s, bp, boneIdx, s.name.StartsWith("Eye") && !s.name.StartsWith("Eyebrow") ? o.Eyes : o.Hair);
                }
                // ---- hair and beard
                foreach (var h in o.HairStyles)
                {
                    var hi = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"{Src}/{h}.fbx"));
                    foreach (var s in hi.GetComponentsInChildren<SkinnedMeshRenderer>(true)) AddPart(b, s, bp, boneIdx, o.Hair);
                    Object.DestroyImmediate(hi);
                }

                var mesh = new Mesh { name = o.Name + "_Mesh", indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(b.V);
                mesh.SetNormals(b.N);
                mesh.SetUVs(0, b.UV);
                mesh.boneWeights = b.W.ToArray();
                mesh.bindposes = bp;
                mesh.subMeshCount = b.Subs.Count;
                for (int i = 0; i < b.Subs.Count; i++) mesh.SetTriangles(b.Subs[i].tris, i);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                // Always write a fresh asset: copying over an existing skinned mesh keeps stale
                // GPU buffer layouts and the renderer refuses to draw it.
                string meshPath = o.MeshPath;
                if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null) AssetDatabase.DeleteAsset(meshPath);
                AssetDatabase.CreateAsset(mesh, meshPath);

                // One skinned renderer for everything = one skinning job per frame.
                body.sharedMesh = mesh;
                body.sharedMaterials = b.Subs.Select(s => s.mat).ToArray();
                body.name = o.PrefabPath == PrefabPath ? "Protagonist_Body" : o.Name + "_Body";
                body.quality = SkinQuality.Bone4;
                body.updateWhenOffscreen = false;
                body.skinnedMotionVectors = true;
                body.shadowCastingMode = ShadowCastingMode.On;
                body.localBounds = new Bounds(Vector3.zero, Vector3.one * 4.2f);   // root-bone space; covers any pose incl. roll/death
                foreach (var s in smrs) if (s != body) Object.DestroyImmediate(s.gameObject);

                // ---- animator + foot IK
                var anim = inst.GetComponent<Animator>();
                anim.avatar = AssetDatabase.LoadAllAssetsAtPath(BodyFbx).OfType<Avatar>().First();
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                if (inst.GetComponent<FootIK>() == null) inst.AddComponent<FootIK>();

                var prefab = PrefabUtility.SaveAsPrefabAsset(inst, o.PrefabPath);
                return prefab;
            }
            finally { Object.DestroyImmediate(inst); }
        }

        /// Re-expresses a skinned part (hair, eyes…) in the body's bind space and appends it.
        static void AddPart(Builder b, SkinnedMeshRenderer s, Matrix4x4[] bodyBp, Dictionary<string, int> boneIdx, Material mat)
        {
            var m = s.sharedMesh;
            var pbp = m.bindposes;
            var map = new int[s.bones.Length];
            var xf = new Matrix4x4[s.bones.Length];
            for (int i = 0; i < s.bones.Length; i++)
            {
                map[i] = boneIdx[s.bones[i].name];
                xf[i] = bodyBp[map[i]].inverse * pbp[i];
            }
            var v = m.vertices; var n = m.normals; var uv = m.uv; var w = m.boneWeights;
            int off = b.V.Count;
            for (int i = 0; i < v.Length; i++)
            {
                var bw = w[i];
                Vector3 p = Vector3.zero, nn = Vector3.zero;
                void Acc(int bi, float wt)
                {
                    if (wt <= 0f) return;
                    p += xf[bi].MultiplyPoint3x4(v[i]) * wt;
                    nn += xf[bi].MultiplyVector(n[i]) * wt;
                }
                Acc(bw.boneIndex0, bw.weight0); Acc(bw.boneIndex1, bw.weight1);
                Acc(bw.boneIndex2, bw.weight2); Acc(bw.boneIndex3, bw.weight3);
                b.V.Add(p); b.N.Add(nn.normalized); b.UV.Add(i < uv.Length ? uv[i] : Vector2.zero);
                b.W.Add(new BoneWeight
                {
                    boneIndex0 = map[bw.boneIndex0], weight0 = bw.weight0,
                    boneIndex1 = map[bw.boneIndex1], weight1 = bw.weight1,
                    boneIndex2 = map[bw.boneIndex2], weight2 = bw.weight2,
                    boneIndex3 = map[bw.boneIndex3], weight3 = bw.weight3
                });
            }
            var tris = b.Sub(mat);
            for (int sm = 0; sm < m.subMeshCount; sm++)
                foreach (int t in m.GetTriangles(sm)) tris.Add(t + off);
        }

        // ---------------------------------------------------------------- clothing

        enum Garment { Jeans, Tee, Jacket, Shoes }

        static void AddBodyAndClothes(Builder b, Mesh body, Transform[] bones, Matrix4x4[] bp, Outfit o)
        {
            var V = body.vertices; var N = body.normals; var UV = body.uv; var W = body.boneWeights;
            var T = body.triangles;
            int vc = V.Length;
            Vector3 J(string name) => bp[System.Array.FindIndex(bones, x => x.name == name)].inverse.MultiplyPoint3x4(Vector3.zero);
            int Bi(string name) => System.Array.FindIndex(bones, x => x.name == name);
            if (o.Slim > 0f) Slimmed(V, W, bones, J, o.Slim);

            Vector3 pelvis = J("pelvis"), neck = J("neck_01");
            float waist = pelvis.z + 0.07f;
            float teeHem = waist - 0.075f, jacketHem = waist - 0.1f;
            float teeCollar = neck.z + 0.01f, jacketCollar = neck.z + 0.02f;

            // Region weights per vertex
            var region = new Dictionary<string, HashSet<int>>
            {
                ["torso"] = new HashSet<int> { Bi("spine_01"), Bi("spine_02"), Bi("spine_03"), Bi("clavicle_l"), Bi("clavicle_r") },
                ["pelvis"] = new HashSet<int> { Bi("pelvis"), Bi("root") },
                ["neck"] = new HashSet<int> { Bi("neck_01") },
                ["head"] = new HashSet<int> { Bi("Head") },
                ["upperarm"] = new HashSet<int> { Bi("upperarm_l"), Bi("upperarm_r") },
                ["lowerarm"] = new HashSet<int> { Bi("lowerarm_l"), Bi("lowerarm_r") },
                ["thigh"] = new HashSet<int> { Bi("thigh_l"), Bi("thigh_r") },
                ["calf"] = new HashSet<int> { Bi("calf_l"), Bi("calf_r") },
                ["foot"] = new HashSet<int> { Bi("foot_l"), Bi("foot_r"), Bi("ball_l"), Bi("ball_r"), Bi("ball_leaf_l"), Bi("ball_leaf_r") },
            };
            string Dominant(BoneWeight w)
            {
                var acc = new Dictionary<string, float>();
                void A(int bi, float wt) { foreach (var kv in region) if (kv.Value.Contains(bi)) { acc.TryGetValue(kv.Key, out float x); acc[kv.Key] = x + wt; } }
                A(w.boneIndex0, w.weight0); A(w.boneIndex1, w.weight1); A(w.boneIndex2, w.weight2); A(w.boneIndex3, w.weight3);
                string best = "hand"; float bw = 0.0001f;
                foreach (var kv in acc) if (kv.Value > bw) { bw = kv.Value; best = kv.Key; }
                return best;
            }
            float Along(Vector3 p, Vector3 a, Vector3 c) { var d = c - a; return Vector3.Dot(p - a, d) / d.sqrMagnitude; }
            bool Left(Vector3 p) => p.x < 0f;   // -X is the character's left in mesh space

            var member = new Dictionary<Garment, bool[]>();
            foreach (Garment g in System.Enum.GetValues(typeof(Garment))) member[g] = new bool[vc];
            var rib = new bool[vc];
            var sole = new bool[vc];
            var hemT = new float[vc];

            for (int i = 0; i < vc; i++)
            {
                Vector3 p = V[i];
                string r = Dominant(W[i]);
                string s = Left(p) ? "_l" : "_r";
                float tUpper = Along(p, J("upperarm" + s), J("lowerarm" + s));
                float tLower = Along(p, J("lowerarm" + s), J("hand" + s));
                float tCalf = Along(p, J("calf" + s), J("foot" + s));
                bool front = Vector3.Dot(N[i], Fwd) > 0.25f;

                // Jeans: waist to ankle, flaring slightly over the sneaker collar.
                if ((r == "pelvis" || r == "thigh" || (r == "torso" && p.z < waist) || (r == "calf" && tCalf < 0.95f)) && p.z < waist)
                    member[Garment.Jeans][i] = true;
                if (r == "calf") hemT[i] = tCalf;

                // Tee: crew neck, short sleeves, hangs over the waistband.
                // Trunk = torso, pelvis and the top of the thighs, so hems are straight lines by height.
                bool trunk = r == "torso" || r == "pelvis" || r == "thigh";
                bool torsoish = trunk || (r == "neck" && p.z < teeCollar);
                bool sleeve = o.LongSleeves ? r == "upperarm" || (r == "lowerarm" && tLower < 0.9f) : r == "upperarm" && tUpper < 0.45f;
                if ((torsoish && p.z > teeHem && p.z < teeCollar) || (r == "torso" && p.z > teeHem) || sleeve)
                    member[Garment.Tee][i] = true;

                // Bomber: open front, full sleeves with knit cuffs, knit hem and collar.
                bool jTorso = (trunk || (r == "neck" && p.z < jacketCollar)) && p.z > jacketHem;
                bool opening = false;   // zipped bomber: clean front, tee shows at the collar
                if (o.Jacket && ((jTorso && !opening) || r == "upperarm" || (r == "lowerarm" && tLower < 0.88f)))
                {
                    member[Garment.Jacket][i] = true;
                    rib[i] = (r == "lowerarm" && tLower > 0.76f) || (jTorso && p.z < jacketHem + 0.06f) || (r == "neck");
                }

                // Sneakers
                if (r == "foot" || (r == "calf" && tCalf > 0.88f))
                {
                    member[Garment.Shoes][i] = true;
                    sole[i] = p.z < 0.02f;
                }
            }

            // ---- weld split vertices so smoothing never tears UV seams
            var weld = new int[vc];
            var key = new Dictionary<Vector3Int, int>();
            var gPos = new List<Vector3>(); var gNrm = new List<Vector3>();
            for (int i = 0; i < vc; i++)
            {
                var k = new Vector3Int(Mathf.RoundToInt(V[i].x * 10000f), Mathf.RoundToInt(V[i].y * 10000f), Mathf.RoundToInt(V[i].z * 10000f));
                if (!key.TryGetValue(k, out int g)) { g = gPos.Count; key[k] = g; gPos.Add(V[i]); gNrm.Add(Vector3.zero); }
                weld[i] = g; gNrm[g] += N[i];
            }
            for (int g = 0; g < gNrm.Count; g++) gNrm[g] = gNrm[g].normalized;
            var adj = new List<HashSet<int>>(gPos.Count);
            for (int g = 0; g < gPos.Count; g++) adj.Add(new HashSet<int>());
            for (int t = 0; t < T.Length; t += 3)
            {
                int a = weld[T[t]], c = weld[T[t + 1]], d = weld[T[t + 2]];
                adj[a].Add(c); adj[a].Add(d); adj[c].Add(a); adj[c].Add(d); adj[d].Add(a); adj[d].Add(c);
            }

            // ---- body: drop triangles fully hidden under clothes (no poke-through, fewer pixels)
            var covered = new bool[vc];
            foreach (var kv in member) for (int i = 0; i < vc; i++) covered[i] |= kv.Value[i];
            var skin = b.Sub(o.Skin);
            int bodyOff = b.V.Count;
            for (int i = 0; i < vc; i++) { b.V.Add(V[i]); b.N.Add(N[i]); b.UV.Add(UV[i]); b.W.Add(W[i]); }
            for (int t = 0; t < T.Length; t += 3)
                if (!(covered[T[t]] && covered[T[t + 1]] && covered[T[t + 2]]))
                { skin.Add(T[t] + bodyOff); skin.Add(T[t + 1] + bodyOff); skin.Add(T[t + 2] + bodyOff); }

            // ---- shells
            float e = o.Ease;
            Shell(b, Garment.Jeans, member, V, UV, W, T, weld, gPos, gNrm, adj, 6 + o.Relax * 2,
                i => (hemT[i] > 0.8f ? 0.016f : 0.008f) + e * 0.7f, o.Bottom, null, null);
            Shell(b, Garment.Tee, member, V, UV, W, T, weld, gPos, gNrm, adj, 10 + o.Relax * 2, i => 0.012f + e * 0.8f, o.Top, null, null);
            Shell(b, Garment.Jacket, member, V, UV, W, T, weld, gPos, gNrm, adj, 24 + o.Relax, i => (rib[i] ? 0.02f : 0.026f) + e * 0.6f, o.JacketMat, rib, o.Rib);
            // Sneakers are modelled, not shrink-wrapped: a shell over bare feet shows toes.
            foreach (string sd in new[] { "_l", "_r" })
                Sneaker(b, J("foot" + sd), J("ball" + sd), Bi("foot" + sd), Bi("ball" + sd), o);
            if (o.Chechia) Chechia(b, V, W, Bi("Head"), o.Hat);
        }

        /// Pulls each vertex toward the bone segments it is skinned to, blended by its weights so
        /// there are no seams. Head, hands and feet are left alone.
        static void Slimmed(Vector3[] V, BoneWeight[] W, Transform[] bones, System.Func<string, Vector3> J, float amount)
        {
            var seg = new Dictionary<string, (string child, float keep)>
            {
                ["pelvis"] = ("spine_01", 0.94f), ["spine_01"] = ("spine_02", 0.86f), ["spine_02"] = ("spine_03", 0.84f),
                ["spine_03"] = ("neck_01", 0.8f), ["neck_01"] = ("Head", 0.92f),
                ["clavicle_l"] = ("upperarm_l", 0.84f), ["clavicle_r"] = ("upperarm_r", 0.84f),
                ["upperarm_l"] = ("lowerarm_l", 0.76f), ["upperarm_r"] = ("lowerarm_r", 0.76f),
                ["lowerarm_l"] = ("hand_l", 0.86f), ["lowerarm_r"] = ("hand_r", 0.86f),
                ["thigh_l"] = ("calf_l", 0.84f), ["thigh_r"] = ("calf_r", 0.84f),
                ["calf_l"] = ("foot_l", 0.9f), ["calf_r"] = ("foot_r", 0.9f),
            };
            var a = new Vector3[bones.Length]; var c = new Vector3[bones.Length]; var keep = new float[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                keep[i] = 1f;
                if (!seg.TryGetValue(bones[i].name, out var sd)) continue;
                a[i] = J(bones[i].name); c[i] = J(sd.child);
                keep[i] = Mathf.Lerp(1f, sd.keep, amount);
            }
            Vector3 Pulled(Vector3 p, int bi)
            {
                if (keep[bi] >= 1f) return p;
                Vector3 d = c[bi] - a[bi];
                float t = Mathf.Clamp01(Vector3.Dot(p - a[bi], d) / d.sqrMagnitude);
                Vector3 axis = a[bi] + d * t;
                return axis + (p - axis) * keep[bi];
            }
            for (int i = 0; i < V.Length; i++)
            {
                var w = W[i];
                Vector3 p = V[i];
                V[i] = Pulled(p, w.boneIndex0) * w.weight0 + Pulled(p, w.boneIndex1) * w.weight1 +
                       Pulled(p, w.boneIndex2) * w.weight2 + Pulled(p, w.boneIndex3) * w.weight3;
                float sum = w.weight0 + w.weight1 + w.weight2 + w.weight3;
                if (sum > 0f && Mathf.Abs(sum - 1f) > 1e-4f) V[i] += p * (1f - sum);
            }
        }

        /// Lofted low-top sneaker: heel counter, instep, rounded toe box, cupsole.
        /// Skinned to the foot and toe bones so it bends at the ball of the foot.
        static void Sneaker(Builder b, Vector3 foot, Vector3 ball, int footBone, int ballBone, Outfit o)
        {
            // mesh space: +Z up, -Y forward
            float heelY = foot.y + 0.058f, toeY = ball.y - 0.098f;
            const int rings = 18, seg = 20;
            float[] wT = { 0f, 0.1f, 0.4f, 0.7f, 0.88f, 1f };
            float[] wV = { 0.064f, 0.088f, 0.096f, 0.108f, 0.1f, 0.036f };
            float[] hT = { 0f, 0.22f, 0.5f, 0.78f, 0.93f, 1f };
            float[] hV = { 0.105f, 0.128f, 0.088f, 0.064f, 0.05f, 0.03f };
            float Curve(float[] ts, float[] vs, float t)
            {
                for (int i = 0; i < ts.Length - 1; i++)
                    if (t <= ts[i + 1]) return Mathf.Lerp(vs[i], vs[i + 1], Mathf.SmoothStep(0f, 1f, (t - ts[i]) / (ts[i + 1] - ts[i])));
                return vs[vs.Length - 1];
            }
            float sole = -0.004f, soleTop = 0.024f;
            var ringStart = new int[rings];
            var center = new Vector3[rings];
            for (int r = 0; r < rings; r++)
            {
                float t = r / (rings - 1f);
                float y = Mathf.Lerp(heelY, toeY, t);
                float w = Curve(wT, wV, t), h = Curve(hT, hV, t);
                float zc = sole + h * 0.5f;
                center[r] = new Vector3(foot.x, y, zc);
                float ballW = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ball.y + 0.03f, ball.y - 0.03f, y));
                ringStart[r] = b.V.Count;
                for (int k = 0; k < seg; k++)
                {
                    float a = k / (float)seg * Mathf.PI * 2f;
                    float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    const float n = 2.6f;   // superellipse: boxy sides, flat sole
                    float px = Mathf.Sign(ca) * Mathf.Pow(Mathf.Abs(ca), 2f / n) * w * 0.5f;
                    float pz = Mathf.Sign(sa) * Mathf.Pow(Mathf.Abs(sa), 2f / n) * h * 0.5f;
                    var p = new Vector3(foot.x + px, y, zc + pz);
                    if (p.z < sole) p.z = sole;
                    b.V.Add(p);
                    b.N.Add(Vector3.zero);
                    b.UV.Add(new Vector2(k / (float)seg * 2f, (y - heelY) * 6f));
                    b.W.Add(new BoneWeight { boneIndex0 = footBone, weight0 = 1f - ballW, boneIndex1 = ballBone, weight1 = ballW });
                }
            }
            var leather = b.Sub(o.Leather);
            var soleTris = b.Sub(o.Sole);
            void Tri(int i0, int i1, int i2)
            {
                bool isSole = b.V[i0].z < soleTop && b.V[i1].z < soleTop && b.V[i2].z < soleTop;
                var dst = isSole ? soleTris : leather;
                dst.Add(i0); dst.Add(i1); dst.Add(i2);
            }
            // Orientation test: the first quad's normal must point away from the ring centre.
            int a0 = ringStart[0], b0 = ringStart[1];
            Vector3 fn = Vector3.Cross(b.V[b0] - b.V[a0], b.V[a0 + 1] - b.V[a0]);
            bool flip = Vector3.Dot(fn, b.V[a0] - center[0]) < 0f;
            for (int r = 0; r < rings - 1; r++)
                for (int k = 0; k < seg; k++)
                {
                    int i00 = ringStart[r] + k, i01 = ringStart[r] + (k + 1) % seg;
                    int i10 = ringStart[r + 1] + k, i11 = ringStart[r + 1] + (k + 1) % seg;
                    if (!flip) { Tri(i00, i10, i01); Tri(i01, i10, i11); }
                    else { Tri(i00, i01, i10); Tri(i01, i11, i10); }
                }
            // heel and toe caps
            foreach (int r in new[] { 0, rings - 1 })
            {
                int c = b.V.Count;
                b.V.Add(center[r]); b.N.Add(Vector3.zero); b.UV.Add(Vector2.zero);
                b.W.Add(b.W[ringStart[r]]);
                // Cap must face away from the shoe (backwards at the heel, forwards at the toe).
                Vector3 outward = r == 0 ? center[0] - center[1] : center[rings - 1] - center[rings - 2];
                int j0 = ringStart[r], j1 = ringStart[r] + 1;
                bool capFlip = Vector3.Dot(Vector3.Cross(b.V[j1] - center[r], b.V[j0] - center[r]), outward) < 0f;
                for (int k = 0; k < seg; k++)
                {
                    int i0 = ringStart[r] + k, i1 = ringStart[r] + (k + 1) % seg;
                    if (capFlip) Tri(c, i0, i1); else Tri(c, i1, i0);
                }
            }
            // smooth normals
            int first = ringStart[0], last = b.V.Count;
            var acc = new Vector3[last - first];
            foreach (var list in new[] { leather, soleTris })
                for (int t = 0; t < list.Count; t += 3)
                {
                    int i0 = list[t], i1 = list[t + 1], i2 = list[t + 2];
                    if (i0 < first) continue;
                    Vector3 nn = Vector3.Cross(b.V[i1] - b.V[i0], b.V[i2] - b.V[i0]);
                    acc[i0 - first] += nn; acc[i1 - first] += nn; acc[i2 - first] += nn;
                }
            for (int i = first; i < last; i++) b.N[i] = acc[i - first].normalized;
        }

        /// Duplicates the garment's body triangles, relaxes them (fabric does not follow every
        /// muscle) and pushes them out along the surface normal.
        static void Shell(Builder b, Garment g, Dictionary<Garment, bool[]> member, Vector3[] V, Vector2[] UV, BoneWeight[] W,
                          int[] T, int[] weld, List<Vector3> gPos, List<Vector3> gNrm, List<HashSet<int>> adj,
                          int smoothIters, System.Func<int, float> offset, Material mat, bool[] altMask, Material altMat)
        {
            var mem = member[g];
            var tris = new List<int>();
            for (int t = 0; t < T.Length; t += 3)
                if (mem[T[t]] && mem[T[t + 1]] && mem[T[t + 2]]) { tris.Add(T[t]); tris.Add(T[t + 1]); tris.Add(T[t + 2]); }
            if (tris.Count == 0) return;

            // groups that belong to this garment
            var inG = new HashSet<int>();
            foreach (int i in tris) inG.Add(weld[i]);
            var pos = new Dictionary<int, Vector3>();
            foreach (int gi in inG) pos[gi] = gPos[gi];
            for (int it = 0; it < smoothIters; it++)
            {
                var next = new Dictionary<int, Vector3>(pos.Count);
                // Taubin λ|μ smoothing: removes muscle detail without shrinking the garment.
                float k = (it % 2 == 0) ? 0.5f : -0.53f;
                foreach (var kv in pos)
                {
                    Vector3 sum = Vector3.zero; int n = 0;
                    foreach (int nb in adj[kv.Key]) if (pos.TryGetValue(nb, out var q)) { sum += q; n++; }
                    next[kv.Key] = n > 0 ? kv.Value + (sum / n - kv.Value) * k : kv.Value;
                }
                pos = next;
            }

            var remap = new Dictionary<int, int>();
            int Vert(int i)
            {
                if (remap.TryGetValue(i, out int r)) return r;
                int gi = weld[i];
                Vector3 n = gNrm[gi];
                float o = offset(i);
                Vector3 sm = pos[gi];
                // Skin hidden under the garment is removed, so the relaxed surface may dip slightly
                // below it; only clamp deep dips (which would show at the hems).
                float d = Vector3.Dot(sm - gPos[gi], n);
                Vector3 p = sm + n * (d < -o ? o + (-o - d) : o);
                r = b.V.Count;
                b.V.Add(p); b.N.Add(n); b.UV.Add(UV[i]); b.W.Add(W[i]);
                remap[i] = r;
                return r;
            }
            var main = b.Sub(mat);
            var alt = altMat != null ? b.Sub(altMat) : null;
            for (int t = 0; t < tris.Count; t += 3)
            {
                int a = tris[t], c = tris[t + 1], d = tris[t + 2];
                bool useAlt = alt != null && altMask != null && (altMask[a] || altMask[c] || altMask[d]);
                var dst = useAlt ? alt : main;
                dst.Add(Vert(a)); dst.Add(Vert(c)); dst.Add(Vert(d));
            }
            // Smooth shading across the shell: average face normals per welded group.
            var acc = new Dictionary<int, Vector3>();
            for (int t = 0; t < tris.Count; t += 3)
            {
                Vector3 p0 = b.V[remap[tris[t]]], p1 = b.V[remap[tris[t + 1]]], p2 = b.V[remap[tris[t + 2]]];
                Vector3 fn = Vector3.Cross(p1 - p0, p2 - p0);
                for (int k = 0; k < 3; k++) { int gi = weld[tris[t + k]]; acc.TryGetValue(gi, out var x); acc[gi] = x + fn; }
            }
            foreach (var kv in remap)
                if (acc.TryGetValue(weld[kv.Key], out var fnSum) && fnSum.sqrMagnitude > 1e-12f)
                {
                    var fnN = fnSum.normalized;
                    // keep the orientation of the source normal
                    b.N[kv.Value] = Vector3.Dot(fnN, gNrm[weld[kv.Key]]) < 0f ? -fnN : fnN;
                }
        }

        // ================================================================ animator

        static AnimationClip Clip(string n) =>
            AssetDatabase.LoadAllAssetsAtPath(AnimFbx).OfType<AnimationClip>().First(c => c.name == "Rig|" + n);

        static AnimatorController BuildAnimator()
        {
            string path = Root + "/Protagonist.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);

            void P(string n, AnimatorControllerParameterType t) => ctrl.AddParameter(n, t);
            foreach (var n in new[] { "Speed", "VerticalSpeed", "AimPitch" }) P(n, AnimatorControllerParameterType.Float);
            foreach (var n in new[] { "Grounded", "Crouch", "Armed", "Aiming", "Dead", "Driving", "Swimming", "Sit", "Dance", "Talk", "Push" }) P(n, AnimatorControllerParameterType.Bool);
            foreach (var n in new[] { "Jump", "Roll", "Punch", "Shoot", "Reload", "Hit", "Interact", "PickUp" }) P(n, AnimatorControllerParameterType.Trigger);
            foreach (var n in new[] { "PunchIndex", "HitIndex" }) P(n, AnimatorControllerParameterType.Int);
            var grounded = ctrl.parameters.First(p => p.name == "Grounded"); grounded.defaultBool = true;
            ctrl.parameters = ctrl.parameters.Select(p => p.name == "Grounded" ? grounded : p).ToArray();

            var baseLayer = ctrl.layers[0];
            baseLayer.iKPass = true;
            var sm = baseLayer.stateMachine;

            AnimatorState State(string name, Motion m, Vector3 pos, float speed = 1f)
            {
                var s = sm.AddState(name, pos);
                s.motion = m; s.speed = speed; s.writeDefaultValues = true;
                return s;
            }
            BlendTree Tree(string name, string param, params (string clip, float th)[] items)
            {
                var bt = new BlendTree { name = name, blendParameter = param, blendType = BlendTreeType.Simple1D, useAutomaticThresholds = false };
                AssetDatabase.AddObjectToAsset(bt, ctrl);
                foreach (var (c, th) in items) bt.AddChild(Clip(c), th);
                return bt;
            }
            AnimatorStateTransition T(AnimatorState a, AnimatorState b2, float dur, float exit = -1f)
            {
                var t = a.AddTransition(b2);
                t.duration = dur; t.hasExitTime = exit >= 0f; if (exit >= 0f) t.exitTime = exit;
                return t;
            }
            AnimatorStateTransition Any(AnimatorState b2, float dur)
            {
                var t = sm.AddAnyStateTransition(b2);
                t.duration = dur; t.hasExitTime = false; t.canTransitionToSelf = false;
                return t;
            }

            var loco = State("Locomotion", Tree("LocomotionTree", "Speed",
                ("Idle_Loop", 0f), ("Walk_Loop", 1.6f), ("Jog_Fwd_Loop", 4.2f), ("Sprint_Loop", 6.5f)), new Vector3(300, 0));
            sm.defaultState = loco;
            var crouch = State("Crouch", Tree("CrouchTree", "Speed", ("Crouch_Idle_Loop", 0f), ("Crouch_Fwd_Loop", 1.4f)), new Vector3(300, 120));
            var jumpStart = State("JumpStart", Clip("Jump_Start"), new Vector3(600, -120), 2.6f);
            var air = State("Airborne", Clip("Jump_Loop"), new Vector3(800, -120));
            var land = State("Land", Clip("Jump_Land"), new Vector3(800, 0), 1.8f);
            var roll = State("Roll", Clip("Roll"), new Vector3(600, 120), 1.9f);
            var jab = State("Jab", Clip("Punch_Jab"), new Vector3(600, 220), 1.3f);
            var cross = State("Cross", Clip("Punch_Cross"), new Vector3(600, 300), 1.3f);
            var hitChest = State("HitChest", Clip("Hit_Chest"), new Vector3(900, 220));
            var hitHead = State("HitHead", Clip("Hit_Head"), new Vector3(900, 300));
            var death = State("Death", Clip("Death01"), new Vector3(900, 400));
            var drive = State("Drive", Clip("Driving_Loop"), new Vector3(0, 220));
            var swim = State("Swim", Tree("SwimTree", "Speed", ("Swim_Idle_Loop", 0f), ("Swim_Fwd_Loop", 2f)), new Vector3(0, 300));
            var interact = State("Interact", Clip("Interact"), new Vector3(0, -120), 1.2f);
            var pick = State("PickUp", Clip("PickUp_Table"), new Vector3(0, -200));
            var push = State("Push", Clip("Push_Loop"), new Vector3(150, -200));
            var sitIn = State("SitEnter", Clip("Sitting_Enter"), new Vector3(0, 420));
            var sitIdle = State("SitIdle", Clip("Sitting_Idle_Loop"), new Vector3(200, 420));
            var sitOut = State("SitExit", Clip("Sitting_Exit"), new Vector3(400, 420));
            var dance = State("Dance", Clip("Dance_Loop"), new Vector3(150, -300));
            var talk = State("Talk", Clip("Idle_Talking_Loop"), new Vector3(300, -300));

            // Locomotion ↔ crouch
            T(loco, crouch, 0.2f).AddCondition(AnimatorConditionMode.If, 0, "Crouch");
            T(crouch, loco, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0, "Crouch");
            // Jumping and falling
            foreach (var from in new[] { loco, crouch, land })
            {
                T(from, jumpStart, 0.08f).AddCondition(AnimatorConditionMode.If, 0, "Jump");
                var f = T(from, air, 0.25f);
                f.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
                f.AddCondition(AnimatorConditionMode.Less, -3.5f, "VerticalSpeed");
            }
            T(jumpStart, air, 0.12f, 0.55f);
            var jl = T(jumpStart, land, 0.1f); jl.AddCondition(AnimatorConditionMode.If, 0, "Grounded"); jl.AddCondition(AnimatorConditionMode.Less, 0f, "VerticalSpeed");
            T(air, land, 0.08f).AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            T(land, loco, 0.25f, 0.55f);
            T(land, loco, 0.15f).AddCondition(AnimatorConditionMode.Greater, 2.5f, "Speed");

            // One-shots
            Any(roll, 0.08f).AddCondition(AnimatorConditionMode.If, 0, "Roll");
            T(roll, loco, 0.2f, 0.85f);
            var aj = Any(jab, 0.08f); aj.AddCondition(AnimatorConditionMode.If, 0, "Punch"); aj.AddCondition(AnimatorConditionMode.Equals, 0, "PunchIndex");
            var ac = Any(cross, 0.08f); ac.AddCondition(AnimatorConditionMode.If, 0, "Punch"); ac.AddCondition(AnimatorConditionMode.Equals, 1, "PunchIndex");
            T(jab, loco, 0.2f, 0.75f); T(cross, loco, 0.2f, 0.8f);
            var hc = Any(hitChest, 0.05f); hc.AddCondition(AnimatorConditionMode.If, 0, "Hit"); hc.AddCondition(AnimatorConditionMode.Equals, 0, "HitIndex");
            var hh = Any(hitHead, 0.05f); hh.AddCondition(AnimatorConditionMode.If, 0, "Hit"); hh.AddCondition(AnimatorConditionMode.Equals, 1, "HitIndex");
            T(hitChest, loco, 0.2f, 0.9f); T(hitHead, loco, 0.2f, 0.9f);
            Any(death, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "Dead");
            T(death, loco, 0.4f).AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");
            T(loco, interact, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "Interact");
            T(interact, loco, 0.25f, 0.9f);
            T(loco, pick, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "PickUp");
            T(pick, loco, 0.25f, 0.9f);

            // Looping modes
            Any(drive, 0.2f).AddCondition(AnimatorConditionMode.If, 0, "Driving");
            T(drive, loco, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0, "Driving");
            Any(swim, 0.3f).AddCondition(AnimatorConditionMode.If, 0, "Swimming");
            T(swim, loco, 0.3f).AddCondition(AnimatorConditionMode.IfNot, 0, "Swimming");
            T(loco, push, 0.2f).AddCondition(AnimatorConditionMode.If, 0, "Push");
            T(push, loco, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0, "Push");
            T(loco, sitIn, 0.2f).AddCondition(AnimatorConditionMode.If, 0, "Sit");
            T(sitIn, sitIdle, 0.15f, 0.95f);
            T(sitIdle, sitOut, 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0, "Sit");
            T(sitOut, loco, 0.2f, 0.9f);
            T(loco, dance, 0.25f).AddCondition(AnimatorConditionMode.If, 0, "Dance");
            T(dance, loco, 0.25f).AddCondition(AnimatorConditionMode.IfNot, 0, "Dance");
            T(loco, talk, 0.25f).AddCondition(AnimatorConditionMode.If, 0, "Talk");
            T(talk, loco, 0.25f).AddCondition(AnimatorConditionMode.IfNot, 0, "Talk");

            // ---- upper-body pistol layer
            var mask = new AvatarMask { name = "UpperBody" };
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                var part = (AvatarMaskBodyPart)i;
                bool on = part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head ||
                          part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm ||
                          part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers ||
                          part == AvatarMaskBodyPart.LeftHandIK || part == AvatarMaskBodyPart.RightHandIK;
                mask.SetHumanoidBodyPartActive(part, on);
            }
            AssetDatabase.AddObjectToAsset(mask, ctrl);
            ctrl.AddLayer("Arms");
            var layers = ctrl.layers;
            layers[1].avatarMask = mask;
            layers[1].defaultWeight = 0f;
            layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
            layers[0] = baseLayer;
            ctrl.layers = layers;
            var am = ctrl.layers[1].stateMachine;
            AnimatorState AState(string n, Motion m, Vector3 pos, float speed = 1f) { var s = am.AddState(n, pos); s.motion = m; s.speed = speed; return s; }
            var aimTree = new BlendTree { name = "AimTree", blendParameter = "AimPitch", blendType = BlendTreeType.Simple1D, useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(aimTree, ctrl);
            aimTree.AddChild(Clip("Pistol_Aim_Down"), -1f);
            aimTree.AddChild(Clip("Pistol_Aim_Neutral"), 0f);
            aimTree.AddChild(Clip("Pistol_Aim_Up"), 1f);
            var hold = AState("PistolIdle", Clip("Pistol_Idle_Loop"), new Vector3(300, 0));
            am.defaultState = hold;
            var aim = AState("Aim", aimTree, new Vector3(550, 0));
            var shoot = AState("Shoot", Clip("Pistol_Shoot"), new Vector3(550, 120), 1.4f);
            var reload = AState("Reload", Clip("Pistol_Reload"), new Vector3(300, 120));
            AnimatorStateTransition AT(AnimatorState a, AnimatorState b2, float dur, float exit = -1f)
            {
                var t = a.AddTransition(b2); t.duration = dur; t.hasExitTime = exit >= 0f; if (exit >= 0f) t.exitTime = exit; return t;
            }
            AT(hold, aim, 0.12f).AddCondition(AnimatorConditionMode.If, 0, "Aiming");
            AT(aim, hold, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0, "Aiming");
            AT(aim, shoot, 0.03f).AddCondition(AnimatorConditionMode.If, 0, "Shoot");
            AT(shoot, aim, 0.1f, 0.7f);
            AT(hold, reload, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "Reload");
            AT(aim, reload, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "Reload");
            AT(reload, hold, 0.2f, 0.92f);

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        // ================================================================ install

        static void Install(GameObject prefab)
        {
            var player = GameObject.Find("Player");
            if (player == null) { Debug.LogWarning("[Protagonist] No Player in the open scene; prefab built only."); return; }
            var cc = player.GetComponent<CharacterController>();

            // Retire the previous mannequin rather than deleting it.
            var old = player.transform.Find(ProtagonistController.AvatarChildName);
            if (old != null && !old.name.EndsWith("_Legacy"))
            {
                if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(old.gameObject) == PrefabPath)
                    Object.DestroyImmediate(old.gameObject);
                else { old.name = "HumanoidAvatar_Mannequin_Legacy"; old.gameObject.SetActive(false); }
            }

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, player.transform);
            inst.name = ProtagonistController.AvatarChildName;
            float feet = cc != null ? cc.center.y - cc.height * 0.5f : -0.9f;
            float skin = cc != null ? cc.skinWidth : 0.08f;
            inst.transform.localPosition = new Vector3(0f, feet - skin, 0f);
            // The source mesh faces -Z; turn it to face the controller's forward.
            inst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            // The Player capsule is scaled (0.7, 1, 0.7). A humanoid under a non-uniform scale is
            // squashed and solved ~40 cm too high, so cancel the parent scale: world scale = 1.
            Vector3 ps = player.transform.lossyScale;
            inst.transform.localScale = new Vector3(1f / ps.x, 1f / ps.y, 1f / ps.z);

            var capsule = player.GetComponent<MeshRenderer>();
            if (capsule != null) capsule.enabled = false;
            var legacy = player.GetComponent<HumanoidLocomotion>();
            if (legacy != null) legacy.enabled = false;
            var proc = player.GetComponent<ProceduralCharacterAnimator>();
            if (proc != null) proc.enabled = false;

            var pc = player.GetComponent<ProtagonistController>();
            if (pc == null) pc = player.AddComponent<ProtagonistController>();
            pc.animator = inst.GetComponent<Animator>();
            EditorUtility.SetDirty(pc);
            EditorSceneManager.MarkSceneDirty(player.scene);
        }
    }
}
