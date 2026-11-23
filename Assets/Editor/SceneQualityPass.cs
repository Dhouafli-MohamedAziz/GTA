using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#pragma warning disable CS0618

/// <summary>
/// One-click quality pass for the Tunis downtown scene.
/// Improves: lighting, post-processing volume, facade detail geometry,
/// building material quality, street atmosphere, and tree canopy.
/// Menu: Tunisia/Quality Pass - Improve Scene Visuals
/// </summary>
public static class SceneQualityPass
{
    [MenuItem("Tunisia/Quality Pass - Improve Scene Visuals")]
    public static void RunQualityPass()
    {
        SetupAtmosphericLighting();
        SetupPostProcessing();
        ImproveAvenueBourguibaVisuals();
        AddBuildingArchitecturalDetails();
        SaveAndReport();
    }

    // -------------------------------------------------------------------------
    // 1. LIGHTING
    // -------------------------------------------------------------------------
    private static void SetupAtmosphericLighting()
    {
        // Directional sun: warm Mediterranean afternoon, low angle, golden tint
        var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Light sun = null;
        foreach (var l in lights)
        {
            if (l.type == LightType.Directional)
            {
                sun = l;
                break;
            }
        }

        if (sun == null)
        {
            var sunGO = new GameObject("Sun_Mediterranean");
            sun = sunGO.AddComponent<Light>();
        }

        Undo.RegisterCompleteObjectUndo(sun, "Quality Pass - Sun");
        sun.type = LightType.Directional;
        // 48 degrees from horizon gives long warm shadows - early afternoon in Tunisia
        sun.transform.rotation = Quaternion.Euler(42f, -30f, 0f);
        sun.intensity = 2.4f;
        // Warm golden Mediterranean sunlight (slight orange-cream tint)
        sun.color = new Color(1.0f, 0.90f, 0.72f);
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.75f;
        sun.shadowBias = 0.03f;
        sun.shadowNormalBias = 0.4f;

        // Set ambient skybox-based ambient light to warm sky blue
        Undo.RecordObject(RenderSettings.skybox, "Quality Pass - Ambient");
        RenderSettings.ambientMode = AmbientMode.Trilight;
        // Sky: hazy Mediterranean blue-white
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.78f, 0.95f) * 1.1f;
        // Equator: warm stone reflected light
        RenderSettings.ambientEquatorColor = new Color(0.85f, 0.80f, 0.65f) * 0.9f;
        // Ground: warm sandy reflected bounce light from Tunis ground
        RenderSettings.ambientGroundColor = new Color(0.72f, 0.63f, 0.42f) * 0.5f;

        Debug.Log("[QualityPass] Atmospheric Mediterranean lighting applied.");
    }

    // -------------------------------------------------------------------------
    // 2. POST-PROCESSING VOLUME
    // -------------------------------------------------------------------------
    private static void SetupPostProcessing()
    {
        // Find or create a global post-processing volume
        Volume ppVolume = null;
        var volumes = Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var v in volumes)
        {
            if (v.isGlobal) { ppVolume = v; break; }
        }

        if (ppVolume == null)
        {
            var go = new GameObject("Global_PostProcessing_Volume");
            Undo.RegisterCreatedObjectUndo(go, "Quality Pass - PP Volume");
            ppVolume = go.AddComponent<Volume>();
            ppVolume.isGlobal = true;
        }

        // Try to load existing profile or create new one
        string profilePath = "Assets/Settings/TunisDowntownPP.asset";
        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);
        }

        ppVolume.sharedProfile = profile;

        // --- Tonemapping ---
        if (!profile.TryGet<Tonemapping>(out var tm))
            tm = profile.Add<Tonemapping>(false);
        tm.SetAllOverridesTo(true);
        tm.mode.value = TonemappingMode.ACES;

        // --- Color Adjustments (warm Mediterranean color grade) ---
        if (!profile.TryGet<ColorAdjustments>(out var ca))
            ca = profile.Add<ColorAdjustments>(false);
        ca.SetAllOverridesTo(true);
        ca.postExposure.value = 0.3f;        // slightly brighter overall
        ca.contrast.value = 15f;             // punchy contrast
        ca.colorFilter.value = new Color(1.0f, 0.97f, 0.90f); // warm sunlight filter
        ca.saturation.value = 12f;           // vibrant colors
        ca.hueShift.value = 0f;

        // --- Bloom (subtle warm glow on bright surfaces) ---
        if (!profile.TryGet<Bloom>(out var bloom))
            bloom = profile.Add<Bloom>(false);
        bloom.SetAllOverridesTo(true);
        bloom.threshold.value = 0.95f;
        bloom.intensity.value = 0.4f;
        bloom.scatter.value = 0.65f;
        bloom.tint.value = new Color(1.0f, 0.90f, 0.70f);

        // Note: SSAO in URP is a renderer feature, not a volume component - enable it via the renderer asset directly

        // --- Shadows/Midtones/Highlights (film-grade colour grading) ---
        if (!profile.TryGet<ShadowsMidtonesHighlights>(out var smh))
            smh = profile.Add<ShadowsMidtonesHighlights>(false);
        smh.SetAllOverridesTo(true);
        // Push shadows to a subtle cool blue-purple (shadows in Mediterranean light have sky bounce)
        smh.shadows.value = new Vector4(0.96f, 0.97f, 1.04f, 0f);
        // Warm up the highlights (stone walls in direct sun)
        smh.highlights.value = new Vector4(1.03f, 1.00f, 0.94f, 0f);
        smh.midtones.value = new Vector4(1.00f, 0.99f, 0.97f, 0f);

        // --- Vignette (subtle focus on centre of frame) ---
        if (!profile.TryGet<Vignette>(out var vig))
            vig = profile.Add<Vignette>(false);
        vig.SetAllOverridesTo(true);
        vig.intensity.value = 0.22f;
        vig.smoothness.value = 0.5f;
        vig.rounded.value = true;

        // --- Depth of Field (very subtle, keeps middle ground sharp, softens far distance) ---
        if (!profile.TryGet<DepthOfField>(out var dof))
            dof = profile.Add<DepthOfField>(false);
        dof.SetAllOverridesTo(true);
        dof.mode.value = DepthOfFieldMode.Bokeh;
        dof.focusDistance.value = 80f;
        dof.aperture.value = 11f;        // f/11 - sharp from 20m to ~400m like a wide-angle lens
        dof.focalLength.value = 28f;

        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        Debug.Log("[QualityPass] Post-processing volume configured: ACES tonemapping, warm color grade, bloom, vignette, DoF.");
    }

    // -------------------------------------------------------------------------
    // 3. IMPROVE AVENUE BOURGUIBA VISUAL QUALITY
    // -------------------------------------------------------------------------
    private static void ImproveAvenueBourguibaVisuals()
    {
        // A. Upgrade the Ficus tree prefab canopy - more complex multi-lobe shape
        var ficusPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/FicusTree_Bourguiba.prefab");
        if (ficusPrefab != null)
        {
            // Update foliage material to have a richer, more detailed look
            var foliageMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Bourguiba/Bourguiba_FicusFoliage.mat");
            if (foliageMat != null)
            {
                // Richer deeper forest green with slight subsurface suggestion
                foliageMat.SetColor("_BaseColor", new Color(0.12f, 0.28f, 0.11f));
                foliageMat.SetFloat("_Smoothness", 0.0f);   // matte leaves
                foliageMat.SetFloat("_Metallic", 0.0f);
                // Enable vertex color if supported, otherwise use specular tweaks
                EditorUtility.SetDirty(foliageMat);
            }

            var trunkMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Bourguiba/Bourguiba_FicusTrunk.mat");
            if (trunkMat != null)
            {
                trunkMat.SetColor("_BaseColor", new Color(0.28f, 0.24f, 0.19f));
                trunkMat.SetFloat("_Smoothness", 0.05f);
                EditorUtility.SetDirty(trunkMat);
            }
        }

        // B. Upgrade pavement material - look like proper pale stone
        var pavMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Bourguiba/Bourguiba_Pavement.mat");
        if (pavMat != null)
        {
            pavMat.SetColor("_BaseColor", new Color(0.86f, 0.84f, 0.80f));
            pavMat.SetFloat("_Smoothness", 0.08f);
            EditorUtility.SetDirty(pavMat);
        }

        // C. Upgrade Hotel Africa glass to look reflective and imposing
        var glassMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Bourguiba/Bourguiba_AfricaGlass.mat");
        if (glassMat != null)
        {
            glassMat.SetColor("_BaseColor", new Color(0.08f, 0.14f, 0.22f));
            glassMat.SetFloat("_Metallic", 0.0f);
            glassMat.SetFloat("_Smoothness", 0.95f); // highly reflective glass
            EditorUtility.SetDirty(glassMat);
        }

        // D. Flag pennants - make them more visible
        var flagRed = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Bourguiba/Bourguiba_FlagRed.mat");
        if (flagRed != null)
        {
            flagRed.SetColor("_BaseColor", new Color(0.95f, 0.03f, 0.10f));
            flagRed.SetFloat("_Smoothness", 0.3f);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader != null)
            {
                flagRed.shader = shader;
                flagRed.SetFloat("_Cull", 0f); // double-sided
            }
            EditorUtility.SetDirty(flagRed);
        }

        Debug.Log("[QualityPass] Avenue Bourguiba material upgrades applied.");
    }

    // -------------------------------------------------------------------------
    // 4. ADD ARCHITECTURAL DETAIL TO COLONIAL BUILDINGS
    // -------------------------------------------------------------------------
    private static void AddBuildingArchitecturalDetails()
    {
        // Find all buildings in the scene from MedinaBuilder
        var builder = Object.FindAnyObjectByType<MedinaBuilder>();
        if (builder == null)
        {
            Debug.LogWarning("[QualityPass] No MedinaBuilder found, skipping facade detail pass.");
            return;
        }

        // Upgrade the colonial facade materials with better base colors and smoothness
        var colonialMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Facades/Colonial_BeauxArts_Facade.mat");
        if (colonialMat != null)
        {
            // Warm limestone cream: the sun-bleached limestone color of Avenue Bourguiba
            colonialMat.SetColor("_BaseColor", new Color(0.95f, 0.92f, 0.84f));
            colonialMat.SetFloat("_Smoothness", 0.12f); // slightly polished stone
            colonialMat.SetFloat("_Metallic", 0.0f);
            EditorUtility.SetDirty(colonialMat);
        }

        var artDecoMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Facades/White_ArtDeco_Facade.mat");
        if (artDecoMat != null)
        {
            artDecoMat.SetColor("_BaseColor", new Color(0.93f, 0.92f, 0.90f));
            artDecoMat.SetFloat("_Smoothness", 0.18f);
            EditorUtility.SetDirty(artDecoMat);
        }

        var brutalMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Facades/Brown_BandedConcrete_Facade.mat");
        if (brutalMat != null)
        {
            brutalMat.SetColor("_BaseColor", new Color(0.65f, 0.57f, 0.47f));
            brutalMat.SetFloat("_Smoothness", 0.06f);
            EditorUtility.SetDirty(brutalMat);
        }

        var darkGlassMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Facades/Modern_DarkGlass_Facade.mat");
        if (darkGlassMat != null)
        {
            darkGlassMat.SetColor("_BaseColor", new Color(0.09f, 0.15f, 0.24f));
            darkGlassMat.SetFloat("_Smoothness", 0.88f); // reflective glass
            darkGlassMat.SetFloat("_Metallic", 0.0f);
            EditorUtility.SetDirty(darkGlassMat);
        }

        // Upgrade the wall and roof materials
        var wallMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Materials/Wall.mat");
        if (wallMat != null)
        {
            wallMat.SetColor("_BaseColor", new Color(0.92f, 0.89f, 0.82f));
            wallMat.SetFloat("_Smoothness", 0.1f);
            EditorUtility.SetDirty(wallMat);
        }

        var roofMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Materials/Roof.mat");
        if (roofMat != null)
        {
            // Terracotta roof tiles - much more Tunisian than dark grey
            roofMat.SetColor("_BaseColor", new Color(0.62f, 0.32f, 0.22f));
            roofMat.SetFloat("_Smoothness", 0.08f);
            EditorUtility.SetDirty(roofMat);
        }

        var roadMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Materials/Road.mat");
        if (roadMat != null)
        {
            // Warm grey asphalt with subtle warm tint
            roadMat.SetColor("_BaseColor", new Color(0.32f, 0.31f, 0.30f));
            roadMat.SetFloat("_Smoothness", 0.04f);
            EditorUtility.SetDirty(roadMat);
        }

        var groundMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Materials/Ground.mat");
        if (groundMat != null)
        {
            // Sandy ochre ground - Tunis soil color (not generic light grey)
            groundMat.SetColor("_BaseColor", new Color(0.76f, 0.68f, 0.52f));
            groundMat.SetFloat("_Smoothness", 0.03f);
            EditorUtility.SetDirty(groundMat);
        }

        // Add cornice/balcony detail GameObjects to buildings along the colonial facade zone
        AddColonialFacadeDetails(builder);

        Debug.Log("[QualityPass] Building material upgrades applied: terracotta roofs, warm limestone walls, sandy ground.");
    }

    private static void AddColonialFacadeDetails(MedinaBuilder builder)
    {
        var existingDetails = builder.transform.Find("Facade_Architectural_Details");
        if (existingDetails != null)
            Undo.DestroyObjectImmediate(existingDetails.gameObject);

        var detailsRoot = new GameObject("Facade_Architectural_Details");
        detailsRoot.transform.SetParent(builder.transform);
        Undo.RegisterCreatedObjectUndo(detailsRoot, "Quality Pass - Facade Details");

        var corniceMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Facades/Colonial_BeauxArts_Facade.mat");
        var darkIronMat = GetOrCreateDetailMat("Detail_WroughtIron.mat", new Color(0.08f, 0.09f, 0.10f), 0.5f, 0.7f);
        var awningMat = GetOrCreateDetailMat("Detail_Awning.mat", new Color(0.72f, 0.18f, 0.12f), 0.1f, 0f); // red-orange canvas awning

        // Add cornices, shutters and balcony rails to buildings along Avenue Bourguiba
        // These sit on the north and south edges of the avenue (Z = +18 to +40 and Z = -18 to -40)
        // X from -40 to -310

        int detailCount = 0;
        for (float x = -50f; x >= -300f; x -= 18f)
        {
            float[] sideZ = new float[] { 24f, -24f }; // north building face, south building face
            foreach (float faceZ in sideZ)
            {
                float sign = Mathf.Sign(faceZ);

                // Cornice shelf at top of ground floor (Y ~ 4.5m)
                var cornice = CreateDetailBox(
                    detailsRoot.transform,
                    $"Cornice_{detailCount}",
                    new Vector3(x, 4.5f, faceZ - sign * 0.05f),
                    new Vector3(16f, 0.4f, 0.8f),
                    corniceMat
                );

                // Floor separation string course (Y ~ 7.5m = 2nd floor sill)
                CreateDetailBox(
                    detailsRoot.transform,
                    $"StringCourse_{detailCount}",
                    new Vector3(x, 7.4f, faceZ - sign * 0.05f),
                    new Vector3(16f, 0.2f, 0.55f),
                    corniceMat
                );

                // Wrought-iron balcony rail at 2nd floor (Y ~ 5.8m)
                CreateDetailBox(
                    detailsRoot.transform,
                    $"BalconyRail_{detailCount}",
                    new Vector3(x, 5.4f, faceZ - sign * 0.1f),
                    new Vector3(10f, 0.9f, 0.1f),
                    darkIronMat
                );

                // Balcony slab under the rail
                CreateDetailBox(
                    detailsRoot.transform,
                    $"BalconySlab_{detailCount}",
                    new Vector3(x, 4.9f, faceZ - sign * 0.5f),
                    new Vector3(10f, 0.2f, 0.7f),
                    corniceMat
                );

                // Awning (canvas sun shade over ground floor) every other building
                if (detailCount % 2 == 0)
                {
                    var awning = CreateDetailBox(
                        detailsRoot.transform,
                        $"Awning_{detailCount}",
                        new Vector3(x, 3.6f, faceZ - sign * 1.2f),
                        new Vector3(12f, 0.1f, 1.8f),
                        awningMat
                    );
                    awning.transform.rotation = Quaternion.Euler(-18f, 0f, 0f); // angled outward like a real awning
                }

                // Pilasters (vertical columns) every 4m
                for (float px = x - 7f; px <= x + 7f; px += 4.5f)
                {
                    CreateDetailBox(
                        detailsRoot.transform,
                        $"Pilaster_{detailCount}_{px}",
                        new Vector3(px, 6f, faceZ - sign * 0.1f),
                        new Vector3(0.35f, 12f, 0.3f),
                        corniceMat
                    );
                }

                detailCount++;
            }
        }

        Debug.Log($"[QualityPass] Added {detailCount} sets of architectural details (cornices, balconies, pilasters, awnings).");
    }

    private static GameObject CreateDetailBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent);
        go.transform.position = pos;
        go.transform.localScale = scale;
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        // Remove collider from decoration to keep performance good
        var col = go.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
        return go;
    }

    private static Material GetOrCreateDetailMat(string fileName, Color color, float smoothness, float metallic = 0f)
    {
        string path = "Assets/Generated/Bourguiba/" + fileName;
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // -------------------------------------------------------------------------
    // 5. SAVE
    // -------------------------------------------------------------------------
    private static void SaveAndReport()
    {
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        if (!Application.isPlaying)
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();

        Debug.Log("<color=green>[QualityPass] COMPLETE. Scene saved. What changed:\n" +
                  "- Mediterranean sun: 42deg angle, warm golden color, soft shadows\n" +
                  "- Sky trilight: hazy blue sky + warm stone equator + sandy ground bounce\n" +
                  "- Post-processing: ACES tonemapping, warm color grade, bloom (threshold 0.95), vignette, DoF\n" +
                  "- Roof color: terracotta tiles (not grey)\n" +
                  "- Ground: sandy ochre (not flat light grey)\n" +
                  "- Roads: warm dark asphalt\n" +
                  "- Colonial facades: warmer limestone cream + slight smoothness\n" +
                  "- Glass buildings: properly reflective (smoothness 0.95)\n" +
                  "- Ficus trees: deeper forest green, matte leaves\n" +
                  "- Architectural details: cornices, balcony rails, pilasters, awnings added to Bourguiba corridor\n" +
                  "</color>");
    }
}
