using System.Collections.Generic;
using System.IO;
using Tunisia.World.City;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tunisia.EditorTools.City
{
    /// One URP Lit material per city material slot, tuned for the Tunis palette:
    /// lime-white walls, Sidi-Bou-Said blue persiennes, cream stone, dark glass.
    public static class CityMaterialLibrary
    {
        public const string Folder = "Assets/Generated/City/Materials";

        enum Blend { Opaque, Cutout, Transparent }

        sealed class Def
        {
            public Color Color = Color.white;
            public float Smooth = 0.2f, Metal = 0f, Tile = 1f, TileV = 0f, NormalScale = 1f;
            public string Tex;
            public Blend Mode = Blend.Opaque;
            public bool TwoSided;
            public Color Emission = Color.black;
        }

        static Color H(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        static Dictionary<M, Def> Defs()
        {
            var d = new Dictionary<M, Def>();
            void P(M m, Color c, float smooth, string tex = null, float tile = 1f, float metal = 0f) =>
                d[m] = new Def { Color = c, Smooth = smooth, Tex = tex, Tile = tile, Metal = metal };

            // Walls: albedo values tuned to read as sunlit lime render (not pure white, so bloom stays sane)
            P(M.WallWhite, H("#EDEBE4"), 0.12f, "Plaster", 3f);
            P(M.WallCream, H("#E6D9BE"), 0.12f, "Plaster", 3f);
            P(M.WallSand, H("#D9C29A"), 0.12f, "Plaster", 3f);
            P(M.WallOchre, H("#D2A86B"), 0.1f, "Plaster", 3f);
            P(M.WallGrey, H("#C9C7C1"), 0.12f, "Plaster", 3f);
            P(M.WallPeach, H("#E3C3A6"), 0.12f, "Plaster", 3f);
            P(M.StoneTrim, H("#E2D7C1"), 0.18f, "Stone", 2.4f);
            P(M.StoneDark, H("#6E6A63"), 0.25f, "Stone", 2.4f);
            P(M.ConcreteWhite, H("#E4E2DC"), 0.12f, "Concrete", 4f);
            P(M.ConcreteGrey, H("#A9A7A1"), 0.12f, "Concrete", 4f);
            P(M.ConcreteBrown, H("#9E8E7C"), 0.1f, "Concrete", 4f);

            P(M.Glass, H("#3A4B58"), 0.94f, null, 1f, 0.55f);
            P(M.GlassBlue, H("#1C4F86"), 0.94f, null, 1f, 0.35f);
            P(M.GlassBronze, H("#5A4A3A"), 0.93f, null, 1f, 0.5f);
            // Shop windows read as lit interiors (warm), not black holes.
            P(M.GlassShop, H("#3C3F3D"), 0.9f, null, 1f, 0.1f);
            d[M.GlassShop].Emission = H("#6A5236");
            P(M.Curtain, H("#D8CDB8"), 0.1f, "Fabric", 1f);

            P(M.FrameDark, H("#2B2D2F"), 0.35f, null, 1f, 0.4f);
            P(M.FrameWhite, H("#E9E8E3"), 0.3f);
            P(M.FrameAlu, H("#A6A9AB"), 0.45f, null, 1f, 0.6f);

            P(M.ShutterBlue, H("#2D6FA8"), 0.3f, "Louver", 1f);
            P(M.ShutterGreen, H("#3E6B4A"), 0.3f, "Louver", 1f);
            P(M.ShutterWhite, H("#E3E1DA"), 0.3f, "Louver", 1f);
            P(M.ShutterBrown, H("#6B4D35"), 0.3f, "Louver", 1f);
            P(M.RollerGrey, H("#9EA2A3"), 0.35f, "Roller", 1f, 0.5f);
            P(M.RollerBlue, H("#3C6E9E"), 0.35f, "Roller", 1f, 0.3f);
            P(M.RollerGreen, H("#4C7A55"), 0.35f, "Roller", 1f, 0.3f);

            d[M.Iron] = new Def { Color = H("#1E1F21"), Smooth = 0.35f, Metal = 0.5f, Tex = "Railing", Tile = 1f, Mode = Blend.Cutout, TwoSided = true };
            P(M.Door, H("#7A5236"), 0.3f, "Planks", 1f);
            P(M.DoorBlue, H("#2463A6"), 0.35f, "Planks", 1f);
            P(M.DoorGreen, H("#2F6B48"), 0.35f, "Planks", 1f);

            foreach (var (m, c) in new[] { (M.AwningGreen, "#2E6B3F"), (M.AwningRed, "#9E2328"), (M.AwningBlue, "#24527F") })
                d[m] = new Def { Color = H(c), Smooth = 0.1f, Tex = "Fabric", Tile = 1f, TwoSided = true };
            d[M.AwningStripe] = new Def { Color = Color.white, Smooth = 0.1f, Tex = "AwningStripes", Tile = 1f, TwoSided = true };

            foreach (var (m, tex) in new[] { (M.SignGreen, "SignGreen"), (M.SignRed, "SignRed"), (M.SignBlue, "SignBlue"), (M.SignYellow, "SignYellow"), (M.SignWhite, "SignWhite") })
                d[m] = new Def { Color = Color.white, Smooth = 0.55f, Tex = tex, Tile = 4f, TileV = 0.64f };

            P(M.Roof, H("#DAD6CE"), 0.08f, "Roof", 6f);
            P(M.RoofTile, H("#A55A3C"), 0.15f, "Roof", 3f);
            P(M.AcUnit, H("#DCDCD8"), 0.35f, "Louver", 0.6f);
            P(M.Tank, H("#ECECE8"), 0.45f);
            P(M.Metal, H("#6F7275"), 0.45f, null, 1f, 0.8f);
            P(M.SolarPanel, Color.white, 0.85f, "Solar", 1f, 0.2f);

            P(M.Asphalt, Color.white, 0.18f, "Asphalt", 8f);
            P(M.Sidewalk, H("#E4E0D8"), 0.15f, "Sidewalk", 2f);
            P(M.Curb, H("#B4B0A8"), 0.2f, "Stone", 1.2f);
            P(M.Marking, Color.white, 0.25f, "Paint", 2f);
            P(M.Cobble, Color.white, 0.2f, "Cobble", 2f);
            P(M.Plaza, H("#BDB3A2"), 0.12f, "Sidewalk", 3f);
            P(M.Grass, Color.white, 0.08f, "Grass", 3f);
            P(M.Soil, H("#4A3A2C"), 0.05f, "Cobble", 1f);

            P(M.Bark, Color.white, 0.1f, "Bark", 1f);
            P(M.Foliage, Color.white, 0.18f, "Foliage", 1.5f);
            d[M.PalmFrond] = new Def { Color = Color.white, Smooth = 0.2f, Tex = "PalmFrond", Tile = 1f, Mode = Blend.Cutout, TwoSided = true };
            P(M.PalmTrunk, H("#E6D2B0"), 0.1f, "Bark", 0.8f);

            P(M.TowerGranite, Color.white, 0.55f, "Granite", 2f);
            P(M.TowerFrame, H("#D9D8D3"), 0.45f, null, 1f, 0.35f);
            P(M.Gold, H("#D8AE55"), 0.72f, null, 1f, 1f);
            d[M.Dial] = new Def { Color = Color.white, Smooth = 0.5f, Tex = "ClockDial", Tile = 1f, Emission = H("#3A3A36") };
            P(M.Hands, H("#141516"), 0.5f, null, 1f, 0.6f);
            P(M.Water, Color.white, 0.96f, "Water", 4f);
            d[M.Spray] = new Def { Color = new Color(0.92f, 0.97f, 1f, 0.55f), Smooth = 0.9f, Mode = Blend.Transparent };
            P(M.FountainStone, H("#D8D2C6"), 0.3f, "Stone", 2.4f);

            P(M.LampPost, H("#1B1C1D"), 0.45f, null, 1f, 0.7f);
            d[M.LampGlass] = new Def { Color = H("#FFF1D6"), Smooth = 0.9f, Emission = H("#FFD9A0") * 1.6f };
            d[M.FlagRed] = new Def { Color = Color.white, Smooth = 0.15f, Tex = "FlagTunisia", Tile = 1f, TwoSided = true };
            P(M.TrafficLight, H("#2A2C2E"), 0.4f, null, 1f, 0.5f);
            d[M.TrafficRed] = new Def { Color = H("#FF2A1F"), Smooth = 0.9f, Emission = H("#FF2A1F") * 2.5f };
            d[M.TrafficGreen] = new Def { Color = H("#2AFF7A"), Smooth = 0.9f, Emission = H("#1FD86A") * 1.2f };
            P(M.Bench, H("#2E4A39"), 0.3f, "Planks", 1f);

            P(M.CathedralStone, H("#D9C6A2"), 0.15f, "Stone", 3f);
            P(M.GateStone, H("#CFAE7E"), 0.12f, "Stone", 3f);
            return d;
        }

        /// Creates/updates every material and returns them indexed by slot.
        public static Material[] Ensure(bool regenerateTextures)
        {
            Directory.CreateDirectory(Folder);
            var tex = LoadOrBuildTextures(regenerateTextures);
            var defs = Defs();
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var result = new Material[(int)M.Count];
            for (int i = 0; i < (int)M.Count; i++)
            {
                var m = (M)i;
                if (!defs.TryGetValue(m, out var def)) def = new Def { Color = Color.magenta };
                string path = $"{Folder}/City_{m}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) { mat = new Material(lit); AssetDatabase.CreateAsset(mat, path); }
                mat.shader = lit;
                Apply(mat, def, tex);
                EditorUtility.SetDirty(mat);
                result[i] = mat;
            }
            AssetDatabase.SaveAssets();
            return result;
        }

        static void Apply(Material mat, Def def, Dictionary<string, CityTextureFactory.TexPair> tex)
        {
            mat.SetColor("_BaseColor", def.Color);
            mat.SetFloat("_Smoothness", def.Smooth);
            mat.SetFloat("_Metallic", def.Metal);
            mat.SetFloat("_EnvironmentReflections", 1f);
            mat.SetFloat("_SpecularHighlights", 1f);
            if (def.Tex != null && Cc0Tiling(def.Tex, out float cc0Tile, out float cc0Normal))
            {
                def.Tile = cc0Tile;
                def.NormalScale = cc0Normal;
            }
            Vector2 scale = new Vector2(1f / Mathf.Max(0.01f, def.Tile), 1f / Mathf.Max(0.01f, def.TileV > 0f ? def.TileV : def.Tile));
            if (def.Tex != null && tex.TryGetValue(def.Tex, out var pair))
            {
                mat.SetTexture("_BaseMap", pair.Albedo);
                mat.SetTextureScale("_BaseMap", scale);
                if (pair.Normal != null)
                {
                    mat.SetTexture("_BumpMap", pair.Normal);
                    mat.SetFloat("_BumpScale", def.NormalScale);
                    mat.EnableKeyword("_NORMALMAP");
                }
                else { mat.SetTexture("_BumpMap", null); mat.DisableKeyword("_NORMALMAP"); }
            }
            else
            {
                mat.SetTexture("_BaseMap", null);
                mat.SetTexture("_BumpMap", null);
                mat.DisableKeyword("_NORMALMAP");
            }

            // Surface type
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetFloat("_AlphaClip", 0f);
            switch (def.Mode)
            {
                case Blend.Opaque:
                    mat.SetFloat("_Surface", 0f);
                    mat.SetFloat("_SrcBlend", (float)BlendMode.One);
                    mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
                    mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                    mat.SetFloat("_DstBlendAlpha", (float)BlendMode.Zero);
                    mat.SetFloat("_ZWrite", 1f);
                    mat.SetOverrideTag("RenderType", "Opaque");
                    mat.renderQueue = (int)RenderQueue.Geometry;
                    break;
                case Blend.Cutout:
                    mat.SetFloat("_Surface", 0f);
                    mat.SetFloat("_AlphaClip", 1f);
                    mat.SetFloat("_Cutoff", 0.5f);
                    mat.SetFloat("_SrcBlend", (float)BlendMode.One);
                    mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
                    mat.SetFloat("_ZWrite", 1f);
                    mat.EnableKeyword("_ALPHATEST_ON");
                    mat.SetOverrideTag("RenderType", "TransparentCutout");
                    mat.renderQueue = (int)RenderQueue.AlphaTest;
                    break;
                case Blend.Transparent:
                    mat.SetFloat("_Surface", 1f);
                    mat.SetFloat("_Blend", 0f);
                    mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                    mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                    mat.SetFloat("_ZWrite", 0f);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.renderQueue = (int)RenderQueue.Transparent;
                    break;
            }
            mat.SetFloat("_Cull", def.TwoSided ? (float)CullMode.Off : (float)CullMode.Back);

            if (def.Emission.maxColorComponent > 0f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", def.Emission);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }
            mat.enableInstancing = true;
        }

        /// Photo-scanned CC0 sets from ambientCG (Assets/ThirdParty/AmbientCG, logged in LICENSES.md)
        /// replace the procedural texture of the same name. Albedo brightness was matched to the
        /// procedural original so the palette tints keep their look. tile = metres per repeat.
        static readonly (string slot, string id, float tile, float normal)[] Cc0 =
        {
            ("Plaster", "Plaster003", 2.5f, 0.7f),
            ("Concrete", "Concrete034", 3f, 0.5f),
            ("Asphalt", "Asphalt031", 4f, 0.7f),
            ("Sidewalk", "PavingStones136", 2.4f, 0.8f),
            ("Cobble", "PavingStones046", 1.6f, 1f),
        };

        static bool TryCc0(string slot, out CityTextureFactory.TexPair pair)
        {
            pair = default;
            foreach (var c in Cc0)
            {
                if (c.slot != slot) continue;
                string dir = ThirdPartyTextureImport.Root + c.id + "/" + c.id;
                var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "_Color.jpg");
                if (albedo == null) return false;
                pair = new CityTextureFactory.TexPair { Albedo = albedo, Normal = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "_NormalGL.jpg") };
                return true;
            }
            return false;
        }

        static bool Cc0Tiling(string slot, out float tile, out float normal)
        {
            foreach (var c in Cc0)
                if (c.slot == slot && AssetDatabase.LoadAssetAtPath<Texture2D>(ThirdPartyTextureImport.Root + c.id + "/" + c.id + "_Color.jpg") != null)
                { tile = c.tile; normal = c.normal; return true; }
            tile = normal = 0f;
            return false;
        }

        static Dictionary<string, CityTextureFactory.TexPair> LoadOrBuildTextures(bool regenerate)
        {
            var recipes = new (string name, System.Func<CityTextureFactory.TexPair> make)[]
            {
                ("Plaster", CityTextureFactory.Plaster), ("Stone", CityTextureFactory.Stone),
                ("Concrete", CityTextureFactory.Concrete), ("Louver", CityTextureFactory.Louver),
                ("Roller", CityTextureFactory.Roller), ("Railing", CityTextureFactory.Railing),
                ("Asphalt", CityTextureFactory.Asphalt), ("Sidewalk", CityTextureFactory.Sidewalk),
                ("Cobble", CityTextureFactory.Cobble), ("Roof", CityTextureFactory.Roof),
                ("Grass", CityTextureFactory.Grass), ("Foliage", CityTextureFactory.Foliage),
                ("Bark", CityTextureFactory.Bark), ("Granite", CityTextureFactory.Granite),
                ("Fabric", CityTextureFactory.Fabric), ("AwningStripes", CityTextureFactory.Stripes),
                ("Planks", CityTextureFactory.Planks), ("Solar", CityTextureFactory.Solar),
                ("Paint", CityTextureFactory.Paint), ("Water", CityTextureFactory.Ripples),
                ("PalmFrond", CityTextureFactory.PalmLeaf), ("ClockDial", CityTextureFactory.Dial),
                ("FlagTunisia", CityTextureFactory.Flag),
                ("SignGreen", () => CityTextureFactory.SignBoard("SignGreen", new Color(0.1f, 0.45f, 0.22f), new Color(0.98f, 0.97f, 0.92f), 1)),
                ("SignRed", () => CityTextureFactory.SignBoard("SignRed", new Color(0.66f, 0.1f, 0.12f), new Color(1f, 0.92f, 0.6f), 2)),
                ("SignBlue", () => CityTextureFactory.SignBoard("SignBlue", new Color(0.1f, 0.27f, 0.52f), new Color(0.98f, 0.98f, 0.98f), 3)),
                ("SignYellow", () => CityTextureFactory.SignBoard("SignYellow", new Color(0.9f, 0.7f, 0.1f), new Color(0.12f, 0.12f, 0.14f), 4)),
                ("SignWhite", () => CityTextureFactory.SignBoard("SignWhite", new Color(0.94f, 0.93f, 0.9f), new Color(0.75f, 0.08f, 0.1f), 5)),
            };
            var dict = new Dictionary<string, CityTextureFactory.TexPair>();
            for (int i = 0; i < recipes.Length; i++)
            {
                var (name, make) = recipes[i];
                if (TryCc0(name, out var cc0)) { dict[name] = cc0; continue; }
                string a = $"{CityTextureFactory.Folder}/{name}_Albedo.png";
                string n = $"{CityTextureFactory.Folder}/{name}_Normal.png";
                var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(a);
                if (!regenerate && existing != null)
                {
                    dict[name] = new CityTextureFactory.TexPair { Albedo = existing, Normal = AssetDatabase.LoadAssetAtPath<Texture2D>(n) };
                    continue;
                }
                EditorUtility.DisplayProgressBar("Tunis city textures", name, i / (float)recipes.Length);
                dict[name] = make();
            }
            EditorUtility.ClearProgressBar();
            return dict;
        }
    }
}
