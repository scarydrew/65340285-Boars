using UnityEditor;

namespace Incremental.Editor
{
    /// <summary>
    /// Ensures generated soft-alpha VFX textures import with Clamp wrap mode & alpha transparency
    /// so zero edge bleeding or mipmap haloing ever appears on rings, slash arcs, or holy sigils.
    /// </summary>
    public sealed class VfxTextureImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            var ti = assetImporter as TextureImporter;
            if (ti == null) return;

            if (assetPath.Replace('\\', '/').Contains("/Resources/VFX/"))
            {
                ti.textureType = TextureImporterType.Default;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.alphaIsTransparency = true;
                ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
                ti.mipmapEnabled = true;
                ti.maxTextureSize = 512;
            }
            else if (assetPath.Replace('\\', '/').Contains("/Resources/BoarTiers/"))
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.mipmapEnabled = true;
                ti.maxTextureSize = 1024;
            }
        }
    }
}
