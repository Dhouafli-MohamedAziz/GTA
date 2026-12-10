using UnityEditor;
using UnityEngine;

namespace Tunisia.EditorTools.City
{
    /// Import settings for the CC0 texture sets in Assets/ThirdParty/AmbientCG (see LICENSES.md):
    /// *_NormalGL is an OpenGL-convention normal map (Unity's own), *_Color is sRGB albedo. Both tile.
    public sealed class ThirdPartyTextureImport : AssetPostprocessor
    {
        public const string Root = "Assets/ThirdParty/AmbientCG/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;
            var ti = (TextureImporter)assetImporter;
            bool normal = assetPath.EndsWith("_NormalGL.jpg");
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !normal;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 4;
            ti.maxTextureSize = 1024;
            ti.textureCompression = TextureImporterCompression.Compressed;
        }
    }
}
