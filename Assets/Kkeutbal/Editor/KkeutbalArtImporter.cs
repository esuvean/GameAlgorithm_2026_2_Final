using UnityEditor;
using UnityEngine;

namespace Kkeutbal.EditorTools
{
    /// <summary>
    /// 끗발 그림 파일을 불러올 때 자동으로 설정을 맞춥니다.
    /// (스프라이트, 밉맵 끄기, 2의 거듭제곱으로 늘리지 않기, 고화질 압축)
    /// </summary>
    public sealed class KkeutbalArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("Kkeutbal/Resources/Art")) return;

            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
