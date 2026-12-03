using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Tunisia.EditorTools.City
{
    /// Procedural, tileable PBR textures for the city (albedo + tangent-space normal maps).
    /// Everything is generated offline and saved as PNG so the project needs no external assets.
    public static class CityTextureFactory
    {
        public const string Folder = "Assets/Generated/City/Textures";

        // ------------------------------------------------------------ noise

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return h / 4294967295f;
            }
        }

        static int Wrap(int a, int p) { int r = a % p; return r < 0 ? r + p : r; }

        /// Periodic value noise: u, v in [0,1), period cells across the texture.
        public static float Noise(float u, float v, int period, int seed)
        {
            float x = u * period, y = v * period;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            float a = Hash(Wrap(x0, period), Wrap(y0, period), seed);
            float b = Hash(Wrap(x0 + 1, period), Wrap(y0, period), seed);
            float c = Hash(Wrap(x0, period), Wrap(y0 + 1, period), seed);
            float d = Hash(Wrap(x0 + 1, period), Wrap(y0 + 1, period), seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        public static float Fbm(float u, float v, int basePeriod, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f; int p = basePeriod;
            for (int o = 0; o < octaves; o++)
            {
                sum += Noise(u, v, p, seed + o * 17) * amp;
                norm += amp; amp *= 0.5f; p *= 2;
            }
            return sum / norm;
        }

        /// Periodic Voronoi: returns (distance to nearest, distance to second nearest, cell id hash).
        public static Vector3 Voronoi(float u, float v, int period, int seed)
        {
            float x = u * period, y = v * period;
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float d1 = 9f, d2 = 9f, id = 0f;
            for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    int cx = xi + i, cy = yi + j;
                    int wx = Wrap(cx, period), wy = Wrap(cy, period);
                    float px = cx + 0.15f + 0.7f * Hash(wx, wy, seed), py = cy + 0.15f + 0.7f * Hash(wx, wy, seed + 9);
                    float d = Mathf.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                    if (d < d1) { d2 = d1; d1 = d; id = Hash(wx, wy, seed + 3); }
                    else if (d < d2) d2 = d;
                }
            return new Vector3(d1, d2, id);
        }

        // ------------------------------------------------------------ output

        public sealed class TexPair
        {
            public Texture2D Albedo, Normal;
        }

        public delegate void Pixel(float u, float v, out Color albedo, out float height);

        public static TexPair Make(string name, int size, Pixel fn, float normalStrength, bool alpha = false, int height = 0, string folder = null)
        {
            string dir = folder ?? Folder;
            Directory.CreateDirectory(dir);
            int W = size, H = height > 0 ? height : size;
            var col = new Color[W * H];
            var hgt = new float[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    fn((x + 0.5f) / W, (y + 0.5f) / H, out var c, out float h);
                    col[y * W + x] = c; hgt[y * W + x] = h;
                }
            string aPath = $"{dir}/{name}_Albedo.png";
            Save(aPath, W, H, col, alpha);
            Texture2D normal = null;
            if (normalStrength > 0f)
            {
                var nrm = new Color[W * H];
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float l = hgt[y * W + Wrap(x - 1, W)], r = hgt[y * W + Wrap(x + 1, W)];
                        float d = hgt[Wrap(y - 1, H) * W + x], u = hgt[Wrap(y + 1, H) * W + x];
                        var n = new Vector3((l - r) * normalStrength, (d - u) * normalStrength, 1f).normalized;
                        nrm[y * W + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                    }
                string nPath = $"{dir}/{name}_Normal.png";
                Save(nPath, W, H, nrm, false);
                AssetDatabase.ImportAsset(nPath, ImportAssetOptions.ForceSynchronousImport);
                var ni = (TextureImporter)AssetImporter.GetAtPath(nPath);
                ni.textureType = TextureImporterType.NormalMap;
                ni.wrapMode = TextureWrapMode.Repeat;
                ni.anisoLevel = 4;
                ni.npotScale = TextureImporterNPOTScale.None;
                ni.SaveAndReimport();
                normal = AssetDatabase.LoadAssetAtPath<Texture2D>(nPath);
            }
            AssetDatabase.ImportAsset(aPath, ImportAssetOptions.ForceSynchronousImport);
            var ai = (TextureImporter)AssetImporter.GetAtPath(aPath);
            ai.textureType = TextureImporterType.Default;
            ai.sRGBTexture = true;
            ai.alphaIsTransparency = alpha;
            ai.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            ai.wrapMode = TextureWrapMode.Repeat;
            ai.anisoLevel = 8;
            ai.mipmapEnabled = true;
            ai.npotScale = TextureImporterNPOTScale.None;
            ai.SaveAndReimport();
            return new TexPair { Albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(aPath), Normal = normal };
        }

        static void Save(string path, int w, int h, Color[] px, bool alpha)
        {
            var t = new Texture2D(w, h, alpha ? TextureFormat.RGBA32 : TextureFormat.RGB24, false, false);
            t.SetPixels(px);
            t.Apply();
            File.WriteAllBytes(path, t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
        }

        static Color Grey(float g) => new Color(g, g, g, 1f);
        static float Sat(float x) => Mathf.Clamp01(x);

        // ------------------------------------------------------------ recipes

        /// Lime plaster with mottling, fine grain and faint rain streaks.
        public static TexPair Plaster() => Make("Plaster", 512, (float u, float v, out Color c, out float h) =>
        {
            float blotch = Fbm(u, v, 4, 4, 11);
            float grain = Noise(u, v, 256, 12);
            float streakCol = Noise(u, 0f, 64, 13);
            float streak = streakCol > 0.78f ? (streakCol - 0.78f) * 3.5f * Fbm(u * 0.5f, v, 8, 3, 14) : 0f;
            float g = 0.9f + (blotch - 0.5f) * 0.14f + (grain - 0.5f) * 0.05f - streak * 0.18f;
            c = Grey(Sat(g));
            h = blotch * 0.3f + grain * 0.6f;
        }, 2.2f);

        /// Ashlar limestone: 0.6 m courses, staggered joints.
        public static TexPair Stone() => Make("Stone", 512, (float u, float v, out Color c, out float h) =>
        {
            float rows = 4f;
            float ry = v * rows; int row = Mathf.FloorToInt(ry); float fy = ry - row;
            float cols = 2f;
            float rx = u * cols + (row % 2) * 0.5f; int colI = Mathf.FloorToInt(rx); float fx = rx - colI;
            float joint = Mathf.Min(Mathf.Min(fx, 1f - fx) * 2.2f, Mathf.Min(fy, 1f - fy) * 1.1f);
            float j = Sat(joint * 18f);
            float tint = Hash(Wrap(colI, 2), Wrap(row, 4), 21);
            float n = Fbm(u, v, 8, 4, 22);
            float g = Mathf.Lerp(0.55f, 0.92f + (tint - 0.5f) * 0.08f + (n - 0.5f) * 0.1f, j);
            c = new Color(g, g * 0.985f, g * 0.95f);
            h = j * 0.8f + n * 0.2f;
        }, 4f);

        public static TexPair Concrete() => Make("Concrete", 512, (float u, float v, out Color c, out float h) =>
        {
            float n = Fbm(u, v, 4, 5, 31);
            float pores = Noise(u, v, 200, 32) > 0.92f ? 0.85f : 1f;
            float form = Mathf.Abs(Mathf.Sin(v * Mathf.PI * 5f)) < 0.02f ? 0.9f : 1f;
            float g = (0.82f + (n - 0.5f) * 0.18f) * pores * form;
            c = Grey(g);
            h = n * 0.4f + (1f - pores) * 0.6f + (1f - form);
        }, 2.5f);

        /// Persiennes: horizontal louvres every 6 cm (texture spans 1 m).
        public static TexPair Louver() => Make("Louver", 256, (float u, float v, out Color c, out float h) =>
        {
            float slats = 16f;
            float s = v * slats - Mathf.Floor(v * slats);
            float shade = Mathf.Lerp(0.62f, 1f, Mathf.SmoothStep(0f, 1f, s));
            float frame = (u < 0.04f || u > 0.96f) ? 0.85f : 1f;
            float wear = 0.95f + Noise(u, v, 32, 41) * 0.05f;
            c = Grey(shade * frame * wear);
            h = s;
        }, 3f);

        public static TexPair Roller() => Make("Roller", 256, (float u, float v, out Color c, out float h) =>
        {
            float s = v * 10f - Mathf.Floor(v * 10f);
            float prof = Mathf.Sin(s * Mathf.PI);
            float dirt = Fbm(u, v, 4, 3, 51);
            c = Grey(Sat(0.7f + prof * 0.25f - (1f - v) * 0.1f * dirt));
            h = prof;
        }, 3f);

        /// Wrought-iron balustrade (alpha cut-out): rails, bars and a band of scrolls.
        public static TexPair Railing() => Make("Railing", 512, (float u, float v, out Color c, out float h) =>
        {
            bool solid = v > 0.93f || v < 0.06f || (v > 0.6f && v < 0.63f) || (v > 0.27f && v < 0.3f);
            float bx = u * 8f - Mathf.Floor(u * 8f);
            if (Mathf.Abs(bx - 0.5f) < 0.035f) solid = true;
            if (v > 0.3f && v < 0.6f)
            {
                float cx = (Mathf.Floor(u * 4f) + 0.5f) / 4f;
                float dx = (u - cx) * 4f, dy = (v - 0.45f) / 0.15f * 0.55f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (Mathf.Abs(r - 0.32f) < 0.045f) solid = true;
            }
            c = new Color(0.12f, 0.12f, 0.12f, solid ? 1f : 0f);
            h = solid ? 1f : 0f;
        }, 2f, true);

        public static TexPair Asphalt() => Make("Asphalt", 1024, (float u, float v, out Color c, out float h) =>
        {
            float patch = Fbm(u, v, 3, 4, 61);
            float fine = Noise(u, v, 512, 62);
            float aggr = Noise(u, v, 300, 63);
            float speck = aggr > 0.86f ? 0.12f : aggr < 0.1f ? -0.06f : 0f;
            float crackN = Fbm(u, v, 12, 3, 64);
            float crack = Mathf.Abs(crackN - 0.5f) < 0.006f ? -0.12f : 0f;
            float stain = Fbm(u, v, 6, 3, 65) > 0.68f ? -0.05f : 0f;
            float g = 0.3f + (patch - 0.5f) * 0.09f + (fine - 0.5f) * 0.05f + speck + crack + stain;
            c = new Color(g, g, g * 1.02f);
            h = aggr * 0.5f + fine * 0.3f + (crack < 0f ? 0f : 0.2f);
        }, 2.5f);

        /// Sidewalk: 40 cm square terrazzo/concrete tiles.
        public static TexPair Sidewalk() => Make("Sidewalk", 512, (float u, float v, out Color c, out float h) =>
        {
            float n = 5f;
            float tx = u * n, ty = v * n;
            int ix = Mathf.FloorToInt(tx), iy = Mathf.FloorToInt(ty);
            float fx = tx - ix, fy = ty - iy;
            float joint = Sat(Mathf.Min(Mathf.Min(fx, 1f - fx), Mathf.Min(fy, 1f - fy)) * 60f);
            float tint = Hash(Wrap(ix, 5), Wrap(iy, 5), 71);
            float grain = Noise(u, v, 256, 72);
            float wear = Fbm(u, v, 4, 3, 73);
            float g = Mathf.Lerp(0.42f, 0.74f + (tint - 0.5f) * 0.08f + (grain - 0.5f) * 0.06f - wear * 0.06f, joint);
            c = new Color(g, g * 0.97f, g * 0.91f);
            h = joint * 0.7f + grain * 0.3f;
        }, 3f);

        public static TexPair Cobble() => Make("Cobble", 512, (float u, float v, out Color c, out float h) =>
        {
            var vr = Voronoi(u, v, 11, 81);
            float edge = Sat((vr.y - vr.x) * 4f);
            float dome = Sat(1f - vr.x * 1.2f);
            float g = Mathf.Lerp(0.3f, 0.62f + (vr.z - 0.5f) * 0.18f, edge) + (Noise(u, v, 128, 82) - 0.5f) * 0.05f;
            c = new Color(g, g * 0.95f, g * 0.86f);
            h = edge * 0.6f + dome * 0.4f;
        }, 4f);

        public static TexPair Roof() => Make("Roof", 512, (float u, float v, out Color c, out float h) =>
        {
            float seam = Mathf.Abs(u * 6f - Mathf.Round(u * 6f)) < 0.02f ? 0.82f : 1f;
            float n = Fbm(u, v, 4, 5, 91);
            float stain = Fbm(u, v, 8, 3, 92) > 0.64f ? 0.86f : 1f;
            float g = (0.74f + (n - 0.5f) * 0.16f) * seam * stain;
            c = new Color(g, g * 0.98f, g * 0.94f);
            h = n + (1f - seam);
        }, 2f);

        public static TexPair Grass() => Make("Grass", 512, (float u, float v, out Color c, out float h) =>
        {
            float n = Fbm(u, v, 8, 5, 101);
            float blade = Noise(u, v, 256, 102);
            c = new Color(0.22f + n * 0.12f, 0.36f + n * 0.16f + blade * 0.06f, 0.14f + n * 0.05f);
            h = blade;
        }, 2f);

        public static TexPair Foliage() => Make("Foliage", 512, (float u, float v, out Color c, out float h) =>
        {
            var vr = Voronoi(u, v, 14, 111);
            float leaf = Sat(1f - vr.x * 1.4f);
            float n = Fbm(u, v, 6, 3, 112);
            float g = 0.55f + leaf * 0.45f;
            c = new Color(0.16f * g + n * 0.04f, 0.33f * g + n * 0.06f, 0.12f * g, 1f);
            h = leaf;
        }, 3f);

        public static TexPair Bark() => Make("Bark", 256, (float u, float v, out Color c, out float h) =>
        {
            float n = Fbm(u * 1f, v * 0.25f, 16, 4, 121);
            float g = 0.32f + n * 0.25f;
            c = new Color(g, g * 0.92f, g * 0.84f);
            h = n;
        }, 4f);

        public static TexPair Granite() => Make("Granite", 512, (float u, float v, out Color c, out float h) =>
        {
            float speck = Noise(u, v, 220, 131);
            float n = Fbm(u, v, 6, 4, 132);
            float s = speck > 0.8f ? 0.55f : speck < 0.12f ? 1.35f : 1f;
            c = new Color(0.36f * s + n * 0.05f, 0.2f * s + n * 0.03f, 0.17f * s + n * 0.03f);
            h = speck * 0.3f + n * 0.2f;
        }, 1.2f);

        public static TexPair Fabric() => Make("Fabric", 256, (float u, float v, out Color c, out float h) =>
        {
            float w = (Mathf.Sin(u * 256f * Mathf.PI) * Mathf.Sin(v * 256f * Mathf.PI)) * 0.5f + 0.5f;
            float n = Fbm(u, v, 4, 3, 141);
            c = Grey(0.88f + w * 0.08f - n * 0.08f);
            h = w;
        }, 1.5f);

        public static TexPair Stripes() => Make("AwningStripes", 256, (float u, float v, out Color c, out float h) =>
        {
            bool red = (Mathf.FloorToInt(u * 5f) % 2) == 0;
            float w = (Mathf.Sin(u * 256f * Mathf.PI) * Mathf.Sin(v * 256f * Mathf.PI)) * 0.04f;
            c = red ? new Color(0.72f + w, 0.08f, 0.09f) : new Color(0.95f + w, 0.94f, 0.9f);
            h = w;
        }, 1f);

        public static TexPair Planks() => Make("Planks", 256, (float u, float v, out Color c, out float h) =>
        {
            float p = u * 6f - Mathf.Floor(u * 6f);
            float gap = p < 0.04f ? 0.6f : 1f;
            float grain = Fbm(u * 6f - Mathf.Floor(u * 6f), v, 2, 4, 151 + Mathf.FloorToInt(u * 6f));
            float panel = (Mathf.Abs(v - 0.33f) < 0.01f || Mathf.Abs(v - 0.7f) < 0.01f) ? 0.7f : 1f;
            c = Grey((0.75f + grain * 0.25f) * gap * panel);
            h = gap * panel;
        }, 3f);

        public static TexPair Solar() => Make("Solar", 256, (float u, float v, out Color c, out float h) =>
        {
            float gx = u * 6f - Mathf.Floor(u * 6f), gy = v * 10f - Mathf.Floor(v * 10f);
            bool line = gx < 0.04f || gy < 0.06f;
            c = line ? new Color(0.75f, 0.77f, 0.8f) : new Color(0.08f, 0.12f, 0.24f);
            h = line ? 1f : 0f;
        }, 1f);

        public static TexPair Paint() => Make("Paint", 256, (float u, float v, out Color c, out float h) =>
        {
            float wear = Fbm(u, v, 8, 4, 161);
            float g = wear > 0.74f ? 0.78f : 0.93f;
            c = Grey(g - Noise(u, v, 128, 162) * 0.05f);
            h = wear;
        }, 1f);

        public static TexPair Ripples() => Make("Water", 512, (float u, float v, out Color c, out float h) =>
        {
            float n = Fbm(u, v, 8, 4, 171);
            c = new Color(0.1f + n * 0.05f, 0.42f + n * 0.08f, 0.5f + n * 0.06f);
            h = n;
        }, 6f);

        public static TexPair PalmLeaf() => Make("PalmFrond", 256, (float u, float v, out Color c, out float h) =>
        {
            float x = Mathf.Abs(u - 0.5f) * 2f;
            float along = v;
            float width = Mathf.Sin(Mathf.Clamp01(along) * Mathf.PI) * 0.95f + 0.05f;
            float leaflet = Mathf.Sin((along * 26f + x * 5f) * Mathf.PI);
            bool solid = x < 0.06f || (x < width && leaflet > -0.25f);
            float g = 0.75f + Noise(u, v, 64, 181) * 0.25f;
            c = new Color(0.3f * g, 0.42f * g, 0.16f * g, solid ? 1f : 0f);
            h = solid ? leaflet * 0.5f + 0.5f : 0f;
        }, 1.5f, true);

        /// Clock dial: white face, dark chapter ring with Roman-style hour blocks.
        public static TexPair Dial() => Make("ClockDial", 512, (float u, float v, out Color c, out float h) =>
        {
            float dx = u - 0.5f, dy = v - 0.5f;
            float r = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
            float ang = Mathf.Atan2(dy, dx);
            Color face = new Color(0.94f, 0.94f, 0.92f);
            Color ink = new Color(0.08f, 0.08f, 0.09f);
            c = face;
            if (r > 0.94f) c = ink;
            else if (r > 0.9f) c = face;
            else if (r > 0.62f && r < 0.86f)
            {
                float hour = ang / (Mathf.PI * 2f) * 12f;
                float fh = Mathf.Abs(hour - Mathf.Round(hour));
                // numerals as stacks of 1-3 bars
                if (fh < 0.085f && r > 0.66f && r < 0.84f)
                {
                    float bars = (Mathf.Abs(Mathf.Round(hour)) % 3) + 1;
                    float inside = fh / 0.085f * bars;
                    if (inside - Mathf.Floor(inside) < 0.62f) c = ink;
                }
            }
            if (r > 0.86f && r < 0.9f)
            {
                float m = ang / (Mathf.PI * 2f) * 60f;
                if (Mathf.Abs(m - Mathf.Round(m)) < 0.12f) c = ink;
            }
            if (r < 0.06f) c = ink;
            h = 0f;
        }, 0f);

        /// Shop fascia: coloured board with pseudo-Arabic script on the left half and
        /// block Latin lettering on the right half (generic, no real brands). Spans 4 m x 0.64 m.
        public static TexPair SignBoard(string name, Color board, Color ink, int seed)
        {
            const int W = 1024, H = 160;
            var px = new Color[W * H];
            for (int i = 0; i < px.Length; i++) px[i] = board;
            var rng = new System.Random(seed);
            void Dot(int cx, int cy, int r)
            {
                for (int y = -r; y <= r; y++)
                    for (int x = -r; x <= r; x++)
                        if (x * x + y * y <= r * r)
                        {
                            int xx = Wrap(cx + x, W), yy = cy + y;
                            if (yy >= 0 && yy < H) px[yy * W + xx] = ink;
                        }
            }
            void Line(float x0, float y0, float x1, float y1, int r)
            {
                int n = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)));
                for (int i = 0; i <= n; i++) { float t = n == 0 ? 0 : i / (float)n; Dot(Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, t)), r); }
            }
            // Each 512 px (2 m) half holds one "shop name": Arabic-like then Latin-like.
            for (int half = 0; half < 2; half++)
            {
                int x0 = half * 512;
                // pseudo-Arabic: continuous baseline with risers, loops and dots, written right to left
                int baseY = 62;
                int ax = x0 + 470;
                int words = rng.Next(2, 4);
                for (int w = 0; w < words && ax > x0 + 40; w++)
                {
                    int len = rng.Next(60, 120);
                    Line(ax, baseY, ax - len, baseY, 4);
                    for (int k = 0; k < len; k += rng.Next(14, 26))
                    {
                        int px0 = ax - k;
                        int g = rng.Next(5);
                        if (g == 0) Line(px0, baseY, px0, baseY + rng.Next(40, 70), 4);                       // alif / lam
                        else if (g == 1) { for (int a = 0; a < 16; a++) { float ang = a / 16f * Mathf.PI * 2f; Dot(px0 + (int)(Mathf.Cos(ang) * 9), baseY + 12 + (int)(Mathf.Sin(ang) * 9), 3); } }
                        else if (g == 2) { Dot(px0, baseY - 16, 5); if (rng.Next(2) == 0) Dot(px0 + 12, baseY - 16, 5); }
                        else if (g == 3) Line(px0, baseY, px0 - 10, baseY - 26, 4);
                        else Dot(px0, baseY + 26, 5);
                    }
                    ax -= len + rng.Next(24, 40);
                }
                // pseudo-Latin block capitals on the upper line
                int lx = x0 + 40, top = 140, bot = 96;
                int letters = rng.Next(5, 9);
                for (int l = 0; l < letters; l++)
                {
                    int lw = 30;
                    int shape = rng.Next(6);
                    Line(lx, bot, lx, top, 4);
                    if (shape == 0) { Line(lx, top, lx + lw, top, 4); Line(lx, (top + bot) / 2, lx + lw - 8, (top + bot) / 2, 4); Line(lx, bot, lx + lw, bot, 4); }
                    else if (shape == 1) { Line(lx + lw, bot, lx + lw, top, 4); Line(lx, (top + bot) / 2, lx + lw, (top + bot) / 2, 4); }
                    else if (shape == 2) { Line(lx, top, lx + lw, top, 4); Line(lx + lw, top, lx + lw, bot, 4); Line(lx, bot, lx + lw, bot, 4); }
                    else if (shape == 3) { Line(lx, top, lx + lw, bot, 4); Line(lx + lw, bot, lx + lw, top, 4); }
                    else if (shape == 4) { Line(lx, bot, lx + lw, bot, 4); }
                    else { Line(lx, top, lx + lw, top, 4); Line(lx, (top + bot) / 2, lx + lw, (top + bot) / 2, 4); }
                    lx += lw + 16;
                    if (lx > x0 + 480) break;
                }
            }
            return Make(name, W, (float u, float v, out Color c, out float h) =>
            {
                int x = Mathf.Clamp((int)(u * W), 0, W - 1), y = Mathf.Clamp((int)(v * H), 0, H - 1);
                c = px[y * W + x];
                // thin metal frame top and bottom
                if (v < 0.04f || v > 0.96f) c = new Color(0.75f, 0.76f, 0.78f);
                h = c == ink ? 1f : 0f;
            }, 1.5f, false, H);
        }

        /// Flag of Tunisia: red field, white disc, red crescent and star.
        public static TexPair Flag() => Make("FlagTunisia", 256, (float u, float v, out Color c, out float h) =>
        {
            Color red = new Color(0.86f, 0.02f, 0.06f), white = Color.white;
            float x = (u - 0.5f) * 1.5f, y = v - 0.5f;
            float r = Mathf.Sqrt(x * x + y * y);
            c = red;
            if (r < 0.25f)
            {
                c = white;
                float r1 = Mathf.Sqrt((x + 0.02f) * (x + 0.02f) + y * y);
                float r2 = Mathf.Sqrt((x - 0.035f) * (x - 0.035f) + y * y);
                if (r1 < 0.19f && r2 > 0.155f) c = red;
                float sx = x - 0.06f, sy = y;
                float sa = Mathf.Atan2(sy, sx), sr = Mathf.Sqrt(sx * sx + sy * sy);
                float star = 0.075f * (0.55f + 0.45f * Mathf.Cos(5f * sa));
                if (sr < star) c = red;
            }
            h = 0f;
        }, 0f);
    }
}
