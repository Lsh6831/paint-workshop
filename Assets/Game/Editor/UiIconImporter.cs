using UnityEditor;

namespace PaintWorkshop.EditorTools
{
    /// <summary>Assets/Game/Art/UI, Art/Items 아래 PNG를 UI 스프라이트로 가져온다.</summary>
    class UiIconImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Game/Art/UI/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 256;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }
}
