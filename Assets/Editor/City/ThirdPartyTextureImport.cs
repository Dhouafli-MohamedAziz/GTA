using UnityEditor;
using UnityEngine;

namespace Tunisia.EditorTools.City
{
    /// Import settings for the CC0 assets in Assets/ThirdParty (see LICENSES.md):
    /// - AmbientCG texture sets: *_NormalGL is an OpenGL-convention normal map (Unity's own), *_Color is sRGB albedo. Both tile.
    /// - PolyHaven models: *_nor_gl_* normal maps, *_diff_* albedo; the FBX keeps only its meshes (materials are
    ///   built by PolyHavenProps), no animation, cameras or lights.
    public sealed class ThirdPartyTextureImport : AssetPostprocessor
    {
        public const string Root = "Assets/ThirdParty/AmbientCG/";
        public const string PolyHavenRoot = "Assets/ThirdParty/PolyHaven/";

        void OnPreprocessTexture()
        {
            bool ambient = assetPath.StartsWith(Root), poly = assetPath.StartsWith(PolyHavenRoot);
            if (!ambient && !poly) return;
            var ti = (TextureImporter)assetImporter;
            bool normal = ambient ? assetPath.EndsWith("_NormalGL.jpg") : assetPath.Contains("_nor_gl_");
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !normal;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 4;
            ti.maxTextureSize = poly ? 512 : 1024;   // props are small on screen
            ti.textureCompression = TextureImporterCompression.Compressed;
        }

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(PolyHavenRoot)) return;
            var mi = (ModelImporter)assetImporter;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.importCameras = false;
            mi.importLights = false;
            mi.isReadable = false;
            mi.useFileScale = true;
            mi.globalScale = 1f;
        }
    }
}
