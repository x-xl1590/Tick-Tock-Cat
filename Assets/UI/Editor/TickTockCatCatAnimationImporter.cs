using System;
using UnityEditor;
using UnityEngine;

namespace TickTockCat.UI.Editor
{
    /// <summary>
    /// 统一猫动画序列帧的导入参数。
    /// 底部中心轴心可以让不同尺寸的动作在切换时保持脚底位置稳定。
    /// </summary>
    public sealed class TickTockCatCatAnimationImporter : AssetPostprocessor
    {
        private const string AnimationRoot =
            "Assets/Game/Art/CatAnimations/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(
                    AnimationRoot,
                    StringComparison.Ordinal))
            {
                return;
            }

            TextureImporter importer =
                (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;

            TextureImporterSettings settings =
                new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment =
                (int)SpriteAlignment.BottomCenter;
            settings.spritePivot = new Vector2(0.5f, 0f);
            importer.SetTextureSettings(settings);

            importer.sRGBTexture = true;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 1024;
            importer.textureCompression =
                TextureImporterCompression.CompressedHQ;
            importer.compressionQuality = 100;
        }

        [MenuItem("Tick Tock Cat/Art/Reimport Cat Animations")]
        private static void ReimportCatAnimations()
        {
            AssetDatabase.ImportAsset(
                AnimationRoot.TrimEnd('/'),
                ImportAssetOptions.ImportRecursive |
                ImportAssetOptions.ForceUpdate);
            Debug.Log("猫动画序列帧导入设置已重新应用。");
        }
    }
}
