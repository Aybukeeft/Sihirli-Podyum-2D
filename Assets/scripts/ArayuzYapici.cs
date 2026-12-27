using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Hediyeler ve Etkinlikler pencerelerinin ortak yardımcısı.
//
// Senin süslü görsellerini (pencere çerçevesi, başlık levhası, düğmeler, kartlar) Resources/UI_Hazir
// klasöründen okur. Klasörde görsel yoksa düz renkli kutular çizer, oyun yine çalışır.
//
// Görselleri değiştirmek istersen Assets/Resources/UI_Hazir içindeki aynı adlı dosyanın üstüne yaz:
//   ui_pencere, ui_baslik, ui_kapat, ui_satir, ui_buton_acik, ui_buton_koyu, ui_kart_koyu, ui_kart_acik

public class PencereGorunumu
{
    public GameObject kok;            // Karartılmış zemin (açılıp kapanan kısım)
    public RectTransform pencere;     // Süslü pencerenin kendisi
    public Button kapat;              // Sağ üstteki X
    public TextMeshProUGUI baslik;    // Levhanın üstündeki yazı
}

public static class ArayuzYapici
{
    public static readonly Color Krem = new Color(0.98f, 0.92f, 0.87f, 1f);
    public static readonly Color Bordo = new Color(0.24f, 0.10f, 0.16f, 1f);
    public static readonly Color AltinRengi = new Color(0.97f, 0.83f, 0.47f, 1f);

    private static readonly Dictionary<string, Sprite> gorselOnbellegi = new Dictionary<string, Sprite>();
    private static Sprite daireSprite;
    private static Sprite yildizSprite;
    private static TMP_FontAsset varsayilanFont;

    // --- GÖRSELLER ---

    // Assets/Resources/UI_Hazir/<ad> görselini getirir (yoksa null)
    public static Sprite Gorsel(string ad)
    {
        if (string.IsNullOrEmpty(ad)) return null;

        Sprite s;
        if (gorselOnbellegi.TryGetValue(ad, out s) && s != null) return s;

        s = Resources.Load<Sprite>("UI_Hazir/" + ad);
        if (s != null) gorselOnbellegi[ad] = s;
        return s;
    }

    // Image'a görseli uygular. Kenarlı görselse 9 parçaya bölüp gerer (köşe süsleri bozulmaz).
    // kenar: köşe süsünün ekranda kaç birim kalınlıkta görüneceği
    public static void GorselUygula(Image im, string gorselAdi, Color yedekRenk, float kenar)
    {
        Sprite s = Gorsel(gorselAdi);
        if (s == null)
        {
            im.sprite = null;
            im.type = Image.Type.Simple;
            im.color = yedekRenk;
            return;
        }

        im.sprite = s;
        im.color = Color.white;

        if (s.border.x > 0f && kenar > 0f)
        {
            im.type = Image.Type.Sliced;
            im.pixelsPerUnitMultiplier = Mathf.Max(0.1f, s.border.x / kenar);
        }
        else
        {
            im.type = Image.Type.Simple;
            im.preserveAspect = true;
        }
    }

    // --- YERLEŞİM ---
    public static void Doldur(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }

    // Boş bir kutu (merkeze bağlı)
    public static RectTransform Kutu(Transform ebeveyn, string ad, Vector2 konum, Vector2 olcu)
    {
        GameObject go = new GameObject(ad, typeof(RectTransform));
        go.transform.SetParent(ebeveyn, false);

        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = konum;
        r.sizeDelta = olcu;
        return r;
    }

    public static Image Resim(Transform ebeveyn, string ad, string gorselAdi, Color yedekRenk, Vector2 konum, Vector2 olcu, float kenar)
    {
        RectTransform r = Kutu(ebeveyn, ad, konum, olcu);
        Image im = r.gameObject.AddComponent<Image>();
        GorselUygula(im, gorselAdi, yedekRenk, kenar);
        return im;
    }

    public static TextMeshProUGUI Yazi(Transform ebeveyn, string ad, string metin, float boyut, Color renk, Vector2 konum, Vector2 olcu, TextAlignmentOptions hiza)
    {
        RectTransform r = Kutu(ebeveyn, ad, konum, olcu);

        TextMeshProUGUI t = r.gameObject.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset f = FontBul();
        if (f != null) t.font = f;
        t.fontSize = boyut;
        t.enableAutoSizing = true;           // Uzun yazı kutuya sığsın diye küçülür
        t.fontSizeMax = boyut;
        t.fontSizeMin = Mathf.Max(8f, boyut * 0.4f);
        t.alignment = hiza;
        t.color = renk;
        t.raycastTarget = false;
        t.text = metin;
        return t;
    }

    public static Button Buton(Transform ebeveyn, string ad, string yazi, bool koyu, Vector2 konum, Vector2 olcu, float yaziBoyutu)
    {
        Color yedek = koyu ? new Color(0.36f, 0.14f, 0.23f, 1f) : new Color(0.86f, 0.64f, 0.52f, 1f);
        Image im = Resim(ebeveyn, ad, koyu ? "ui_buton_koyu" : "ui_buton_acik", yedek, konum, olcu, Mathf.Min(olcu.y * 0.3f, 24f));

        Button b = im.gameObject.AddComponent<Button>();
        b.targetGraphic = im;
        ColorBlock c = b.colors;
        c.highlightedColor = new Color(1f, 0.96f, 0.92f, 1f);
        c.pressedColor = new Color(0.78f, 0.72f, 0.70f, 1f);
        c.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.85f);
        b.colors = c;

        TextMeshProUGUI t = Yazi(im.transform, "Yazi", yazi, yaziBoyutu, koyu ? Krem : Bordo, Vector2.zero, olcu, TextAlignmentOptions.Center);
        t.fontStyle = FontStyles.Bold;
        RectTransform tr = t.rectTransform;
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(10f, 4f);
        tr.offsetMax = new Vector2(-10f, -4f);
        return b;
    }

    // Karartılmış zemin + süslü pencere + başlık levhası + kapat düğmesi
    public static PencereGorunumu PencereYap(Transform ebeveyn, string kokAdi, string baslik, Vector2 olcu)
    {
        PencereGorunumu s = new PencereGorunumu();

        GameObject kok = new GameObject(kokAdi, typeof(RectTransform), typeof(Image));
        kok.transform.SetParent(ebeveyn, false);
        Doldur(kok.GetComponent<RectTransform>());
        kok.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f); // Arkadaki butonlara tıklanmasın
        s.kok = kok;

        Image pencere = Resim(kok.transform, "Pencere", "ui_pencere", new Color(0.30f, 0.13f, 0.19f, 0.98f), Vector2.zero, olcu, 66f);
        s.pencere = pencere.rectTransform;

        Color levhaYedek = new Color(0.86f, 0.64f, 0.55f, 1f);
        Image levha = Resim(pencere.transform, "BaslikLevhasi", "ui_baslik", levhaYedek, new Vector2(0f, olcu.y * 0.5f - 36f), new Vector2(500f, 153f), 0f);
        s.baslik = Yazi(levha.transform, "Baslik", baslik, 44f, Bordo, new Vector2(0f, -10f), new Vector2(380f, 70f), TextAlignmentOptions.Center);
        s.baslik.fontStyle = FontStyles.Bold;
        levha.raycastTarget = false;

        Image kapatResmi = Resim(pencere.transform, "Btn_Kapat", "ui_kapat", levhaYedek, new Vector2(olcu.x * 0.5f - 22f, olcu.y * 0.5f - 22f), new Vector2(88f, 88f), 0f);
        Button kapat = kapatResmi.gameObject.AddComponent<Button>();
        kapat.targetGraphic = kapatResmi;
        TextMeshProUGUI x = Yazi(kapatResmi.transform, "Yazi", "X", 38f, Bordo, Vector2.zero, new Vector2(60f, 60f), TextAlignmentOptions.Center);
        x.fontStyle = FontStyles.Bold;
        s.kapat = kapat;

        return s;
    }

    // --- KIRMIZI SAYI (ROZET) ---
    // Home'daki bir butonun sağ üst köşesine kırmızı daire + yazı koyar
    public static TextMeshProUGUI RozetYap(Transform buton, string ad, out GameObject kok)
    {
        kok = new GameObject(ad, typeof(RectTransform), typeof(Image));
        kok.transform.SetParent(buton, false);

        RectTransform r = kok.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(1f, 1f);
        r.anchorMax = new Vector2(1f, 1f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(56f, 56f);
        r.anchoredPosition = new Vector2(-45f, -40f);

        Image im = kok.GetComponent<Image>();
        im.sprite = DaireSprite();
        im.color = new Color(0.86f, 0.16f, 0.22f, 1f);
        im.raycastTarget = false;

        return Yazi(kok.transform, "Sayi", "1", 32f, Color.white, Vector2.zero, new Vector2(56f, 56f), TextAlignmentOptions.Center);
    }

    // Sahnede adı verilen butonu bulur (kapalı olanlar dahil)
    public static Button ButonBul(string ad)
    {
        Button[] tum = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < tum.Length; i++)
        {
            if (tum[i].gameObject.name == ad) return tum[i];
        }
        return null;
    }

    // Oyunun asıl Canvas'ı: OyunYoneticisi olan, yoksa CanvasScaler'ı olan, yoksa ilk ana Canvas
    public static Canvas KokCanvasBul()
    {
        Canvas[] hepsi = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        for (int i = 0; i < hepsi.Length; i++)
        {
            if (hepsi[i].isRootCanvas && hepsi[i].GetComponent<OyunYoneticisi>() != null) return hepsi[i];
        }
        for (int i = 0; i < hepsi.Length; i++)
        {
            if (hepsi[i].isRootCanvas && hepsi[i].GetComponent<CanvasScaler>() != null) return hepsi[i];
        }
        for (int i = 0; i < hepsi.Length; i++)
        {
            if (hepsi[i].isRootCanvas) return hepsi[i];
        }
        return null;
    }

    public static TMP_FontAsset FontBul()
    {
        if (varsayilanFont != null) return varsayilanFont;

        TextMeshProUGUI[] yazilar = Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < yazilar.Length; i++)
        {
            if (yazilar[i] != null && yazilar[i].font != null)
            {
                varsayilanFont = yazilar[i].font;
                return varsayilanFont;
            }
        }
        varsayilanFont = TMP_Settings.defaultFontAsset;
        return varsayilanFont;
    }

    // --- KODLA ÇİZİLEN KÜÇÜK ŞEKİLLER ---
    public static Sprite DaireSprite()
    {
        if (daireSprite != null) return daireSprite;

        const int N = 64;
        Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color32[] pikseller = new Color32[N * N];
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                int icinde = 0;
                for (int sy = 0; sy < 3; sy++)
                {
                    for (int sx = 0; sx < 3; sx++)
                    {
                        Vector2 q = new Vector2(x + (sx + 0.5f) / 3f - N / 2f, y + (sy + 0.5f) / 3f - N / 2f);
                        if (q.sqrMagnitude <= 30f * 30f) icinde++;
                    }
                }
                pikseller[y * N + x] = new Color32(255, 255, 255, (byte)(255 * icinde / 9));
            }
        }

        tex.SetPixels32(pikseller);
        tex.Apply(false, false);
        daireSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        return daireSprite;
    }

    // Beş köşeli yıldız (yazı tipinde ★ olmayabilir, o yüzden kodla çiziyoruz)
    public static Sprite YildizSprite()
    {
        if (yildizSprite != null) return yildizSprite;

        const int N = 96;
        Vector2[] kose = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float aci = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float yaricap = (i % 2 == 0) ? 45f : 18f;
            kose[i] = new Vector2(N / 2f + Mathf.Cos(aci) * yaricap, N / 2f + 3f + Mathf.Sin(aci) * yaricap);
        }

        Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color32[] pikseller = new Color32[N * N];
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                int icinde = 0;
                for (int sy = 0; sy < 3; sy++)
                {
                    for (int sx = 0; sx < 3; sx++)
                    {
                        Vector2 q = new Vector2(x + (sx + 0.5f) / 3f, y + (sy + 0.5f) / 3f);
                        if (NoktaIcinde(q, kose)) icinde++;
                    }
                }
                pikseller[y * N + x] = new Color32(255, 255, 255, (byte)(255 * icinde / 9));
            }
        }

        tex.SetPixels32(pikseller);
        tex.Apply(false, false);
        yildizSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        return yildizSprite;
    }

    private static bool NoktaIcinde(Vector2 q, Vector2[] cokgen)
    {
        bool icinde = false;
        int j = cokgen.Length - 1;
        for (int i = 0; i < cokgen.Length; i++)
        {
            bool aralik = (cokgen[i].y > q.y) != (cokgen[j].y > q.y);
            if (aralik)
            {
                float kesisimX = (cokgen[j].x - cokgen[i].x) * (q.y - cokgen[i].y) / (cokgen[j].y - cokgen[i].y) + cokgen[i].x;
                if (q.x < kesisimX) icinde = !icinde;
            }
            j = i;
        }
        return icinde;
    }

    // Üç yıldızlık sıra: dolu olanlar altın, boş olanlar soluk
    public static void YildizSirasiYap(Transform ebeveyn, string ad, int dolu, Vector2 konum, float boyut)
    {
        RectTransform sira = Kutu(ebeveyn, ad, konum, new Vector2(boyut * 3.4f, boyut));
        for (int i = 0; i < 3; i++)
        {
            Image y = Resim(sira, "Yildiz_" + (i + 1), null, Color.white, new Vector2((i - 1) * boyut * 1.2f, 0f), new Vector2(boyut, boyut), 0f);
            y.sprite = YildizSprite();
            y.type = Image.Type.Simple;
            y.preserveAspect = true;
            y.color = (i < dolu) ? new Color(0.98f, 0.78f, 0.25f, 1f) : new Color(0.25f, 0.12f, 0.17f, 0.9f);
            y.raycastTarget = false;
        }
    }
}

#if UNITY_EDITOR
// Assets/Resources/UI_Hazir klasörüne atılan görselleri otomatik "Sprite" yapar ve köşe süslerinin
// gerilmemesi için kenar çizgilerini (9 parça) ayarlar. Elle bir şey yapman gerekmez.
public class UIHazirGorselAyari : AssetPostprocessor
{
    private const string Klasor = "Assets/Resources/UI_Hazir";

    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').Contains("/Resources/UI_Hazir/")) return;

        TextureImporter ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 100f;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.filterMode = FilterMode.Bilinear;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.maxTextureSize = 2048;
        ti.spriteBorder = KenarBul(Path.GetFileNameWithoutExtension(assetPath));

        TextureImporterSettings ayar = new TextureImporterSettings();
        ti.ReadTextureSettings(ayar);
        ayar.spriteMeshType = SpriteMeshType.FullRect;
        ti.SetTextureSettings(ayar);
    }

    // (sol, alt, sağ, üst) piksel
    private static Vector4 KenarBul(string ad)
    {
        switch (ad)
        {
            case "ui_pencere": return new Vector4(150f, 150f, 150f, 150f);
            case "ui_satir": return new Vector4(76f, 76f, 76f, 76f);
            case "ui_buton_acik":
            case "ui_buton_koyu": return new Vector4(46f, 46f, 46f, 46f);
            case "ui_kart_koyu":
            case "ui_kart_acik": return new Vector4(72f, 72f, 72f, 72f);
            default: return Vector4.zero;
        }
    }

    // Görseller scriptlerden önce projeye atıldıysa ayarlar uygulanmamış olur: açılışta düzeltir
    [InitializeOnLoadMethod]
    private static void KontrolEt()
    {
        EditorApplication.delayCall += () =>
        {
            if (!AssetDatabase.IsValidFolder(Klasor)) return;

            string[] idler = AssetDatabase.FindAssets("t:Texture2D", new[] { Klasor });
            for (int i = 0; i < idler.Length; i++)
            {
                string yol = AssetDatabase.GUIDToAssetPath(idler[i]);
                TextureImporter ti = AssetImporter.GetAtPath(yol) as TextureImporter;
                if (ti == null) continue;

                Vector4 beklenen = KenarBul(Path.GetFileNameWithoutExtension(yol));
                if (ti.textureType != TextureImporterType.Sprite || ti.spriteBorder != beklenen)
                    AssetDatabase.ImportAsset(yol, ImportAssetOptions.ForceUpdate);
            }
        };
    }
}
#endif