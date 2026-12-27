#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Assets/Resources/Kiyafetler klasörüne atılan her PNG'yi oyunun boyama sistemi için doğru ayarlara getirir:
// Sprite (Single), Read/Write açık, sıkıştırmasız. Elle ayar yapmana gerek kalmaz.
public class KiyafetResimAyari : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Resources/Kiyafetler/")) return;

        TextureImporter ti = assetImporter as TextureImporter;
        if (ti == null) return;

        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.isReadable = true;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.maxTextureSize = 4096;
        ti.spritePixelsPerUnit = 100f;

        TextureImporterSettings ayar = new TextureImporterSettings();
        ti.ReadTextureSettings(ayar);
        ayar.spriteMeshType = SpriteMeshType.FullRect;
        ayar.spriteAlignment = (int)SpriteAlignment.Center;
        ti.SetTextureSettings(ayar);
    }
}
#endif
