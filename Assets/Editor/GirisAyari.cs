#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// 1) Assets/Resources/Giris klasörüne atılan görselleri otomatik "Sprite" yapar.
// 2) Sayfa_Giris sahnesi Build Settings listesinde yoksa en başa ekler
//    (oyun APK/EXE olarak açılınca ilk bu sayfa gelir).
public class GirisResimAyari : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').Contains("/Resources/Giris/")) return;

        TextureImporter ti = assetImporter as TextureImporter;
        if (ti == null) return;

        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 100f;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.filterMode = FilterMode.Bilinear;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.maxTextureSize = 2048;

        TextureImporterSettings ayar = new TextureImporterSettings();
        ti.ReadTextureSettings(ayar);
        ayar.spriteMeshType = SpriteMeshType.FullRect;
        ti.SetTextureSettings(ayar);
    }
}

[InitializeOnLoad]
public static class GirisSahnesiniEkle
{
    private const string SahneYolu = "Assets/Scenes/Sayfa_Giris.unity";

    static GirisSahnesiniEkle()
    {
        EditorApplication.delayCall += Ekle;
    }

    private static void Ekle()
    {
        if (!File.Exists(SahneYolu)) return;

        EditorBuildSettingsScene[] mevcut = EditorBuildSettings.scenes;
        for (int i = 0; i < mevcut.Length; i++)
        {
            // Zaten listede: senin sıralamana dokunma
            if (mevcut[i].path == SahneYolu) return;
        }

        List<EditorBuildSettingsScene> liste = new List<EditorBuildSettingsScene>();
        liste.Add(new EditorBuildSettingsScene(SahneYolu, true));
        for (int i = 0; i < mevcut.Length; i++) liste.Add(mevcut[i]);
        EditorBuildSettings.scenes = liste.ToArray();

        Debug.Log("Sayfa_Giris sahnesi Build Settings listesinin en başına eklendi.");
    }
}
#endif
