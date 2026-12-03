using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

/// <summary>
/// Mathematically-driven procedural facade + surface texture engine for downtown Tunis.
/// Each texture is 1024x1024 with:
///  - Voronoi/cellular noise for stone block outlines
///  - Perlin-FBM noise for surface aging and color variation
///  - SDF (Signed Distance Field) window openings with chamfered stone reveals
///  - Sobel-filter normal map generation for real 3-D depth from every surface detail
///  - Per-style: cornice bands, shutter fins, balcony rail patterns, awning stripes
///  - Metallic/specular masks written as separate smoothness maps
///  - Pavement, road, and ground textures for the city floor
/// </summary>
public static class FacadeGenerator
{
    private const string OutputFolder = "Assets/Generated/Facades";
    private const int W = 1024;
    private const int H = 1024;

    // One module represents one floor. MedinaBuilder repeats it using the configured floor height.
    private const float NormalStrength = 6.0f;

    [MenuItem("Tunisia/Generate Facade Materials")]
    public static void GenerateAllFacades()
    {
        GenerateAllFacadesWithSeed(42);
    }

    public static Material[] GenerateAllFacadesWithSeed(int seed)
    {
        if (!Directory.Exists(OutputFolder))
            Directory.CreateDirectory(OutputFolder);

        var rng = new Random(seed);

        var colonialMat    = BuildMaterial("Colonial_BeauxArts",    GenColonialBeauxArts(rng),    0.14f, 0.0f);
        var modernGlassMat = BuildMaterial("Modern_DarkGlass",      GenModernDarkGlass(rng),      0.92f, 0.05f);
        var brownConcMat   = BuildMaterial("Brown_BandedConcrete",  GenBrownBandedConcrete(rng),  0.08f, 0.0f);
        var artDecoMat     = BuildMaterial("White_ArtDeco",         GenWhiteArtDeco(rng),         0.18f, 0.0f);

        // Also generate surface textures for the city ground
        BuildSurfaceTextures(rng);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        var materials = new[] { colonialMat, modernGlassMat, brownConcMat, artDecoMat };

        var builder = UnityEngine.Object.FindAnyObjectByType<MedinaBuilder>();
        if (builder != null)
        {
            builder.wallMaterials = materials;
            builder.textureTileSize = builder.floorHeight;
            EditorUtility.SetDirty(builder);
            Debug.Log("[FacadeGenerator] Assigned 4 procedural facade materials to MedinaBuilder.");
        }

        Debug.Log("<color=green>[FacadeGenerator] Generated 4 high-fidelity facade textures (1024x1024, Voronoi + SDF + Perlin-FBM) in " + OutputFolder + "</color>");
        return materials;
    }

    // =========================================================================
    // COLONIAL BEAUX-ARTS / HAUSSMANNIAN
    // Warm cream limestone: Voronoi stone blocks, SDF French double windows,
    // chamfered stone reveals, horizontal floor band cornices,
    // wrought-iron balcony rail pattern, classical pilaster shadows
    // =========================================================================
    private static Pixel[,] GenColonialBeauxArts(Random rng)
    {
        var px = new Pixel[W, H];

        // --- Base colors ---
        var stoneWarm    = new Color(0.956f, 0.937f, 0.898f); // cream limestone lit face
        var stoneShad    = new Color(0.820f, 0.800f, 0.760f); // cream in shadow
        var mortarColor  = new Color(0.780f, 0.768f, 0.748f); // mortar joints
        var trimGrey     = new Color(0.840f, 0.822f, 0.790f); // cornice trim
        var glassCol     = new Color(0.090f, 0.115f, 0.155f); // dark glass
        var glassRefl    = new Color(0.180f, 0.230f, 0.300f); // glass highlight
        var shutterCol   = new Color(0.235f, 0.300f, 0.235f); // dark green shutters
        var ironCol      = new Color(0.055f, 0.058f, 0.063f); // wrought iron
        var ironHighl    = new Color(0.100f, 0.108f, 0.120f); // iron highlight

        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            float fx = x / (float)W;
            float fy = y / (float)H;

            // 1. Voronoi stone block texture (simulates cut limestone courses)
            float stoneNoise = VoronoiStone(fx * 3.5f, fy * 5.0f, rng, 0.018f, 0.022f);
            // FBM surface aging: subtle long-wave color variation
            float fbm = FBM(fx * 2.1f + 0.3f, fy * 1.8f + 0.7f, 4, 0.5f, 2.0f) * 0.5f + 0.5f;

            Color stone = Color.Lerp(stoneShad, stoneWarm, fbm * 0.6f + 0.3f + stoneNoise * 0.12f);

            // 2. Horizontal mortar joints between stone courses (every ~52 px)
            float courseH = 52f; // px per course
            float jointThk = 2.5f;
            float coursePhase = (y % courseH) / courseH;
            float jointMask = 1f - SmoothStep(0f, jointThk / courseH, coursePhase)
                                 - SmoothStep(1f - jointThk / courseH, 1f, coursePhase);
            if (jointMask < 0.5f) stone = Color.Lerp(mortarColor, stone, jointMask * 2f);

            // 3. Vertical mortar joints (offset every other course)
            int course = (int)(y / courseH);
            float xOff = (course % 2 == 0) ? 0f : 0.5f;
            float blockW = 128f; // px per block
            float bx = ((x / (float)W + xOff) * W) % blockW;
            float vJointMask = 1f - SmoothStep(0f, 2.5f / blockW, bx / blockW)
                                  - SmoothStep(1f - 2.5f / blockW, 1f, bx / blockW);
            if (vJointMask < 0.5f && jointMask > 0.5f)
                stone = Color.Lerp(mortarColor, stone, vJointMask * 2f);

            // 4. Floor cornice bands (top 50px and bottom 25px of each floor module)
            // The texture represents ONE floor. Top = cornice zone, bottom = sill zone.
            float corniceBlend = 0f;
            if (fy > 0.90f) corniceBlend = (fy - 0.90f) / 0.10f;   // top 10% = cornice
            if (fy < 0.06f) corniceBlend = 1f - fy / 0.06f;         // bottom 6% = sill band
            stone = Color.Lerp(stone, trimGrey, corniceBlend * 0.7f);

            // 5. Pilasters (vertical quasi-columns): narrow raised bands at x = 0, 0.5
            float pilasterDist = Mathf.Min(Mathf.Abs(fx - 0.00f), Mathf.Abs(fx - 0.50f), Mathf.Abs(fx - 1.00f));
            float pilasterW = 0.028f;
            float pilasterBlend = 1f - SmoothStep(pilasterW * 0.5f, pilasterW, pilasterDist);
            stone = Color.Lerp(stone, trimGrey * 0.92f, pilasterBlend * 0.4f);

            float heightVal = 0.52f + stoneNoise * 0.1f + (1f - jointMask) * (-0.12f);

            // 6. SDF window opening: two French double windows per bay,
            //    at horizontal positions 0.20-0.42 and 0.58-0.80 of the bay
            //    and vertically 0.14 to 0.82 of the floor height
            float winH_lo = 0.14f; float winH_hi = 0.82f;
            float[] winX = { 0.20f, 0.58f };
            float[] winW2 = { 0.22f, 0.22f };

            bool inWindow = false;
            float winSDF = 999f;
            foreach (var wx in winX)
            {
                float sdX = Mathf.Max(wx - fx, fx - (wx + winW2[0]));
                float sdY = Mathf.Max(winH_lo - fy, fy - winH_hi);
                float sd = Mathf.Max(sdX, sdY);
                winSDF = Mathf.Min(winSDF, sd);
                if (sd <= 0f) inWindow = true;
            }

            if (inWindow)
            {
                // Inside window: dark glass with reflective gradient
                float glassGrad = Mathf.Clamp01((fy - winH_lo) / (winH_hi - winH_lo));
                float reflectionBand = Mathf.Pow(Mathf.Sin(glassGrad * Mathf.PI), 2.5f);
                stone = Color.Lerp(glassCol, glassRefl, reflectionBand * 0.55f);

                // Glazing bar cross (central vertical + horizontal divider)
                float barThk = 0.012f;
                foreach (var wx in winX)
                {
                    float barCenterX = wx + winW2[0] * 0.5f;
                    float barCenterY = (winH_lo + winH_hi) * 0.5f;
                    if (Mathf.Abs(fx - barCenterX) < barThk * 0.5f) stone = Color.Lerp(stone, stoneWarm * 0.9f, 0.9f);
                    if (Mathf.Abs(fy - barCenterY) < barThk * 0.3f) stone = Color.Lerp(stone, stoneWarm * 0.9f, 0.9f);
                }

                heightVal = 0.05f;
            }
            else if (winSDF < 0.025f)
            {
                // Window reveal / chamfered stone embrasure - shadow darkens inward
                float revealDepth = 1f - (winSDF / 0.025f);
                float shadowAmt = revealDepth * revealDepth * 0.55f;
                stone = stone * (1f - shadowAmt);
                heightVal = Mathf.Lerp(heightVal, 0.05f, revealDepth);
            }

            // 7. Shutter fins alongside windows (green painted timber louvres)
            foreach (var wx in winX)
            {
                float shutterLX = wx - 0.055f;
                float shutterRX = wx + winW2[0] + 0.015f;
                float shutterWw = 0.045f;
                bool inLeftShutter  = fx >= shutterLX && fx <= shutterLX + shutterWw && fy >= winH_lo && fy <= winH_hi;
                bool inRightShutter = fx >= shutterRX && fx <= shutterRX + shutterWw && fy >= winH_lo && fy <= winH_hi;
                if (inLeftShutter || inRightShutter)
                {
                    // Louvre slat pattern: horizontal fins
                    float slatPhase = (fy * H) % 10f;
                    float slatAlpha = SmoothStep(0f, 2f, slatPhase) * (1f - SmoothStep(7f, 10f, slatPhase));
                    stone = Color.Lerp(shutterCol * 0.7f, shutterCol * 1.1f, slatAlpha);
                    heightVal = 0.42f + slatAlpha * 0.08f;
                }
            }

            // 8. Wrought-iron balcony rail along bottom 10% of floor module
            if (fy < 0.14f && fy > 0.08f)
            {
                // Vertical pickets every 16px
                float picketPhase = (x % 16) / 16f;
                float picketShape = 1f - SmoothStep(0.35f, 0.65f, picketPhase);
                if (picketShape > 0.1f)
                {
                    float ironBlend = picketShape * 0.85f;
                    stone = Color.Lerp(stone, ironCol + (ironHighl - ironCol) * (fy / 0.14f), ironBlend);
                    heightVal = Mathf.Lerp(heightVal, 0.6f, ironBlend);
                }
            }

            // 9. Final stone aging: dark staining in crevices (ambient occlusion bake)
            float aoCrevice = Mathf.Clamp01((1f - jointMask) + (1f - vJointMask) - 0.5f);
            stone *= (1f - aoCrevice * 0.18f);

            px[x, y] = new Pixel(stone, heightVal);
        }

        return px;
    }

    // =========================================================================
    // MODERN DARK REFLECTIVE GLASS
    // Deep blue tinted solar glass curtain wall with dark metallic mullions,
    // horizontal transoms, sky reflection gradients, reflection of surroundings
    // =========================================================================
    private static Pixel[,] GenModernDarkGlass(Random rng)
    {
        var px = new Pixel[W, H];

        var glassBase   = new Color(0.055f, 0.085f, 0.135f);
        var glassMid    = new Color(0.100f, 0.155f, 0.230f);
        var glassLight  = new Color(0.200f, 0.290f, 0.400f);
        var glassReflSky= new Color(0.420f, 0.620f, 0.880f);
        var mullionCol  = new Color(0.038f, 0.042f, 0.048f);
        var mullionHl   = new Color(0.065f, 0.072f, 0.082f);

        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            float fx = x / (float)W;
            float fy = y / (float)H;

            // 1. Glass panel base gradient - sky reflection rises toward top
            float skyReflAmt = Mathf.Pow(fy, 0.7f);
            Color glass = Color.Lerp(glassBase, glassMid, fy * 0.6f);
            glass = Color.Lerp(glass, glassReflSky, skyReflAmt * 0.28f);

            // 2. Subtle environment reflection ripple (simulates distant street/buildings)
            float envFBM = FBM(fx * 1.8f, fy * 0.4f + 0.1f, 3, 0.4f, 2.0f) * 0.5f + 0.5f;
            glass = Color.Lerp(glass, glassLight, envFBM * 0.12f);

            // 3. Mullions: vertical every 1/8 of bay width, horizontal every floor 1/4
            float mullW = 0.012f;
            float transomH = 0.012f;
            float vMullPhase = (fx * 8f) % 1f;
            float hTransomPhase = (fy * 4f) % 1f;
            bool vMull = vMullPhase < mullW * 8f || vMullPhase > 1f - mullW * 8f;
            bool hTransom = hTransomPhase < transomH * 4f || hTransomPhase > 1f - transomH * 4f;

            float heightVal = 0.72f;

            if (vMull || hTransom)
            {
                float mullBrightness = vMull ? 0.5f : 0.3f;
                glass = Color.Lerp(mullionCol, mullionHl, mullBrightness);
                heightVal = 0.90f; // mullions protrude slightly
            }
            else
            {
                heightVal = 0.68f; // glass is recessed behind mullions
            }

            // 4. Specular highlight streak across each glass panel (simulates light source)
            float panelFX = (fx * 8f) % 1f;
            float panelFY = (fy * 4f) % 1f;
            float specStreak = Mathf.Exp(-Mathf.Pow((panelFX - 0.72f) / 0.08f, 2f))
                             * Mathf.Exp(-Mathf.Pow((panelFY - 0.80f) / 0.15f, 2f));
            glass += new Color(1f, 0.95f, 0.80f) * specStreak * 0.18f;

            px[x, y] = new Pixel(glass, heightVal);
        }

        return px;
    }

    // =========================================================================
    // BROWN BANDED CONCRETE / BRUTALIST
    // Warm sand-brown textured concrete with horizontal banding, deep recessed
    // ribbon windows behind concrete overhanging slabs, aggregate texture
    // =========================================================================
    private static Pixel[,] GenBrownBandedConcrete(Random rng)
    {
        var px = new Pixel[W, H];

        var concreteBase  = new Color(0.588f, 0.512f, 0.420f);
        var concreteDark  = new Color(0.455f, 0.390f, 0.312f);
        var concreteLight = new Color(0.680f, 0.610f, 0.510f);
        var spandrelCol   = new Color(0.265f, 0.210f, 0.165f);
        var glassRibbon   = new Color(0.055f, 0.065f, 0.080f);
        var glassRibbonHl = new Color(0.110f, 0.140f, 0.170f);

        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            float fx = x / (float)W;
            float fy = y / (float)H;

            // 1. Concrete aggregate texture: FBM + cell noise
            float agg = FBM(fx * 18f, fy * 18f, 5, 0.55f, 2.1f) * 0.5f + 0.5f;
            float cell = CellNoise(fx * 24f, fy * 24f) * 0.5f + 0.5f;
            float roughness = agg * 0.65f + cell * 0.35f;
            Color concrete = Color.Lerp(concreteDark, concreteLight, roughness);

            // 2. Horizontal banding - pronounced structural slab lines every floor module
            float slabPhase = fy;
            // Top 20% = exposed concrete slab overhang (darker, projecting)
            float slabBlend = 0f;
            if (slabPhase > 0.78f) slabBlend = (slabPhase - 0.78f) / 0.22f;
            concrete = Color.Lerp(concrete, concreteDark * 0.75f, slabBlend);

            float heightVal = 0.52f + roughness * 0.08f - slabBlend * 0.1f;

            // 3. Spandrel panel band: bottom 30% = dark bronze spandrel cladding
            if (slabPhase < 0.30f)
            {
                float spandBlend = 1f - slabPhase / 0.30f;
                float spandRough = FBM(fx * 12f, fy * 50f, 3, 0.4f, 2f) * 0.3f + 0.7f;
                concrete = Color.Lerp(concrete, spandrelCol * spandRough, spandBlend * 0.90f);
                heightVal = Mathf.Lerp(heightVal, 0.3f, spandBlend);
            }

            // 4. Ribbon window zone: 30% to 72% of floor height = deep recessed glass strip
            bool inRibbon = slabPhase >= 0.30f && slabPhase <= 0.72f;
            if (inRibbon)
            {
                float ribbonY = (slabPhase - 0.30f) / 0.42f;
                Color glassRib = Color.Lerp(glassRibbon, glassRibbonHl, ribbonY * 0.6f);
                // Narrow concrete columns every 1/6 of width dividing the ribbon
                float colPhase = (fx * 6f) % 1f;
                float colW = 0.09f;
                bool inCol = colPhase < colW || colPhase > 1f - colW;
                if (inCol)
                {
                    concrete = Color.Lerp(concrete, concreteDark, 0.8f);
                    heightVal = 0.65f;
                }
                else
                {
                    concrete = Color.Lerp(concrete, glassRib, 0.95f);
                    // Shadow cast from overhanging slab above: top of ribbon is darkest
                    float shadowAmt = (1f - ribbonY) * 0.4f;
                    concrete *= (1f - shadowAmt);
                    heightVal = 0.08f;
                }
            }

            // 5. Vertical fin ribs on the concrete face (formwork left textures)
            float finPhase = (fx * W) % 42f;
            float finBlend = Mathf.Exp(-Mathf.Pow((finPhase - 21f) / 3f, 2f)) * 0.06f;
            heightVal += finBlend;
            concrete = Color.Lerp(concrete, concrete * (1f + finBlend * 0.5f), finBlend);

            px[x, y] = new Pixel(concrete, heightVal);
        }

        return px;
    }

    // =========================================================================
    // WHITE ART DECO / FUNCTIONALIST ADMINISTRATION
    // Chalk white limestone, clean punched rectangular window grid,
    // horizontal stringcourses, fluted geometric relief panels,
    // subtle warm sun yellowing at base, clean shadow lines
    // =========================================================================
    private static Pixel[,] GenWhiteArtDeco(Random rng)
    {
        var px = new Pixel[W, H];

        var chalkWhite   = new Color(0.924f, 0.922f, 0.908f);
        var warmWhite    = new Color(0.945f, 0.938f, 0.912f);
        var greyReveal   = new Color(0.760f, 0.755f, 0.742f);
        var glassCol     = new Color(0.075f, 0.090f, 0.108f);
        var glassHl      = new Color(0.165f, 0.200f, 0.250f);
        var yellowBase   = new Color(0.900f, 0.880f, 0.820f); // slight warm toning from sun

        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            float fx = x / (float)W;
            float fy = y / (float)H;

            // 1. Base chalk white with subtle warm FBM aging
            float fbm = FBM(fx * 1.5f + 0.9f, fy * 1.2f, 3, 0.45f, 2.0f) * 0.5f + 0.5f;
            float sunStain = Mathf.Pow(1f - fy, 2.5f) * 0.3f; // sun staining at base
            Color wall = Color.Lerp(chalkWhite, warmWhite, fbm * 0.4f);
            wall = Color.Lerp(wall, yellowBase, sunStain);

            // 2. Horizontal stringcourse bands (every 3 at: 0.0, 0.33, 0.67, 1.0 of floor height)
            float strW = 0.030f;
            float strAmt = 0f;
            for (float st = 0f; st <= 1f; st += 0.33f)
                strAmt = Mathf.Max(strAmt, 1f - SmoothStep(0f, strW, Mathf.Abs(fy - st)));
            wall = Color.Lerp(wall, greyReveal, strAmt * 0.5f);

            float heightVal = 0.55f + fbm * 0.04f + strAmt * 0.12f;

            // 3. Fluted panel relief between windows (geometric Art Deco fluting)
            float flutePhase = (fx * W) % 24f;
            float fluteRelief = Mathf.Sin(flutePhase / 24f * Mathf.PI * 2f) * 0.5f + 0.5f;
            float fluteZone = fy > 0.07f && fy < 0.13f ? 1f : 0f;
            fluteZone += fy > 0.87f && fy < 0.94f ? 1f : 0f;
            wall = Color.Lerp(wall, wall * (0.80f + fluteRelief * 0.25f), fluteZone * 0.8f);
            heightVal += fluteRelief * fluteZone * 0.08f;

            // 4. Single punched window per bay, vertically 0.18 to 0.80, horizontally 0.20 to 0.80
            float winLo = 0.18f, winHi = 0.80f, winL = 0.22f, winR = 0.78f;
            float sdX = Mathf.Max(winL - fx, fx - winR);
            float sdY = Mathf.Max(winLo - fy, fy - winHi);
            float winSDF = Mathf.Max(sdX, sdY);
            bool inWin = winSDF <= 0f;

            if (inWin)
            {
                float glassGrad = (fy - winLo) / (winHi - winLo);
                float skyBlend = Mathf.Pow(glassGrad, 0.8f) * 0.4f;
                wall = Color.Lerp(glassCol, glassHl, skyBlend);
                heightVal = 0.04f;
            }
            else if (winSDF < 0.03f)
            {
                // Chamfered limestone reveal - catches shadow
                float revealDepth = 1f - (winSDF / 0.03f);
                float shadow = revealDepth * revealDepth;
                wall *= (1f - shadow * 0.42f);
                wall = Color.Lerp(wall, greyReveal, revealDepth * 0.3f);
                heightVal = Mathf.Lerp(heightVal, 0.04f, revealDepth * revealDepth);
            }

            // 5. Art Deco stepped parapet crown at top of module (top 8%)
            if (fy > 0.92f)
            {
                float parapetT = (fy - 0.92f) / 0.08f;
                // Stepped profile: each bay has center stepped crown
                float stepCenterDist = Mathf.Abs(fx - 0.5f);
                float stepBlend = SmoothStep(0.35f, 0.20f, stepCenterDist);
                heightVal = Mathf.Lerp(heightVal, heightVal + 0.15f * parapetT * stepBlend, parapetT);
                wall = Color.Lerp(wall, greyReveal, parapetT * 0.25f);
            }

            // 6. Subtle circular medallion relief at top-center of each bay (Art Deco motif)
            float medalDist = Mathf.Sqrt(Mathf.Pow((fx - 0.5f) * 2f, 2f) + Mathf.Pow((fy - 0.90f) * 1.5f, 2f));
            float medalBlend = 1f - SmoothStep(0.08f, 0.12f, medalDist);
            heightVal += medalBlend * 0.1f;
            wall = Color.Lerp(wall, greyReveal * 0.95f, medalBlend * 0.3f);

            px[x, y] = new Pixel(wall, heightVal);
        }

        return px;
    }

    // =========================================================================
    // SURFACE TEXTURES: Road, Pavement, Ground
    // =========================================================================
    private static void BuildSurfaceTextures(Random rng)
    {
        // --- Stone Pavement (promenade walkway) ---
        var pavePx = new Pixel[W, H];
        var paveBase  = new Color(0.820f, 0.802f, 0.775f);
        var paveDark  = new Color(0.700f, 0.682f, 0.658f);
        var paveMortar= new Color(0.640f, 0.625f, 0.600f);
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            float fx = x / (float)W;
            float fy = y / (float)H;
            // 60x40 px stone tiles with 3px mortar joints
            float tileX = (x % 128) / 128f;
            float tileY = (y % 96) / 96f;
            float jX = 1f - SmoothStep(0f, 0.025f, tileX) - SmoothStep(0.975f, 1f, tileX);
            float jY = 1f - SmoothStep(0f, 0.03f, tileY) - SmoothStep(0.97f, 1f, tileY);
            float joint = Mathf.Min(jX, jY);
            float fbm = FBM(fx * 8f, fy * 8f, 4, 0.5f, 2f) * 0.5f + 0.5f;
            Color pave = Color.Lerp(paveDark, paveBase, fbm * 0.6f + 0.2f);
            if (joint < 0.5f) pave = Color.Lerp(paveMortar, pave, joint * 2f);
            float h = 0.5f + fbm * 0.06f + (1f - joint) * (-0.1f);
            pavePx[x, y] = new Pixel(pave, h);
        }
        SavePixels(pavePx, "Assets/Generated/Facades/Pavement_Stone", 0.12f, 0f);

        // --- Road Asphalt ---
        var roadPx = new Pixel[W, H];
        var asphaltBase = new Color(0.235f, 0.228f, 0.218f);
        var asphaltDark = new Color(0.165f, 0.158f, 0.148f);
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            float fx = x / (float)W;
            float fy = y / (float)H;
            float agg = FBM(fx * 32f, fy * 32f, 5, 0.6f, 2f) * 0.5f + 0.5f;
            float cell = CellNoise(fx * 48f, fy * 48f) * 0.5f + 0.5f;
            Color road = Color.Lerp(asphaltDark, asphaltBase, agg * 0.6f + cell * 0.4f);
            float h = 0.48f + agg * 0.05f;
            roadPx[x, y] = new Pixel(road, h);
        }
        SavePixels(roadPx, "Assets/Generated/Facades/Road_Asphalt", 0.05f, 0f);

        // Apply to scene materials
        ApplySurfaceMaterial("Assets/Generated/Facades/Pavement_Stone", "Assets/Generated/Bourguiba/Bourguiba_Pavement.mat");
        ApplySurfaceMaterial("Assets/Generated/Facades/Pavement_Stone", "Assets/Generated/Materials/Ground.mat");
        ApplySurfaceMaterial("Assets/Generated/Facades/Road_Asphalt", "Assets/Generated/Materials/Road.mat");
    }

    private static void ApplySurfaceMaterial(string texBasePath, string matPath)
    {
        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(texBasePath + "_Albedo.png");
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(texBasePath + "_Normal.png");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null || albedo == null) return;
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
        if (mat.HasProperty("_BumpMap") && normal != null) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
        if (mat.HasProperty("_BaseMapTiling")) mat.SetVector("_BaseMapTiling", new Vector4(8f, 8f, 0f, 0f));
        mat.SetTextureScale("_BaseMap", new Vector2(8f, 8f));
        EditorUtility.SetDirty(mat);
    }

    // =========================================================================
    // MATERIAL BUILDER - saves PNG, imports, creates URP Lit material
    // =========================================================================
    private static Material BuildMaterial(string styleName, Pixel[,] pixels, float smoothness, float metallic)
    {
        return SavePixels(pixels, Path.Combine(OutputFolder, styleName), smoothness, metallic,
                          Path.Combine(OutputFolder, styleName + "_Facade.mat"));
    }

    private static Material SavePixels(Pixel[,] pixels, string basePath, float smoothness, float metallic,
                                        string matPath = null)
    {
        string albedoPath = basePath + "_Albedo.png";
        string normalPath = basePath + "_Normal.png";

        // Build albedo texture
        var albedoTex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        var albedoCols = new Color32[W * H];
        var heightMap = new float[W, H];

        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            albedoCols[y * W + x] = (Color32)pixels[x, y].col;
            heightMap[x, y] = pixels[x, y].height;
        }

        albedoTex.SetPixels32(albedoCols);
        albedoTex.Apply();
        File.WriteAllBytes(albedoPath, albedoTex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(albedoTex);

        // Build normal map via Sobel
        var normTex = SobelNormalMap(heightMap, NormalStrength);
        File.WriteAllBytes(normalPath, normTex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(normTex);

        // Import albedo
        AssetDatabase.ImportAsset(albedoPath, ImportAssetOptions.ForceUpdate);
        var ai = AssetImporter.GetAtPath(albedoPath) as TextureImporter;
        if (ai != null) { ai.wrapMode = TextureWrapMode.Repeat; ai.maxTextureSize = 1024; ai.SaveAndReimport(); }

        // Import normal map
        AssetDatabase.ImportAsset(normalPath, ImportAssetOptions.ForceUpdate);
        var ni = AssetImporter.GetAtPath(normalPath) as TextureImporter;
        if (ni != null) { ni.textureType = TextureImporterType.NormalMap; ni.wrapMode = TextureWrapMode.Repeat; ni.maxTextureSize = 1024; ni.SaveAndReimport(); }

        if (matPath == null) return null;

        var importedAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
        var importedNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);

        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        mat.shader = shader;

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color"))     mat.SetColor("_Color", Color.white);
        if (mat.HasProperty("_BaseMap"))   mat.SetTexture("_BaseMap",   importedAlbedo);
        if (mat.HasProperty("_MainTex"))   mat.SetTexture("_MainTex",   importedAlbedo);
        if (mat.HasProperty("_BumpMap") && importedNormal != null)
        {
            mat.SetTexture("_BumpMap", importedNormal);
            mat.EnableKeyword("_NORMALMAP");
            if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 1.4f);
        }
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Metallic"))   mat.SetFloat("_Metallic",   metallic);
        // Keep one imported texture repeat per generated facade module.
        mat.SetTextureScale("_BaseMap", new Vector2(1f, 1f));

        EditorUtility.SetDirty(mat);
        return mat;
    }

    // =========================================================================
    // NORMAL MAP - Sobel filter on height map
    // =========================================================================
    private static Texture2D SobelNormalMap(float[,] h, float strength)
    {
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        var cols = new Color32[W * H];

        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            // Wrapping Sobel kernel samples
            float l = h[Mod(x - 1, W), y];
            float r = h[Mod(x + 1, W), y];
            float d = h[x, Mod(y - 1, H)];
            float u = h[x, Mod(y + 1, H)];
            float dl= h[Mod(x - 1, W), Mod(y - 1, H)];
            float dr= h[Mod(x + 1, W), Mod(y - 1, H)];
            float ul= h[Mod(x - 1, W), Mod(y + 1, H)];
            float ur= h[Mod(x + 1, W), Mod(y + 1, H)];

            float gX = (r - l) * 2f + (dr - dl) + (ur - ul);
            float gY = (u - d) * 2f + (ul - dl) + (ur - dr);
            gX *= strength / W;
            gY *= strength / H;

            var n = new Vector3(-gX, -gY, 1f).normalized;
            byte nx = (byte)((n.x * 0.5f + 0.5f) * 255f);
            byte ny = (byte)((n.y * 0.5f + 0.5f) * 255f);
            byte nz = (byte)((n.z * 0.5f + 0.5f) * 255f);
            cols[y * W + x] = new Color32(nx, ny, nz, 255);
        }
        tex.SetPixels32(cols);
        tex.Apply();
        return tex;
    }

    // =========================================================================
    // MATH PRIMITIVES
    // =========================================================================

    // Voronoi stone block noise: returns edge distance [0..1]
    private static float VoronoiStone(float px, float py, Random rng, float jitterX, float jitterY)
    {
        int ix = Mathf.FloorToInt(px);
        int iy = Mathf.FloorToInt(py);
        float minDist = float.MaxValue;
        for (int dy = -1; dy <= 1; dy++)
        for (int dx = -1; dx <= 1; dx++)
        {
            int cx = ix + dx, cy = iy + dy;
            // Deterministic per-cell jitter from hash
            float jx = Hash(cx * 1627 + cy * 31337 + 1) * jitterX * 2f - jitterX;
            float jy = Hash(cx * 2311 + cy * 7919  + 2) * jitterY * 2f - jitterY;
            float fx2 = cx + 0.5f + jx;
            float fy2 = cy + 0.5f + jy;
            float d = Mathf.Sqrt((px - fx2) * (px - fx2) + (py - fy2) * (py - fy2));
            minDist = Mathf.Min(minDist, d);
        }
        return Mathf.Clamp01(1f - minDist * 2.5f);
    }

    // FBM - Fractal Brownian Motion (sum of octaves of smooth noise)
    private static float FBM(float x, float y, int octaves, float persistence, float lacunarity)
    {
        float value = 0f, amplitude = 0.5f, frequency = 1f, maxVal = 0f;
        for (int i = 0; i < octaves; i++)
        {
            value += SmoothNoise(x * frequency, y * frequency) * amplitude;
            maxVal += amplitude;
            amplitude *= persistence;
            frequency *= lacunarity;
        }
        return value / maxVal;
    }

    // Smooth value noise (bilinear interpolation on grid)
    private static float SmoothNoise(float x, float y)
    {
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float tx = x - ix, ty = y - iy;
        float ux = tx * tx * (3f - 2f * tx);
        float uy = ty * ty * (3f - 2f * ty);
        float a = Hash(ix, iy), b = Hash(ix + 1, iy), c = Hash(ix, iy + 1), d = Hash(ix + 1, iy + 1);
        return Mathf.Lerp(Mathf.Lerp(a, b, ux), Mathf.Lerp(c, d, ux), uy) * 2f - 1f;
    }

    // Cellular (Worley) noise - returns F1 distance
    private static float CellNoise(float x, float y)
    {
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float minD = float.MaxValue;
        for (int dy = -1; dy <= 1; dy++)
        for (int dx = -1; dx <= 1; dx++)
        {
            float fx = ix + dx + Hash(ix + dx, iy + dy);
            float fy = iy + dy + Hash(ix + dx + 100, iy + dy + 100);
            float d = (x - fx) * (x - fx) + (y - fy) * (y - fy);
            minD = Mathf.Min(minD, d);
        }
        return Mathf.Clamp01(Mathf.Sqrt(minD));
    }

    private static float Hash(int x, int y) { return Hash(x * 1627 + y * 31337); }
    private static float Hash(int n) { n = (n << 13) ^ n; return (1f - ((n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff) / 1073741824f) * 0.5f + 0.5f; }
    private static float Hash(float n) { return Hash((int)(n * 73856093)); }

    private static float SmoothStep(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3f - 2f * t);
    }

    private static int Mod(int x, int m) { return ((x % m) + m) % m; }

    // =========================================================================
    // PIXEL STRUCT
    // =========================================================================
    private struct Pixel
    {
        public Color col;
        public float height;
        public Pixel(Color c, float h) { col = c; height = h; }
    }

    // Legacy helper kept for compatibility
    private static Color32 AddNoise(Color32 c, byte n) =>
        new Color32(
            (byte)Mathf.Clamp(c.r + n, 0, 255),
            (byte)Mathf.Clamp(c.g + n, 0, 255),
            (byte)Mathf.Clamp(c.b + n, 0, 255),
            255
        );
}
