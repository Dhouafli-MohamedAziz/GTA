using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class TunisVisualMasterUpgrade
{
    private const string MatDir = "Assets/Generated/PBR_Materials/";

    [MenuItem("Tunisia/Apply Visual Master Upgrade")]
    public static void ApplyUpgrade()
    {
        if (!Directory.Exists(MatDir)) Directory.CreateDirectory(MatDir);

        // 1. Generate PBR Textures
        TunisPBRTextureGenerator.GenerateAllTextures();

        // 2. Load Textures & Set Texture Import Settings (Mark Normal Maps properly)
        ConfigureTextureImporter(TunisPBRTextureGenerator.TexDir + "Bourguiba_Paving_Normal.png", true);
        ConfigureTextureImporter(TunisPBRTextureGenerator.TexDir + "Travertine_Marble_Normal.png", true);
        AssetDatabase.Refresh();

        var texPavingAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>(TunisPBRTextureGenerator.TexDir + "Bourguiba_Paving_Albedo.png");
        var texPavingNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(TunisPBRTextureGenerator.TexDir + "Bourguiba_Paving_Normal.png");
        var texTravertineAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>(TunisPBRTextureGenerator.TexDir + "Travertine_Marble_Albedo.png");
        var texTravertineNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(TunisPBRTextureGenerator.TexDir + "Travertine_Marble_Normal.png");
        var texFlag = AssetDatabase.LoadAssetAtPath<Texture2D>(TunisPBRTextureGenerator.TexDir + "Tunisian_National_Flag.png");
        var texFoliage = AssetDatabase.LoadAssetAtPath<Texture2D>(TunisPBRTextureGenerator.TexDir + "Ficus_Foliage_Albedo.png");
        var texAsphalt = AssetDatabase.LoadAssetAtPath<Texture2D>(TunisPBRTextureGenerator.TexDir + "Tunis_Asphalt_Albedo.png");
        var texPlaque = AssetDatabase.LoadAssetAtPath<Texture2D>(TunisPBRTextureGenerator.TexDir + "Dedication_Plaque.png");

        // 3. Create or Update PBR Materials
        var matPavement = GetOrCreatePBRMaterial("Mat_PBR_Pavement.mat", texPavingAlbedo, texPavingNormal, 0.25f, 0.0f, new Vector2(70f, 6.5f));
        var matTravertine = GetOrCreatePBRMaterial("Mat_PBR_Travertine.mat", texTravertineAlbedo, texTravertineNormal, 0.42f, 0.0f, new Vector2(2f, 4f));
        var matTravertineBevel = GetOrCreatePBRMaterial("Mat_PBR_TravertineBevel.mat", texTravertineAlbedo, texTravertineNormal, 0.35f, 0.0f, new Vector2(3f, 1f));
        var matPlaque = GetOrCreatePBRMaterial("Mat_PBR_BronzePlaque.mat", texPlaque, null, 0.65f, 0.85f);
        var matFlag = GetOrCreatePBRMaterial("Mat_PBR_TunisianFlag.mat", texFlag, null, 0.25f, 0.0f);
        var matFoliage = GetOrCreatePBRMaterial("Mat_PBR_FicusFoliage.mat", texFoliage, null, 0.30f, 0.0f, new Vector2(4f, 4f));
        var matAsphalt = GetOrCreatePBRMaterial("Mat_PBR_Asphalt.mat", texAsphalt, null, 0.20f, 0.0f, new Vector2(12f, 48f));
        var matCable = GetOrCreatePBRMaterial("Mat_PBR_SteelCable.mat", null, null, 0.60f, 0.85f, Vector2.one, new Color(0.12f, 0.12f, 0.14f));
        var matTaxiYellow = GetOrCreatePBRMaterial("Mat_PBR_TaxiYellow.mat", null, null, 0.80f, 0.20f, Vector2.one, new Color(0.98f, 0.78f, 0.05f));

        // 4. Apply PBR Materials to Scene Geometry
        ApplyMaterialsToScene(matPavement, matTravertine, matTravertineBevel, matPlaque, matFlag, matFoliage, matAsphalt);

        // 5. Rebuild Suspension Cables for Sky Bunting
        RebuildSkyBuntingCables(matCable);

        // 6. Spawn High-Quality Tunis Yellow Taxi in Camera View
        SpawnShowcaseTaxi(matTaxiYellow);

        // 7. Tune URP Global Volume & Lighting for Filmic GTA Golden Hour
        UpgradeURPPostProcessing();

        if (!Application.isPlaying)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
        }
        Debug.Log("<color=green>[TunisVisualMasterUpgrade] Visual Master Upgrade successfully applied!</color>");
    }

    private static void ConfigureTextureImporter(string path, bool isNormal)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 16;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
        }
    }

    private static Material GetOrCreatePBRMaterial(string fileName, Texture2D albedo, Texture2D normal,
                                                  float smoothness, float metallic, Vector2? tiling = null, Color? baseColor = null)
    {
        string path = MatDir + fileName;
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(sh) { name = fileName };
            AssetDatabase.CreateAsset(mat, path);
        }

        if (albedo != null)
        {
            mat.SetTexture("_BaseMap", albedo);
            mat.SetColor("_BaseColor", Color.white);
        }
        else if (baseColor.HasValue)
        {
            mat.SetColor("_BaseColor", baseColor.Value);
        }

        if (normal != null)
        {
            mat.SetTexture("_BumpMap", normal);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_BumpScale", 1.0f);
        }

        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);

        if (tiling.HasValue && albedo != null)
        {
            mat.SetTextureScale("_BaseMap", tiling.Value);
            if (normal != null) mat.SetTextureScale("_BumpMap", tiling.Value);
        }

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void ApplyMaterialsToScene(Material matPavement, Material matTravertine,
                                              Material matTravertineBevel, Material matPlaque,
                                              Material matFlag, Material matFoliage, Material matAsphalt)
    {
        // 1. Promenade Walkway Slab
        var ave = GameObject.Find("AvenueBourguiba");
        if (ave != null)
        {
            var slab = ave.transform.Find("Promenade_Structure/Promenade_PavedSlab");
            if (slab != null) slab.GetComponent<Renderer>().sharedMaterial = matPavement;
        }

        // 2. Bourguiba Memorial Architecture
        var mem = GameObject.Find("BourguibaMemorial");
        if (mem != null)
        {
            // Plaza base steps
            var pStep1 = mem.transform.Find("Plaza_Foundation/Plaza_Step_1");
            if (pStep1 != null) pStep1.GetComponent<Renderer>().sharedMaterial = matPavement;
            var pStep2 = mem.transform.Find("Plaza_Foundation/Plaza_Step_2");
            if (pStep2 != null) pStep2.GetComponent<Renderer>().sharedMaterial = matPavement;

            // Pedestal Shaft & Wings
            var pedArch = mem.transform.Find("Pedestal_Architecture");
            if (pedArch != null)
            {
                for (int i = 0; i < pedArch.childCount; i++)
                {
                    var ch = pedArch.GetChild(i);
                    var rend = ch.GetComponent<Renderer>();
                    if (rend == null) continue;

                    if (ch.name.Contains("Bevel") || ch.name.Contains("Panel") || ch.name.Contains("SlopedCap") || ch.name.Contains("Ledge"))
                    {
                        rend.sharedMaterial = matTravertineBevel;
                    }
                    else
                    {
                        rend.sharedMaterial = matTravertine;
                    }
                }

                // Add or update Dedication Plaque on the rear face (facing East towards camera)
                var plaque = pedArch.Find("Bronze_Dedication_Plaque");
                if (plaque == null)
                {
                    var plaqueGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    plaqueGo.name = "Bronze_Dedication_Plaque";
                    plaqueGo.transform.SetParent(pedArch, false);
                    // Local -X points East towards camera when memorial is rotated 180
                    plaqueGo.transform.localPosition = new Vector3(-1.95f, 4.0f, 0f);
                    plaqueGo.transform.localScale = new Vector3(0.04f, 1.15f, 1.85f);
                    plaque = plaqueGo.transform;
                    var col = plaqueGo.GetComponent<Collider>();
                    if (col != null) Object.DestroyImmediate(col);
                }
                plaque.GetComponent<Renderer>().sharedMaterial = matPlaque;
            }

            // Bronze Equestrian Statue: enhance specular & metallic
            var sc = mem.transform.Find("Bronze_Equestrian_Sculpture");
            if (sc != null)
            {
                var rends = sc.GetComponentsInChildren<Renderer>();
                var bronzeMat = GetOrCreatePBRMaterial("Mat_PBR_BronzeSculpture.mat", null, null, 0.58f, 0.88f, Vector2.one, new Color(0.18f, 0.16f, 0.14f));
                foreach (var r in rends)
                {
                    r.sharedMaterial = bronzeMat;
                }
            }
        }

        // 3. National Flag on Lamppost
        var flagBody = GameObject.Find("NationalFlag_Body");
        if (flagBody != null)
        {
            flagBody.GetComponent<Renderer>().sharedMaterial = matFlag;
        }

        // 4. Manicured Ficus Trees
        var ficusRoot = GameObject.Find("Promenade_Manicured_Trees");
        if (ficusRoot != null)
        {
            for (int i = 0; i < ficusRoot.transform.childCount; i++)
            {
                var t = ficusRoot.transform.GetChild(i);
                var cube = t.Find("Canopy_Cube");
                if (cube != null) cube.GetComponent<Renderer>().sharedMaterial = matFoliage;
                var dome = t.Find("Canopy_TopDome");
                if (dome != null) dome.GetComponent<Renderer>().sharedMaterial = matFoliage;
            }
        }

        // 5. Road Asphalt
        var roadNet = GameObject.Find("Tunis_Road_Network");
        if (roadNet != null)
        {
            var rends = roadNet.GetComponentsInChildren<Renderer>();
            foreach (var r in rends)
            {
                if (r.name.Contains("Asphalt") || r.name.Contains("Roadway") || r.name.Contains("Roundabout"))
                {
                    r.sharedMaterial = matAsphalt;
                }
            }
        }
    }

    private static void RebuildSkyBuntingCables(Material matCable)
    {
        var skyBunting = GameObject.Find("Sky_Bunting_CrissCross");
        if (skyBunting == null) return;

        // Remove old cables if any
        var oldCables = skyBunting.transform.Find("Suspension_Cables");
        if (oldCables != null) Undo.DestroyObjectImmediate(oldCables.gameObject);

        var cablesGroup = new GameObject("Suspension_Cables");
        cablesGroup.transform.SetParent(skyBunting.transform, false);

        // Build 10 physical dark steel catenary cables across the sky
        for (int b = 0; b < 10; b++)
        {
            float xCenter = -44f - (b * 18f);
            float x1 = xCenter + 3f;
            float x2 = xCenter - 5f;
            float z1 = -18f;
            float z2 = 18f;

            Vector3 startPt = new Vector3(x1, 10.8f, z1);
            Vector3 endPt = new Vector3(x2, 10.8f, z2);
            Vector3 midPt = (startPt + endPt) * 0.5f + Vector3.down * 1.1f;

            // Connect using 8 cylindrical cable segments
            int segments = 8;
            Vector3 prev = startPt;
            for (int s = 1; s <= segments; s++)
            {
                float t = s / (float)segments;
                Vector3 curr = Vector3.Lerp(Vector3.Lerp(startPt, midPt, t), Vector3.Lerp(midPt, endPt, t), t);

                var cableSeg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cableSeg.name = $"Cable_{b}_{s}";
                cableSeg.transform.SetParent(cablesGroup.transform, false);
                cableSeg.transform.position = (prev + curr) * 0.5f;
                cableSeg.transform.up = (curr - prev).normalized;
                float segLen = Vector3.Distance(prev, curr);
                cableSeg.transform.localScale = new Vector3(0.025f, segLen * 0.5f, 0.025f);
                cableSeg.GetComponent<Renderer>().sharedMaterial = matCable;

                var col = cableSeg.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);

                prev = curr;
            }
        }
    }

    private static void SpawnShowcaseTaxi(Material matTaxiYellow)
    {
        var existing = GameObject.Find("Showcase_Tunis_Taxi");
        if (existing != null) Undo.DestroyObjectImmediate(existing);

        var taxi = new GameObject("Showcase_Tunis_Taxi");
        taxi.transform.position = new Vector3(-55.0f, 0.16f, 12.8f); // On right eastbound lane
        taxi.transform.rotation = Quaternion.Euler(0f, 270f, 0f);    // Driving West down Avenue Bourguiba

        var bodyMat = matTaxiYellow;
        var glassMat = GetOrCreatePBRMaterial("Mat_Taxi_Glass.mat", null, null, 0.95f, 0.5f, Vector2.one, new Color(0.12f, 0.18f, 0.22f, 0.9f));
        var blackMat = GetOrCreatePBRMaterial("Mat_Taxi_Trim.mat", null, null, 0.35f, 0.8f, Vector2.one, new Color(0.10f, 0.10f, 0.10f));
        var lightMat = GetOrCreatePBRMaterial("Mat_Taxi_Headlights.mat", null, null, 0.95f, 0.1f, Vector2.one, new Color(1.0f, 0.95f, 0.80f));
        var signMat = GetOrCreatePBRMaterial("Mat_Taxi_RoofSign.mat", null, null, 0.50f, 0.1f, Vector2.one, new Color(0.98f, 0.98f, 0.95f));

        // Car Body Lower
        Prim(PrimitiveType.Cube, taxi.transform, "Body_Lower",
            new Vector3(0f, 0.45f, 0f), new Vector3(4.3f, 0.65f, 1.85f), bodyMat);

        // Car Cabin
        Prim(PrimitiveType.Cube, taxi.transform, "Cabin",
            new Vector3(-0.25f, 1.05f, 0f), new Vector3(2.35f, 0.60f, 1.65f), glassMat);

        // Car Roof
        Prim(PrimitiveType.Cube, taxi.transform, "Roof",
            new Vector3(-0.25f, 1.38f, 0f), new Vector3(2.25f, 0.08f, 1.60f), bodyMat);

        // Roof Sign ("TAXI")
        Prim(PrimitiveType.Cube, taxi.transform, "RoofSign",
            new Vector3(-0.25f, 1.55f, 0f), new Vector3(0.55f, 0.24f, 0.32f), signMat);

        // Headlights (Facing West - local +X is forward when rotated 270)
        // Wait, local forward for car: if facing West down avenue, forward is along -X
        Prim(PrimitiveType.Cube, taxi.transform, "Headlight_L",
            new Vector3(2.16f, 0.52f, 0.65f), new Vector3(0.08f, 0.22f, 0.32f), lightMat);
        Prim(PrimitiveType.Cube, taxi.transform, "Headlight_R",
            new Vector3(2.16f, 0.52f, -0.65f), new Vector3(0.08f, 0.22f, 0.32f), lightMat);

        // 4 Wheels
        float[] wx = new float[] { -1.35f, 1.35f };
        float[] wz = new float[] { -0.92f, 0.92f };
        for (int i = 0; i < 2; i++)
        {
            for (int j = 0; j < 2; j++)
            {
                var wheel = Prim(PrimitiveType.Cylinder, taxi.transform, $"Wheel_{i}_{j}",
                    new Vector3(wx[i], 0.34f, wz[j]), new Vector3(0.68f, 0.18f, 0.68f), blackMat,
                    Quaternion.Euler(90f, 0f, 0f));
            }
        }
    }

    private static void UpgradeURPPostProcessing()
    {
        var vol = GameObject.Find("Global Volume");
        if (vol != null)
        {
            var volume = vol.GetComponent<Volume>();
            if (volume != null && volume.profile != null)
            {
                var profile = volume.profile;

                // 1. Color Adjustments
                if (!profile.TryGet<ColorAdjustments>(out var colorAdj))
                {
                    colorAdj = profile.Add<ColorAdjustments>(true);
                }
                colorAdj.active = true;
                colorAdj.contrast.overrideState = true;
                colorAdj.contrast.value = 22f; // Rich contrast
                colorAdj.saturation.overrideState = true;
                colorAdj.saturation.value = 16f; // Vibrant Mediterranean colors
                colorAdj.postExposure.overrideState = true;
                colorAdj.postExposure.value = 0.25f;

                // 2. White Balance (Warm Golden Hour)
                if (!profile.TryGet<WhiteBalance>(out var wb))
                {
                    wb = profile.Add<WhiteBalance>(true);
                }
                wb.active = true;
                wb.temperature.overrideState = true;
                wb.temperature.value = 18f; // Warm golden sunlight
                wb.tint.overrideState = true;
                wb.tint.value = 4f;

                // 3. Bloom
                if (profile.TryGet<Bloom>(out var bloom))
                {
                    bloom.active = true;
                    bloom.threshold.overrideState = true;
                    bloom.threshold.value = 1.05f;
                    bloom.intensity.overrideState = true;
                    bloom.intensity.value = 0.65f;
                    bloom.scatter.overrideState = true;
                    bloom.scatter.value = 0.70f;
                }

                // 4. Tonemapping (ACES)
                if (profile.TryGet<Tonemapping>(out var tone))
                {
                    tone.active = true;
                    tone.mode.overrideState = true;
                    tone.mode.value = TonemappingMode.ACES;
                }

                EditorUtility.SetDirty(profile);
            }
        }

        // Directional Light Shadows
        var sun = RenderSettings.sun;
        if (sun != null)
        {
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.88f;
            sun.shadowBias = 0.02f;
            sun.shadowNormalBias = 0.4f;
            EditorUtility.SetDirty(sun);
        }
    }

    private static GameObject Prim(PrimitiveType type, Transform parent, string name,
                                    Vector3 localPos, Vector3 localScale, Material mat,
                                    Quaternion? localRot = null)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        if (localRot.HasValue) go.transform.localRotation = localRot.Value;
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;

        var col = go.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
        return go;
    }
}
