using System.IO;
using UnityEngine;
using UnityEditor;

public static class TunisPBRTextureGenerator
{
    public const string TexDir = "Assets/Generated/Textures/";

    public static void GenerateAllTextures()
    {
        if (!Directory.Exists(TexDir)) Directory.CreateDirectory(TexDir);

        GeneratePaverTextures();
        GenerateTravertineTextures();
        GenerateTunisianFlagTexture();
        GenerateFoliageTexture();
        GenerateAsphaltTexture();
        GenerateDedicationPlaqueTexture();

        AssetDatabase.Refresh();
        Debug.Log("<color=green>[TunisPBRTextureGenerator] All procedural PBR textures generated successfully!</color>");
    }

    private static void GeneratePaverTextures()
    {
        int size = 512;
        var albedo = new Texture2D(size, size, TextureFormat.RGB24, true);
        var normal = new Texture2D(size, size, TextureFormat.RGBA32, true);

        Color baseStone = new Color(0.86f, 0.84f, 0.81f);
        Color mortar = new Color(0.72f, 0.70f, 0.66f); // Soft natural mortar joint

        int tilesX = 4;
        int tilesY = 8;
        int tileW = size / tilesX;
        int tileH = size / tilesY;
        int mortarWidth = 2;

        float[,] heightMap = new float[size, size];

        for (int y = 0; y < size; y++)
        {
            int ty = y / tileH;
            int localY = y % tileH;
            bool isJointY = localY < mortarWidth || localY > (tileH - mortarWidth);

            // Stagger horizontal tiles
            int offsetX = (ty % 2 == 1) ? (tileW / 2) : 0;

            for (int x = 0; x < size; x++)
            {
                int shiftedX = (x + offsetX) % size;
                int tx = shiftedX / tileW;
                int localX = shiftedX % tileW;
                bool isJointX = localX < mortarWidth || localX > (tileW - mortarWidth);

                // Per-tile subtle color tint variation
                float tileRand = Mathf.Sin(tx * 12.9898f + ty * 78.233f) * 43758.5453f;
                tileRand = tileRand - Mathf.Floor(tileRand);
                float tileBrightness = 0.94f + tileRand * 0.12f;

                // Micro stone grain noise
                float noise = Mathf.PerlinNoise(x * 0.08f, y * 0.08f) * 0.10f;
                float fineNoise = Mathf.PerlinNoise(x * 0.25f, y * 0.25f) * 0.05f;

                if (isJointX || isJointY)
                {
                    albedo.SetPixel(x, y, mortar * (0.9f + noise));
                    heightMap[x, y] = 0.2f;
                }
                else
                {
                    Color c = baseStone * tileBrightness + new Color(noise, noise, noise) - new Color(fineNoise, fineNoise, fineNoise);
                    albedo.SetPixel(x, y, c);
                    heightMap[x, y] = 0.8f + noise * 0.5f;
                }
            }
        }
        albedo.Apply();
        SaveTexture(albedo, TexDir + "Bourguiba_Paving_Albedo.png");

        // Generate normal map from heightmap
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int xL = (x - 1 + size) % size;
                int xR = (x + 1) % size;
                int yD = (y - 1 + size) % size;
                int yU = (y + 1) % size;

                float dX = (heightMap[xR, y] - heightMap[xL, y]) * 2.5f;
                float dY = (heightMap[x, yU] - heightMap[x, yD]) * 2.5f;

                Vector3 n = new Vector3(-dX, -dY, 1.0f).normalized;
                normal.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1.0f));
            }
        }
        normal.Apply();
        SaveTexture(normal, TexDir + "Bourguiba_Paving_Normal.png");
    }

    private static void GenerateTravertineTextures()
    {
        int size = 512;
        var albedo = new Texture2D(size, size, TextureFormat.RGB24, true);
        var normal = new Texture2D(size, size, TextureFormat.RGBA32, true);

        Color travertineBase = new Color(0.92f, 0.89f, 0.83f);
        Color travertineVein = new Color(0.82f, 0.78f, 0.70f);

        float[,] heightMap = new float[size, size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Horizontal sediment strata waves
                float strata = Mathf.Sin(y * 0.06f + Mathf.PerlinNoise(x * 0.02f, y * 0.01f) * 4.0f);
                float strataNoise = Mathf.PerlinNoise(x * 0.04f, y * 0.15f);

                // Horizontal block seam groove every 128 pixels
                bool isBlockSeam = (y % 128 < 3) || (y % 128 > 125);

                float t = Mathf.Clamp01(strataNoise * 0.7f + (strata > 0.5f ? 0.3f : 0f));
                Color c = Color.Lerp(travertineBase, travertineVein, t);

                if (isBlockSeam)
                {
                    c *= 0.75f;
                    heightMap[x, y] = 0.3f;
                }
                else
                {
                    heightMap[x, y] = 0.8f + strataNoise * 0.2f;
                }

                albedo.SetPixel(x, y, c);
            }
        }
        albedo.Apply();
        SaveTexture(albedo, TexDir + "Travertine_Marble_Albedo.png");

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int xL = (x - 1 + size) % size;
                int xR = (x + 1) % size;
                int yD = (y - 1 + size) % size;
                int yU = (y + 1) % size;

                float dX = (heightMap[xR, y] - heightMap[xL, y]) * 2.0f;
                float dY = (heightMap[x, yU] - heightMap[x, yD]) * 2.0f;

                Vector3 n = new Vector3(-dX, -dY, 1.0f).normalized;
                normal.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1.0f));
            }
        }
        normal.Apply();
        SaveTexture(normal, TexDir + "Travertine_Marble_Normal.png");
    }

    private static void GenerateTunisianFlagTexture()
    {
        int w = 512;
        int h = 768; // 2:3 ratio vertical hanging banner
        var tex = new Texture2D(w, h, TextureFormat.RGB24, true);

        Color red = new Color(0.88f, 0.04f, 0.08f);
        Color white = new Color(0.98f, 0.98f, 0.98f);

        Vector2 center = new Vector2(w * 0.5f, h * 0.55f);
        float circleR = w * 0.26f;
        float crescentOuterR = circleR * 0.72f;
        float crescentInnerR = circleR * 0.56f;
        Vector2 innerCenter = center + new Vector2(circleR * 0.16f, 0f);
        Vector2 starCenter = center + new Vector2(circleR * 0.20f, 0f);
        float starR = circleR * 0.24f;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x, y);
                float distCenter = Vector2.Distance(p, center);

                // Subtle cloth fabric weave shading
                float weave = (Mathf.Sin(x * 4.0f) * Mathf.Cos(y * 4.0f)) * 0.03f;
                // Vertical cloth fold shading
                float fold = Mathf.Sin(x * 0.04f) * 0.06f;

                Color col = red;

                if (distCenter <= circleR)
                {
                    col = white;

                    // Red crescent
                    float dOuter = Vector2.Distance(p, center);
                    float dInner = Vector2.Distance(p, innerCenter);
                    bool inCrescent = (dOuter <= crescentOuterR) && (dInner >= crescentInnerR);

                    // 5-pointed star
                    bool inStar = IsInside5PointStar(p, starCenter, starR);

                    if (inCrescent || inStar)
                    {
                        col = red;
                    }
                }

                col += new Color(weave + fold, weave + fold, weave + fold);
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        SaveTexture(tex, TexDir + "Tunisian_National_Flag.png");
    }

    private static bool IsInside5PointStar(Vector2 p, Vector2 center, float r)
    {
        Vector2 d = p - center;
        float dist = d.magnitude;
        if (dist > r) return false;
        if (dist < r * 0.38f) return true;

        float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        if (angle < 0) angle += 360f;

        // 5 symmetric points
        float seg = (angle + 90f) % 72f;
        float tipDist = Mathf.Abs(seg - 36f) / 36f;
        float maxR = Mathf.Lerp(r * 0.40f, r, 1f - tipDist);
        return dist <= maxR;
    }

    private static void GenerateFoliageTexture()
    {
        int size = 256;
        var tex = new Texture2D(size, size, TextureFormat.RGB24, true);

        Color deepGreen = new Color(0.12f, 0.28f, 0.10f);
        Color brightGreen = new Color(0.24f, 0.52f, 0.18f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float n1 = Mathf.PerlinNoise(x * 0.12f, y * 0.12f);
                float n2 = Mathf.PerlinNoise(x * 0.35f, y * 0.35f);
                float val = Mathf.Clamp01(n1 * 0.65f + n2 * 0.35f);

                Color c = Color.Lerp(deepGreen, brightGreen, val);
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        SaveTexture(tex, TexDir + "Ficus_Foliage_Albedo.png");
    }

    private static void GenerateAsphaltTexture()
    {
        int size = 512;
        var tex = new Texture2D(size, size, TextureFormat.RGB24, true);
        Color darkAsphalt = new Color(0.16f, 0.16f, 0.17f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.20f, y * 0.20f) * 0.08f;
                float speckle = Mathf.Sin(x * 89.23f + y * 45.67f) * 0.04f;
                Color c = darkAsphalt + new Color(n + speckle, n + speckle, n + speckle);
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        SaveTexture(tex, TexDir + "Tunis_Asphalt_Albedo.png");
    }

    private static void GenerateDedicationPlaqueTexture()
    {
        int w = 512;
        int h = 256;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, true);

        Color bronzeDark = new Color(0.18f, 0.15f, 0.10f);
        Color bronzeGold = new Color(0.68f, 0.54f, 0.28f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool isBorder = (x < 14 || x > w - 14 || y < 14 || y > h - 14);
                bool isInnerBorder = (x >= 20 && x <= 24) || (x >= w - 24 && x <= w - 20) ||
                                     (y >= 20 && y <= 24) || (y >= h - 24 && y <= h - 20);

                // Engraved horizontal text bar representations
                bool isTextLine = (y >= 60 && y <= 66 && x >= 40 && x <= w - 40) ||
                                  (y >= 90 && y <= 96 && x >= 50 && x <= w - 50) ||
                                  (y >= 120 && y <= 126 && x >= 60 && x <= w - 60) ||
                                  (y >= 150 && y <= 158 && x >= 35 && x <= w - 35) || // Main title "HABIB BOURGUIBA"
                                  (y >= 185 && y <= 191 && x >= 80 && x <= w - 80);

                float patina = Mathf.PerlinNoise(x * 0.05f, y * 0.05f) * 0.08f;

                Color c = bronzeDark + new Color(patina, patina * 0.8f, patina * 0.4f);
                if (isBorder || isInnerBorder || isTextLine)
                {
                    c = bronzeGold * (0.9f + patina);
                }

                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        SaveTexture(tex, TexDir + "Dedication_Plaque.png");
    }

    private static void SaveTexture(Texture2D tex, string path)
    {
        byte[] bytes = tex.EncodeToPNG();
        File.WriteAllBytes(path, bytes);
        Object.DestroyImmediate(tex);
    }
}
