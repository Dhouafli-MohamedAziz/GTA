using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CityGroundBuilder
{
    const string MaterialFolder = "Assets/Generated/Materials";
    const string AsphaltAlbedoPath = "Assets/Generated/Facades/Road_Asphalt_Albedo.png";
    const string AsphaltNormalPath = "Assets/Generated/Facades/Road_Asphalt_Normal.png";
    const string PavementAlbedoPath = "Assets/Generated/Facades/Pavement_Stone_Albedo.png";
    const string PavementNormalPath = "Assets/Generated/Facades/Pavement_Stone_Normal.png";

    [MenuItem("Tunisia/Build City Ground Surfaces", false, 4)]
    public static void BuildCityGroundSurfaces()
    {
        var builder = Object.FindAnyObjectByType<MedinaBuilder>();
        if (builder == null)
        {
            Debug.LogError("[CityGroundBuilder] No MedinaBuilder found in the active scene.");
            return;
        }

        var asphalt = GetOrCreateMaterial(
            "Mat_Road.mat", AsphaltAlbedoPath, AsphaltNormalPath, new Vector2(1f, 1f), 0.08f);
        var pavement = GetOrCreateMaterial(
            "Mat_Pavement.mat", PavementAlbedoPath, PavementNormalPath, new Vector2(1f, 1f), 0.12f);
        var ground = GetOrCreateMaterial(
            "Mat_Ground.mat", PavementAlbedoPath, PavementNormalPath, new Vector2(128f, 128f), 0.12f);

        if (asphalt == null || pavement == null || ground == null)
        {
            Debug.LogError("[CityGroundBuilder] Required offline surface textures are missing.");
            return;
        }

        Undo.RecordObject(builder, "Assign city ground surface materials");
        builder.roadMaterial = asphalt;
        builder.pavementMaterial = pavement;
        builder.groundMaterial = ground;
        builder.Build();

        ClockTowerBuilder.BuildClockTower();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        Debug.Log("[CityGroundBuilder] Applied asphalt roads, pedestrian pavement, and fountain stone.");
    }

    static Material GetOrCreateMaterial(
        string fileName,
        string albedoPath,
        string normalPath,
        Vector2 tiling,
        float smoothness)
    {
        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
        if (albedo == null || normal == null) return null;

        string materialPath = $"{MaterialFolder}/{fileName}";
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(shader) { name = fileName.Replace(".mat", string.Empty) };
            AssetDatabase.CreateAsset(material, materialPath);
        }

        material.shader = shader;
        material.SetColor("_BaseColor", Color.white);
        material.SetTexture("_BaseMap", albedo);
        material.SetTextureScale("_BaseMap", tiling);
        material.SetTexture("_BumpMap", normal);
        material.SetTextureScale("_BumpMap", tiling);
        material.SetFloat("_BumpScale", 1f);
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Smoothness", smoothness);
        material.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(material);
        return material;
    }
}
