using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class CityLightingBuilder
{
    const string LightingFolder = "Assets/Generated/Lighting";
    const string SkyboxPath = LightingFolder + "/Tunis_Day_Skybox.mat";

    [MenuItem("Tunisia/Apply Tunis Day Lighting", false, 6)]
    public static void ApplyTunisDayLighting()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("[CityLightingBuilder] Stop Play mode before changing scene lighting.");
            return;
        }

        EnsureLightingFolder();

        var sun = FindOrCreateSun();
        ConfigureSun(sun);

        var skybox = GetOrCreateSkybox();
        if (skybox == null)
            return;

        RenderSettings.sun = sun;
        RenderSettings.skybox = skybox;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = 1f;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.72f, 0.78f, 0.82f);
        RenderSettings.fogStartDistance = 180f;
        RenderSettings.fogEndDistance = 500f;

        DynamicGI.UpdateEnvironment();
        EditorUtility.SetDirty(sun);
        EditorUtility.SetDirty(skybox);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();

        Debug.Log("[CityLightingBuilder] Applied Tunis day sky, warm sun, soft shadows, and light distance fog. Review the Scene and Game views, then save the scene.");
    }

    [MenuItem("Tunisia/Validate M1 Step 1.9 Lighting", false, 7)]
    public static void ValidateLighting()
    {
        var sun = RenderSettings.sun;
        bool valid = true;

        valid &= Check(RenderSettings.skybox != null, "A skybox material is assigned.");
        valid &= Check(sun != null && sun.type == LightType.Directional, "A directional sun is assigned.");
        valid &= Check(sun != null && sun.shadows == LightShadows.Soft, "The sun uses soft shadows.");
        valid &= Check(sun != null && sun.color.r > sun.color.b, "The sun has a warm color.");
        valid &= Check(RenderSettings.fog, "Fog is enabled.");
        valid &= Check(RenderSettings.fogMode == FogMode.Linear, "Fog uses linear distance mode.");
        valid &= Check(RenderSettings.fogStartDistance >= 100f, "Fog starts beyond the nearby street.");
        valid &= Check(RenderSettings.fogEndDistance > RenderSettings.fogStartDistance,
            "Fog end distance is greater than its start distance.");

        if (valid)
            Debug.Log("[CityLightingBuilder] M1 step 1.9 lighting validation passed.");
        else
            Debug.LogError("[CityLightingBuilder] M1 step 1.9 lighting validation failed. See warnings above.");
    }

    static Light FindOrCreateSun()
    {
        if (RenderSettings.sun != null && RenderSettings.sun.type == LightType.Directional)
            return RenderSettings.sun;

        foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
        {
            if (light.type == LightType.Directional)
                return light;
        }

        var sunObject = new GameObject("Directional Light");
        Undo.RegisterCreatedObjectUndo(sunObject, "Create Tunis sun");
        return sunObject.AddComponent<Light>();
    }

    static void ConfigureSun(Light sun)
    {
        Undo.RecordObjects(new Object[] { sun, sun.transform }, "Configure Tunis day lighting");
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.88f, 0.72f);
        sun.intensity = 1.25f;
        sun.useColorTemperature = false;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.8f;
        sun.shadowBias = 0.04f;
        sun.shadowNormalBias = 0.4f;
        sun.transform.rotation = Quaternion.Euler(42f, -30f, 0f);
    }

    static Material GetOrCreateSkybox()
    {
        var shader = Shader.Find("Skybox/Procedural");
        if (shader == null)
        {
            Debug.LogError("[CityLightingBuilder] Unity's Skybox/Procedural shader was not found.");
            return null;
        }

        var material = AssetDatabase.LoadAssetAtPath<Material>(SkyboxPath);
        if (material == null)
        {
            material = new Material(shader) { name = "Tunis_Day_Skybox" };
            AssetDatabase.CreateAsset(material, SkyboxPath);
        }

        material.shader = shader;
        SetFloat(material, "_SunDisk", 2f);
        SetFloat(material, "_SunSize", 0.04f);
        SetFloat(material, "_SunSizeConvergence", 5f);
        SetFloat(material, "_AtmosphereThickness", 1f);
        SetColor(material, "_SkyTint", new Color(0.45f, 0.62f, 0.82f));
        SetColor(material, "_GroundColor", new Color(0.38f, 0.34f, 0.30f));
        SetFloat(material, "_Exposure", 1.1f);
        return material;
    }

    static void EnsureLightingFolder()
    {
        if (!AssetDatabase.IsValidFolder(LightingFolder))
            AssetDatabase.CreateFolder("Assets/Generated", "Lighting");
    }

    static void SetFloat(Material material, string property, float value)
    {
        if (material.HasProperty(property))
            material.SetFloat(property, value);
    }

    static void SetColor(Material material, string property, Color value)
    {
        if (material.HasProperty(property))
            material.SetColor(property, value);
    }

    static bool Check(bool condition, string description)
    {
        if (!condition)
            Debug.LogWarning($"[CityLightingBuilder] FAIL: {description}");
        return condition;
    }
}
