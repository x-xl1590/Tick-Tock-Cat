using UnityEditor;
using UnityEngine;

namespace TickTockCat.UI.Editor
{
    /// <summary>
    /// Keeps reviewed PNG files under Assets/UI/Art/Curated consistent for uGUI.
    /// Generated/ and ArtSource~ are intentionally not touched.
    /// </summary>
    public sealed class TickTockCatCuratedArtImporter : AssetPostprocessor
    {
        private const string CuratedRoot = "Assets/UI/Art/Curated/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(CuratedRoot, System.StringComparison.Ordinal))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.compressionQuality = 100;
        }

        [MenuItem("Tick Tock Cat/UI/Reimport Curated Art")]
        private static void ReimportCuratedArt()
        {
            AssetDatabase.ImportAsset(
                CuratedRoot.TrimEnd('/'),
                ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            Debug.Log("[Tick Tock Cat UI] Curated art import settings reapplied.");
        }
    }
}
