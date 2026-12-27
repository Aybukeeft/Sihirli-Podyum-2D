using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

// SayfaShop sahnesindeki "Sayfa_Shop" objesine eklenir.
//
// İKİ KULLANIM ŞEKLİ:
// 1) Hiçbir kutuyu doldurmazsan: mağaza ekranını oyun açılınca kendisi oluşturur (hazır, sade tasarım).
// 2) Kendi tasarımını yapmak istersen: bileşenin sağ üstündeki üç noktaya (⋮) tıkla,
//    "Arayüzü Sahneye Oluştur"u seç. Tüm objeler sahnede gerçek obje olarak oluşur,
//    görsellerini, renklerini, yazı tiplerini, boyutlarını istediğin gibi değiştirirsin.
//
// SAYFA OKLARI: ◀ 1 / 3 ▶ (ekrana sığan kadar kıyafet bir sayfada görünür).
// Bunun için SayfaGezgini.cs dosyası da Assets/scripts içinde durmalı.
// Oklar yoksa oyun açılınca kendisi kıyafetlerin altına koyar. Sahneye sabitlemek ve
// istediğin yere sürüklemek için: bileşenin ⋮ menüsünden "Sayfa Oklarını Sahneye Ekle".
public class ShopYoneticisi : MonoBehaviour
{
    [Header("Otomatik arayüz ayarları")]
    public Vector2 panelBoyutu = new Vector2(1500f, 640f);
    public Vector2 panelKonumu = new Vector2(0f, -30f);

    [Header("Senin tasarımın ('Arayüzü Sahneye Oluştur' bunları kendisi doldurur)")]
    public RectTransform icerik;                    // Kartların dizildiği Content
    public GameObject kartSablonu;                  // Content içindeki örnek kart (oyunda gizlenir, kopyaları çıkar)
    public Button[] sekmeButonlari = new Button[4]; // Üst, Alt, Ayakkabı, Aksesuar sekme butonları (boş olabilir)

    [Header("Sekme renkleri (kendi sekme görselini kullanıyorsan kapat)")]
    public bool sekmeRenkleriniKullan = true;
    public Color sekmeAktifRenk = new Color(0.85f, 0.66f, 0.36f, 1f);
    public Color sekmePasifRenk = new Color(0.30f, 0.16f, 0.21f, 1f);

    [Header("Kart boyutu")]
    [Tooltip("Açıksa kartlar, kaydırma alanına 4 sütun sığacak şekilde (senin yaptığın kart oranıyla) boyutlanır")]
    public bool kartBoyunuOtomatikAyarla = true;

    [Header("Kaydırma alanı ince ayarı (piksel). Normalde hepsi 0 kalır. Artı sayı = içeri çeker")]
    public float ekBoslukSol = 0f;
    public float ekBoslukSag = 0f;
    public float ekBoslukUst = 0f;
    public float ekBoslukAlt = 0f;

    [Header("Kartlardaki kıyafet boyutu: Artı sayı = kıyafet küçülür (örn. 0.05), eksi sayı = büyür")]
    public float kiyafetEkBosluk = 0f;

    [Header("İsteğe bağlı: Satın alınmış kartlarda butonda görünecek resim ('ALINDI' resmini sürükle)")]
    public Sprite alindiButonSprite;

    [Header("Yazı boyutu")]
    [Tooltip("Bu sayfadaki bütün yazılar (üst bar ve alt bar hariç) bu sayıyla çarpılır. 1 = eskisi gibi, 0.85 = biraz küçük, 0.7 = epey küçük")]
    [Range(0.5f, 1.2f)]
    public float yaziOlcegi = 0.85f;

    // İç çerçeve resminin şeffaf kenarları yüzünden kullanılabilir alan resmin tamamı değildir.
    // Bu sayılar, çerçeve resminin içinde kartların duracağı alanı (resmin yüzdesi olarak) verir.
    private const float CerceveSol = 0.125f;
    private const float CerceveSag = 0.045f;
    private const float CerceveUst = 0.185f;
    private const float CerceveAlt = 0.145f;

    private readonly string[] kategoriAdlari = { "ÜST", "ALT", "AYAKKABI", "AKSESUAR" };

    private TMP_FontAsset font;
    private KiyafetKatalogu katalog;
    private ScrollRect kaydirma;
    private bool ozelTasarim = false;
    private int aktifKategori = 0;
    private SayfaGezgini gezgin = new SayfaGezgini();

    private readonly Color kartRengi = new Color(0.42f, 0.25f, 0.31f, 0.96f);
    private readonly Color altinRengi = new Color(1f, 0.86f, 0.5f, 1f);
    private readonly Color butonRengi = new Color(0.85f, 0.66f, 0.36f, 1f);
    private readonly Color pasifRenk = new Color(0.55f, 0.55f, 0.55f, 1f);

    void Start()
    {
        font = FontBul();
        katalog = KiyafetKatalogu.Al();

        ozelTasarim = (icerik != null && kartSablonu != null);

        if (ozelTasarim)
        {
            kartSablonu.SetActive(false);
            kaydirma = icerik.GetComponentInParent<ScrollRect>();

            Vector2 tasarimBoyu = TasarimKartBoyu();
            KartTasariminiOranaCevir(tasarimBoyu);
            KiyafetPenceresiniHazirla(tasarimBoyu);
            KaydirmaAlaniniDuzelt(tasarimBoyu);
        }
        else
        {
            ArayuzuKur();
        }

        SekmeleriBagla();
        SayfaBariniHazirla();
        YazilariKucult();

        // İlk dolu kategoriyi aç
        int ilk = 0;
        for (int k = 0; k < 4; k++)
        {
            if (KategoridekiUrunSayisi(k) > 0) { ilk = k; break; }
        }
        SekmeSec(ilk);
    }

    // --- YAZI BOYUTU ---
    // Bu sayfadaki bütün yazıları (ortak üst bar ve alt bar hariç) yaziOlcegi kadar küçültür.
    // Oyun açılırken bir kez çalışır, kart kopyaları zaten küçülmüş şablondan çıkar.
    private void YazilariKucult()
    {
        float olcek = Mathf.Clamp(yaziOlcegi, 0.5f, 1.2f);
        if (Mathf.Approximately(olcek, 1f)) return;

        TextMeshProUGUI[] hepsi = GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < hepsi.Length; i++)
        {
            TextMeshProUGUI t = hepsi[i];
            if (t == null || PaylasilanBarMi(t.transform)) continue;

            float boyut = t.fontSize;
            if (t.enableAutoSizing)
            {
                t.fontSizeMax = t.fontSizeMax * olcek;
                t.fontSizeMin = Mathf.Max(6f, t.fontSizeMin * olcek);
            }
            t.fontSize = boyut * olcek;
        }
    }

    // Üst bar ve alt gezinme barı bütün sayfalarda ortak: onların yazılarına dokunmayız
    private bool PaylasilanBarMi(Transform t)
    {
        Transform k = t;
        while (k != null && k != transform)
        {
            string ad = k.name;
            if (ad.StartsWith("UstBar") || ad.StartsWith("AltGezinme") || ad.StartsWith("Panel_Profil") || ad.StartsWith("Panel_Ekonomi"))
                return true;
            k = k.parent;
        }
        return false;
    }

    // Sahnede yaptığın kartın (Grid hücresinin) boyutu
    private Vector2 TasarimKartBoyu()
    {
        GridLayoutGroup izgara = icerik.GetComponent<GridLayoutGroup>();
        if (izgara != null) return izgara.cellSize;

        RectTransform kr = kartSablonu.transform as RectTransform;
        return (kr != null) ? kr.rect.size : Vector2.zero;
    }

    // Kartın içindeki parçaları (Gorsel, Ad, Fiyat, Buton...) pikselden yüzdeye çevirir.
    // Böylece kart biraz küçülse bile parçalar çerçevende aynı yerde kalır.
    private void KartTasariminiOranaCevir(Vector2 tasarimBoyu)
    {
        if (tasarimBoyu.x < 1f || tasarimBoyu.y < 1f) return;
        RectTransform kok = kartSablonu.transform as RectTransform;
        if (kok == null) return;
        OranaCevirCocuklar(kok, tasarimBoyu);
    }

    private void OranaCevirCocuklar(RectTransform ebeveyn, Vector2 ebeveynBoyu)
    {
        if (ebeveyn.GetComponent<LayoutGroup>() != null) return;

        // Önce hepsinin yeni değerlerini hesapla (ebeveynin boyu değişmeden)
        int sayi = ebeveyn.childCount;
        for (int i = 0; i < sayi; i++)
        {
            RectTransform c = ebeveyn.GetChild(i) as RectTransform;
            if (c == null) continue;

            Vector2 aMin = Vector2.Scale(c.anchorMin, ebeveynBoyu);
            Vector2 aMax = Vector2.Scale(c.anchorMax, ebeveynBoyu);
            Vector2 referans = aMin + Vector2.Scale(aMax - aMin, c.pivot);
            Vector2 pivotNoktasi = referans + c.anchoredPosition;
            Vector2 boy = (aMax - aMin) + c.sizeDelta;
            Vector2 min = pivotNoktasi - Vector2.Scale(boy, c.pivot);
            Vector2 max = min + boy;

            c.anchorMin = new Vector2(min.x / ebeveynBoyu.x, min.y / ebeveynBoyu.y);
            c.anchorMax = new Vector2(max.x / ebeveynBoyu.x, max.y / ebeveynBoyu.y);
            c.offsetMin = Vector2.zero;
            c.offsetMax = Vector2.zero;

            TextMeshProUGUI yazi = c.GetComponent<TextMeshProUGUI>();
            if (yazi != null && ebeveyn == (kartSablonu.transform as RectTransform))
            {
                // Yazı kutusu karttan geniş olmasın: uzun isimler karttan dışarı taşmasın
                Vector2 amin = c.anchorMin;
                Vector2 amax = c.anchorMax;
                amin.x = Mathf.Max(amin.x, 0.06f);
                amax.x = Mathf.Min(amax.x, 0.94f);
                c.anchorMin = amin;
                c.anchorMax = amax;
            }
            if (yazi != null && !yazi.enableAutoSizing)
            {
                float f = yazi.fontSize;
                yazi.enableAutoSizing = true;
                yazi.fontSizeMax = f;
                yazi.fontSizeMin = Mathf.Max(8f, f * 0.4f);
            }

            if (boy.x >= 1f && boy.y >= 1f) OranaCevirCocuklar(c, boy);
        }
    }

    // Pencere resminin (Gorsel) içindeki dolu kısım, resmin yüzdesi olarak (senin pencere resmin için ölçüldü)
    private const float PencereMinX = 0.007f;
    private const float PencereMaxX = 0.992f;
    private const float PencereMinY = 0.051f;
    private const float PencereMaxY = 0.680f;

    // Kıyafetin duracağı alanı (Gorsel kutusunun yüzdesi olarak) hesaplar.
    private void PencereAlaniHesapla(Image gorsel, Vector2 gBoy, out Vector2 amin, out Vector2 amax)
    {
        RectTransform gr = gorsel.rectTransform;
        Sprite sp = gorsel.sprite;

        float dMinX = 0f, dMaxX = 1f, dMinY = 0f, dMaxY = 1f;
        float ox = 0f, oy = 0f, fx = 1f, fy = 1f;

        if (sp != null)
        {
            dMinX = PencereMinX; dMaxX = PencereMaxX; dMinY = PencereMinY; dMaxY = PencereMaxY;

            // Preserve Aspect açıksa resim kutunun içine oranını koruyarak sığar
            if (gorsel.preserveAspect && gBoy.x > 1f && gBoy.y > 1f)
            {
                float resimOrani = sp.rect.width / sp.rect.height;
                float kutuOrani = gBoy.x / gBoy.y;
                if (kutuOrani > resimOrani)
                {
                    fx = resimOrani / kutuOrani;
                    ox = (1f - fx) * gr.pivot.x;
                }
                else
                {
                    fy = kutuOrani / resimOrani;
                    oy = (1f - fy) * gr.pivot.y;
                }
            }
        }

        float pMinX = ox + fx * dMinX;
        float pMaxX = ox + fx * dMaxX;
        float pMinY = oy + fy * dMinY;
        float pMaxY = oy + fy * dMaxY;

        // Pencerenin kenar süsünün içinde kalması için içeri çek
        float ic = Mathf.Clamp(0.12f + kiyafetEkBosluk, 0f, 0.4f);
        float ix = (pMaxX - pMinX) * ic;
        float iy = (pMaxY - pMinY) * ic;

        amin = new Vector2(pMinX + ix, pMinY + iy);
        amax = new Vector2(pMaxX - ix, pMaxY - iy);
    }

    // Oyun açılırken: kartta "Kiyafet" adlı bir kutu YOKSA pencerenin içine otomatik bir tane koyar.
    // Sahnede kendin "Kiyafet" kutusu yaptıysan ona dokunmaz, senin yerleştirdiğin yerde durur.
    private void KiyafetPenceresiniHazirla(Vector2 tasarimBoyu)
    {
        Image gorsel = Bul<Image>(kartSablonu, "Gorsel");
        if (gorsel == null || gorsel.sprite == null) return;
        if (gorsel.transform.Find("Kiyafet") != null) return;

        RectTransform gr = gorsel.rectTransform;
        Vector2 gBoy = new Vector2((gr.anchorMax.x - gr.anchorMin.x) * tasarimBoyu.x,
                                   (gr.anchorMax.y - gr.anchorMin.y) * tasarimBoyu.y);

        Vector2 amin, amax;
        PencereAlaniHesapla(gorsel, gBoy, out amin, out amax);

        GameObject k = new GameObject("Kiyafet", typeof(RectTransform), typeof(Image));
        k.transform.SetParent(gorsel.transform, false);
        RectTransform kr = (RectTransform)k.transform;
        kr.anchorMin = amin;
        kr.anchorMax = amax;
        kr.offsetMin = Vector2.zero;
        kr.offsetMax = Vector2.zero;

        Image ki = k.GetComponent<Image>();
        ki.preserveAspect = true;
        ki.raycastTarget = false;
    }

    // Sahnede kıyafetin duracağı kutuyu görerek ayarlamak için: Shop Yoneticisi'nin sağ üstündeki
    // üç noktaya tıkla > "Kıyafet Alanını Sahneye Ekle". Sonra Hierarchy'de Gorsel'in içindeki Kiyafet'i sürükle/boyutlandır.
    [ContextMenu("Kıyafet Alanını Sahneye Ekle")]
    private void KiyafetAlaniniSahneyeEkle()
    {
        if (kartSablonu == null)
        {
            Debug.LogWarning("Önce 'Kart Sablonu' kutusuna KartSablonu objesini sürükle.");
            return;
        }

        Image gorsel = Bul<Image>(kartSablonu, "Gorsel");
        if (gorsel == null)
        {
            Debug.LogWarning("KartSablonu içinde 'Gorsel' adlı obje bulunamadı.");
            return;
        }

        if (gorsel.transform.Find("Kiyafet") != null)
        {
            Debug.Log("'Kiyafet' kutusu zaten var. Hierarchy'de Gorsel'in içinde, onu sürükleyerek ayarla.");
            return;
        }

        Vector2 amin, amax;
        PencereAlaniHesapla(gorsel, gorsel.rectTransform.rect.size, out amin, out amax);

        GameObject k = new GameObject("Kiyafet", typeof(RectTransform), typeof(Image));
        k.transform.SetParent(gorsel.transform, false);
        RectTransform kr = (RectTransform)k.transform;
        kr.anchorMin = amin;
        kr.anchorMax = amax;
        kr.offsetMin = Vector2.zero;
        kr.offsetMax = Vector2.zero;

        Image ki = k.GetComponent<Image>();
        ki.color = new Color(1f, 1f, 1f, 0.35f); // Sahnede yerini görmek için soluk; oyunda kıyafet tam görünür
        ki.preserveAspect = true;
        ki.raycastTarget = false;

#if UNITY_EDITOR
        UnityEditor.Undo.RegisterCreatedObjectUndo(k, "Kiyafet alani ekle");
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    // Kaydırma alanındaki Görünüm/İçerik objelerini iç çerçevenin içine oturtur ve kart boyunu hesaplar.
    // (KaydirmaAlani'nın kendi yeri ve boyutu senin ayarında kalır.)
    private void KaydirmaAlaniniDuzelt(Vector2 tasarimBoyu)
    {
        RectTransform gorunum = null;
        if (kaydirma != null && kaydirma.viewport != null) gorunum = kaydirma.viewport;
        if (gorunum == null) gorunum = icerik.parent as RectTransform;

        float alanGenisligi = 0f;

        if (gorunum != null)
        {
            RectTransform ust = gorunum.parent as RectTransform;
            Image cerceve = (ust != null) ? ust.GetComponent<Image>() : null;
            bool cerceveVar = (cerceve != null && cerceve.sprite != null);

            float sol = cerceveVar ? CerceveSol : 0f;
            float sag = cerceveVar ? CerceveSag : 0f;
            float ustOran = cerceveVar ? CerceveUst : 0f;
            float alt = cerceveVar ? CerceveAlt : 0f;

            gorunum.anchorMin = new Vector2(sol, alt);
            gorunum.anchorMax = new Vector2(1f - sag, 1f - ustOran);
            gorunum.offsetMin = new Vector2(ekBoslukSol, ekBoslukAlt);
            gorunum.offsetMax = new Vector2(-ekBoslukSag, -ekBoslukUst);

            if (ust != null) alanGenisligi = ust.rect.width * (1f - sol - sag) - ekBoslukSol - ekBoslukSag;
        }

        icerik.anchorMin = new Vector2(0f, 1f);
        icerik.anchorMax = new Vector2(1f, 1f);
        icerik.pivot = new Vector2(0.5f, 1f);
        icerik.anchoredPosition = Vector2.zero;
        icerik.sizeDelta = new Vector2(0f, icerik.sizeDelta.y);

        GridLayoutGroup izgara = icerik.GetComponent<GridLayoutGroup>();
        if (izgara != null) izgara.childAlignment = TextAnchor.UpperCenter;

        if (!kartBoyunuOtomatikAyarla || izgara == null || alanGenisligi < 100f) return;
        if (izgara.constraint != GridLayoutGroup.Constraint.FixedColumnCount) return;

        int kolon = Mathf.Max(1, izgara.constraintCount);
        float bosAlan = alanGenisligi - izgara.padding.left - izgara.padding.right - izgara.spacing.x * (kolon - 1);
        float hucre = Mathf.Floor(bosAlan / kolon);
        if (hucre < 50f) return;

        // Sahnede yaptığın karttan büyük olmasın (alan genişse kartlar ortada durur)
        if (tasarimBoyu.x > 1f) hucre = Mathf.Min(hucre, tasarimBoyu.x);

        // Kart oranı her zaman senin sahnede yaptığın karttan alınır
        float oran = (tasarimBoyu.x > 1f && tasarimBoyu.y > 1f) ? tasarimBoyu.y / tasarimBoyu.x : 1.3f;

        izgara.cellSize = new Vector2(hucre, hucre * oran);
    }

    // --- SAHNEYE OLUŞTUR (kendi tasarımını yapmak için) ---
    [ContextMenu("Arayüzü Sahneye Oluştur")]
    public void SahneyeOlustur()
    {
        if (icerik != null && kartSablonu != null)
        {
            Debug.Log("Mağaza arayüzü zaten sahnede var. Yeniden oluşturmak için önce MagazaPaneli objesini sil, Icerik ve Kart Sablonu kutularını boşalt.");
            return;
        }

        font = FontBul();
        katalog = KiyafetKatalogu.Al();

        GameObject panel = ArayuzuKur();

        GameObject sablon = KartYapisiOlustur(icerik);
        sablon.name = "KartSablonu";
        kartSablonu = sablon;

#if UNITY_EDITOR
        UnityEditor.Undo.RegisterCreatedObjectUndo(panel, "Magaza arayuzu olustur");
        UnityEditor.Undo.RegisterCreatedObjectUndo(SayfaGezgini.BarOlustur(transform, GorunumBul(), IzgaraBul(), font, 80f), "Shop sayfa bari");
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        Debug.Log("Mağaza arayüzü sahneye oluşturuldu. Hierarchy'de Sayfa_Shop > MagazaPaneli'ne bak.");
    }

    // --- ARAYÜZ ---
    private GameObject ArayuzuKur()
    {
        GameObject panel = new GameObject("MagazaPaneli", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(transform, false);
        panel.transform.SetSiblingIndex(0); // Üst bar ve alt menü bunun önünde kalsın

        RectTransform pr = panel.GetComponent<RectTransform>();
        pr.anchorMin = new Vector2(0.5f, 0.5f);
        pr.anchorMax = new Vector2(0.5f, 0.5f);
        pr.sizeDelta = panelBoyutu;
        pr.anchoredPosition = panelKonumu;
        panel.GetComponent<Image>().color = new Color(0.12f, 0.05f, 0.08f, 0.60f);

        // Sekmeler
        float sekmeGenislik = 300f;
        float bosluk = 20f;
        sekmeButonlari = new Button[4];
        for (int k = 0; k < 4; k++)
        {
            float x = -((4 * sekmeGenislik + 3 * bosluk) / 2f) + sekmeGenislik / 2f + k * (sekmeGenislik + bosluk);

            TextMeshProUGUI etiket;
            Button b = ButonOlustur(panel.transform, "Sekme_" + kategoriAdlari[k], kategoriAdlari[k], new Vector2(x, panelBoyutu.y / 2f - 50f), new Vector2(sekmeGenislik, 70f), 30f, out etiket);
            sekmeButonlari[k] = b;
        }

        // Kaydırma alanı
        GameObject kaydirmaObje = new GameObject("KaydirmaAlani", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        kaydirmaObje.transform.SetParent(panel.transform, false);
        RectTransform kr = kaydirmaObje.GetComponent<RectTransform>();
        kr.anchorMin = Vector2.zero;
        kr.anchorMax = Vector2.one;
        kr.offsetMin = new Vector2(20f, 20f);
        kr.offsetMax = new Vector2(-20f, -110f);
        kaydirmaObje.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);

        GameObject gorunum = new GameObject("Gorunum", typeof(RectTransform), typeof(RectMask2D));
        gorunum.transform.SetParent(kaydirmaObje.transform, false);
        RectTransform gr = gorunum.GetComponent<RectTransform>();
        gr.anchorMin = Vector2.zero;
        gr.anchorMax = Vector2.one;
        gr.offsetMin = Vector2.zero;
        gr.offsetMax = Vector2.zero;

        GameObject icerikObje = new GameObject("Icerik", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
        icerikObje.transform.SetParent(gorunum.transform, false);
        icerik = icerikObje.GetComponent<RectTransform>();
        icerik.anchorMin = new Vector2(0f, 1f);
        icerik.anchorMax = new Vector2(1f, 1f);
        icerik.pivot = new Vector2(0.5f, 1f);
        icerik.anchoredPosition = Vector2.zero;
        icerik.sizeDelta = Vector2.zero;

        GridLayoutGroup izgara = icerikObje.GetComponent<GridLayoutGroup>();
        izgara.cellSize = new Vector2(330f, 450f);
        izgara.spacing = new Vector2(30f, 30f);
        izgara.padding = new RectOffset(10, 10, 10, 10);
        izgara.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        izgara.constraintCount = 4;
        izgara.childAlignment = TextAnchor.UpperCenter;

        ContentSizeFitter boyutlayici = icerikObje.GetComponent<ContentSizeFitter>();
        boyutlayici.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        boyutlayici.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

        kaydirma = kaydirmaObje.GetComponent<ScrollRect>();
        kaydirma.viewport = gr;
        kaydirma.content = icerik;
        kaydirma.horizontal = false;
        kaydirma.vertical = true;
        kaydirma.movementType = ScrollRect.MovementType.Clamped;
        kaydirma.scrollSensitivity = 40f;

        return panel;
    }

    // Kart yapısı: Gorsel, Ad, Fiyat, Btn_SatinAl (içinde Yazi). Bu isimleri değiştirme.
    private GameObject KartYapisiOlustur(Transform ebeveyn)
    {
        GameObject kart = new GameObject("Kart", typeof(RectTransform), typeof(Image));
        kart.transform.SetParent(ebeveyn, false);
        kart.GetComponent<Image>().color = kartRengi;

        GameObject gorselObje = new GameObject("Gorsel", typeof(RectTransform), typeof(Image));
        gorselObje.transform.SetParent(kart.transform, false);
        RectTransform gr = gorselObje.GetComponent<RectTransform>();
        gr.anchorMin = new Vector2(0.5f, 0.5f);
        gr.anchorMax = new Vector2(0.5f, 0.5f);
        gr.anchoredPosition = new Vector2(0f, 90f);
        gr.sizeDelta = new Vector2(290f, 270f);
        Image gi = gorselObje.GetComponent<Image>();
        gi.preserveAspect = true;
        gi.raycastTarget = false;
        gi.color = Color.white;

        YaziOlustur(kart.transform, "Ad", "Kıyafet Adı", 28f, Color.white, new Vector2(0f, -70f), new Vector2(310f, 50f));
        YaziOlustur(kart.transform, "Fiyat", "300 Altın", 30f, altinRengi, new Vector2(0f, -115f), new Vector2(310f, 40f));

        TextMeshProUGUI etiket;
        ButonOlustur(kart.transform, "Btn_SatinAl", "SATIN AL", new Vector2(0f, -185f), new Vector2(250f, 70f), 30f, out etiket);

        return kart;
    }

    private void SekmeleriBagla()
    {
        for (int k = 0; k < 4; k++)
        {
            if (sekmeButonlari == null || k >= sekmeButonlari.Length || sekmeButonlari[k] == null) continue;

            int kategori = k;
            Button b = sekmeButonlari[k];

            int sayi = b.onClick.GetPersistentEventCount();
            for (int i = 0; i < sayi; i++)
                b.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(() => SekmeSec(kategori));

            b.gameObject.SetActive(KategoridekiUrunSayisi(k) > 0 || k < 2); // Üst ve Alt hep görünür
        }
    }

    private int KategoridekiUrunSayisi(int kategori)
    {
        if (katalog == null) return 0;
        int sayi = 0;
        for (int i = 0; i < katalog.urunler.Count; i++)
        {
            if (katalog.urunler[i].kategori == kategori && katalog.urunler[i].sprite != null) sayi++;
        }
        return sayi;
    }

    private void SekmeSec(int kategori)
    {
        aktifKategori = kategori;

        if (sekmeRenkleriniKullan && sekmeButonlari != null)
        {
            for (int k = 0; k < 4 && k < sekmeButonlari.Length; k++)
            {
                if (sekmeButonlari[k] == null) continue;
                Image g = sekmeButonlari[k].GetComponent<Image>();
                if (g != null) g.color = (k == kategori) ? sekmeAktifRenk : sekmePasifRenk;
            }
        }

        Yenile(true);
    }

    private void Yenile(bool basaDon)
    {
        if (icerik == null) return;

        for (int i = icerik.childCount - 1; i >= 0; i--)
        {
            GameObject eski = icerik.GetChild(i).gameObject;
            if (kartSablonu != null && eski == kartSablonu) continue;

            eski.SetActive(false);
            Destroy(eski);
        }

        List<KiyafetKatalogu.Urun> liste = new List<KiyafetKatalogu.Urun>();
        if (katalog != null)
        {
            for (int i = 0; i < katalog.urunler.Count; i++)
            {
                KiyafetKatalogu.Urun u = katalog.urunler[i];
                if (u.kategori == aktifKategori && u.sprite != null) liste.Add(u);
            }
        }
        liste.Sort((a, b) => a.id.CompareTo(b.id));

        if (liste.Count == 0)
        {
            string mesaj = (katalog == null || katalog.urunler.Count == 0)
                ? "Katalog boş. Önce Sayfa_Design sahnesini Play'de bir kez çalıştır."
                : "Bu kategoride henüz kıyafet yok.";
            if (VeriYoneticisi.Instance != null) VeriYoneticisi.Instance.BildirimGonder(mesaj);
        }

        // Sayfalama: ekrana kaç kart sığıyorsa bir sayfada o kadarı görünür
        gezgin.sayfaBoyu = SayfaGezgini.SayfaBoyuHesapla(GorunumBul(), IzgaraBul());
        if (basaDon) gezgin.sayfa = 0;
        int ilk = gezgin.Guncelle(liste.Count);
        int son = Mathf.Min(liste.Count, ilk + gezgin.sayfaBoyu);

        for (int i = ilk; i < son; i++)
        {
            KartOlustur(liste[i]);
        }

        if (kaydirma != null) kaydirma.verticalNormalizedPosition = 1f;
    }

    // --- SAYFA OKLARI ---
    private RectTransform GorunumBul()
    {
        if (kaydirma != null && kaydirma.viewport != null) return kaydirma.viewport;
        if (icerik != null) return icerik.parent as RectTransform;
        return null;
    }

    private GridLayoutGroup IzgaraBul()
    {
        return (icerik != null) ? icerik.GetComponent<GridLayoutGroup>() : null;
    }

    // Sahnede SayfaBari varsa onu bağlar, yoksa kartların altına kendisi yapar
    private void SayfaBariniHazirla()
    {
        if (!gezgin.Hazirla(gameObject, () => SayfaDegistir(-1), () => SayfaDegistir(1)))
        {
            SayfaGezgini.BarOlustur(transform, GorunumBul(), IzgaraBul(), font, 80f);
            gezgin.Hazirla(gameObject, () => SayfaDegistir(-1), () => SayfaDegistir(1));
        }
    }

    private void SayfaDegistir(int yon)
    {
        gezgin.Degistir(yon);
        Yenile(false);
        if (kaydirma != null) kaydirma.verticalNormalizedPosition = 1f;
    }

    // Sayfa oklarını sahneye gerçek obje olarak koyar (yerini sonra sürükleyerek değiştirebilirsin)
    [ContextMenu("Sayfa Oklarını Sahneye Ekle")]
    public void SayfaOklariniSahneyeEkle()
    {
        if (icerik == null)
        {
            Debug.Log("Önce 'Icerik' kutusunun dolu olması gerekir (kendi tasarımını yaptıysan zaten dolu).");
            return;
        }

        if (SayfaGezgini.BarVarMi(gameObject))
        {
            Debug.Log("Sayfa okları zaten sahnede var (Sayfa_Shop altında SayfaBari).");
            return;
        }

        font = FontBul();
        GameObject bar = SayfaGezgini.BarOlustur(transform, GorunumBul(), IzgaraBul(), font, 80f);

#if UNITY_EDITOR
        UnityEditor.Undo.RegisterCreatedObjectUndo(bar, "Shop sayfa bari");
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        Debug.Log("Sayfa okları eklendi: Sayfa_Shop altında SayfaBari. Seçip istediğin yere sürükleyebilirsin.");
    }

    private void KartOlustur(KiyafetKatalogu.Urun urun)
    {
        GameObject kart;
        if (kartSablonu != null)
        {
            kart = Instantiate(kartSablonu, icerik, false);
            kart.SetActive(true);
        }
        else
        {
            kart = KartYapisiOlustur(icerik);
        }

        kart.name = "Kart_" + urun.id;
        KartDoldur(kart, urun);
    }

    private void KartDoldur(GameObject kart, KiyafetKatalogu.Urun urun)
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;
        bool sahip = (v != null && v.KiyafetAcikMi(urun.id));

        // Seviye şartı: oyuncunun seviyesi yetmiyorsa kıyafet kilitli görünür
        int gerekliSeviye = KiyafetKatalogu.GerekenSeviye(urun);
        bool seviyeYetmiyor = !sahip && v != null && v.oyuncuSeviye < gerekliSeviye;

        Image gorsel = Bul<Image>(kart, "Gorsel");
        if (gorsel != null)
        {
            Image kiyafetResmi = gorsel;

            // Senin pencere resmin varsa ona dokunmayız: kıyafet, içindeki 'Kiyafet' resmine konur.
            Transform pencere = gorsel.transform.Find("Kiyafet");
            if (pencere != null) kiyafetResmi = pencere.GetComponent<Image>();

            kiyafetResmi.sprite = urun.sprite;
            kiyafetResmi.preserveAspect = true;
            kiyafetResmi.raycastTarget = false;
            Color gc = kiyafetResmi.color; // Örnek kartta soluk olan görsel oyunda tam görünsün
            gc.a = 1f;
            if (seviyeYetmiyor) { gc.r = 0.35f; gc.g = 0.35f; gc.b = 0.35f; } // Kilitli kıyafet karanlık görünür
            kiyafetResmi.color = gc;

            // Seviyesi yetmeyen kıyafetin üstünde saydam kutulu kilit damgası ve gereken seviye görünür.
            // Damga, kıyafetin durduğu pencerenin (Kiyafet kutusu) tam ortasına konur.
            Transform kilitYeri = (pencere != null) ? pencere : gorsel.transform;
            if (seviyeYetmiyor) KilitDamgasi.Ekle(kilitYeri, "Lv. " + gerekliSeviye);
            else KilitDamgasi.Kaldir(kilitYeri);
        }

        TextMeshProUGUI ad = Bul<TextMeshProUGUI>(kart, "Ad");
        if (ad != null) ad.text = KiyafetKatalogu.GorunenAd(urun);

        TextMeshProUGUI fiyat = Bul<TextMeshProUGUI>(kart, "Fiyat");
        if (fiyat != null)
        {
            if (sahip) fiyat.text = "";
            else if (seviyeYetmiyor) fiyat.text = "Lv. " + gerekliSeviye + "'de açılır";
            else if (KiyafetKatalogu.ElmasFiyati(urun) > 0) fiyat.text = KiyafetKatalogu.ElmasFiyati(urun) + " Elmas";
            else fiyat.text = KiyafetKatalogu.AltinFiyati(urun) + " Altın";
        }

        Button buton = Bul<Button>(kart, "Btn_SatinAl");
        if (buton != null)
        {
            TextMeshProUGUI etiket = buton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (etiket != null) etiket.text = sahip ? "SAHİPSİN" : (seviyeYetmiyor ? "KİLİTLİ" : "SATIN AL");

            int sayi = buton.onClick.GetPersistentEventCount();
            for (int i = 0; i < sayi; i++)
                buton.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
            buton.onClick.RemoveAllListeners();

            if (sahip)
            {
                Image bi = buton.GetComponent<Image>();
                if (alindiButonSprite != null && bi != null)
                {
                    // Senin 'ALINDI' resmin: soluk görünmesin diye butonu kapatmadan tıklamayı boş bırakırız
                    bi.sprite = alindiButonSprite;
                    buton.transition = Selectable.Transition.None;
                    buton.interactable = true;
                }
                else
                {
                    DurumButonuYap(buton, "SAHİPSİN");
                }
            }
            else if (seviyeYetmiyor)
            {
                DurumButonuYap(buton, "KİLİTLİ");
            }
            else
            {
                buton.interactable = true;
                KiyafetKatalogu.Urun secilen = urun;
                buton.onClick.AddListener(() => SatinAl(secilen));
            }
        }
    }

    // Buton resminin üstüne "SATIN AL" yazısı basılıysa "SAHİPSİN" / "KİLİTLİ" yazısı görünmez ve buton solgun "SATIN AL" gibi kalır.
    // Bu yüzden böyle durumlarda yazısız koyu buton resmine geçip yazıyı kendimiz yazarız.
    private void DurumButonuYap(Button buton, string yazi)
    {
        buton.interactable = false;
        buton.transition = Selectable.Transition.None; // Solgun görünmesin

        Image bi = buton.GetComponent<Image>();
        if (bi != null)
        {
            ArayuzYapici.GorselUygula(bi, "ui_buton_koyu", new Color(0.30f, 0.13f, 0.20f, 1f), 10f);
            bi.preserveAspect = false;
        }

        // Butonun kendi yazısı varsa temizle (üst üste binmesin)
        TextMeshProUGUI eski = buton.GetComponentInChildren<TextMeshProUGUI>(true);
        if (eski != null) eski.text = "";

        TextMeshProUGUI durum = ArayuzYapici.Yazi(buton.transform, "DurumYazisi", yazi, 30f * Mathf.Clamp(yaziOlcegi, 0.5f, 1.2f), ArayuzYapici.Krem, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
        ArayuzYapici.Doldur(durum.rectTransform);
        durum.rectTransform.offsetMin = new Vector2(6f, 3f);
        durum.rectTransform.offsetMax = new Vector2(-6f, -3f);
        durum.fontStyle = FontStyles.Bold;
        durum.raycastTarget = false;
    }

    // --- SATIN ALMA ---
    private void SatinAl(KiyafetKatalogu.Urun urun)
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v == null)
        {
            Debug.LogError("VeriYoneticisi bulunamadı! Sahneye VeriYoneticisi objesi eklenmeli.");
            return;
        }

        if (v.KiyafetAcikMi(urun.id)) return;

        int gerekliSeviye = KiyafetKatalogu.GerekenSeviye(urun);
        if (v.oyuncuSeviye < gerekliSeviye)
        {
            v.BildirimGonder("Bu kıyafet için Lv. " + gerekliSeviye + " gerekli.");
            return;
        }

        if (v.ParaHarca(KiyafetKatalogu.AltinFiyati(urun), KiyafetKatalogu.ElmasFiyati(urun)))
        {
            v.KiyafetKilidiniAc(urun.id);
            v.GorevIlerle(GorevTuru.KiyafetSatinAl, 1); // Günlük görev sayacı
            v.BildirimGonder(KiyafetKatalogu.GorunenAd(urun) + " satın alındı!");
            Yenile(false);
        }
        else
        {
            bool elmasYetmiyor = KiyafetKatalogu.ElmasFiyati(urun) > 0 && v.toplamElmas < KiyafetKatalogu.ElmasFiyati(urun);
            v.BildirimGonder(elmasYetmiyor ? "Yeterli elmasın yok." : "Yeterli altının yok.");
        }
    }

    // --- YARDIMCILAR ---
    private T Bul<T>(GameObject kok, string ad) where T : Component
    {
        T[] liste = kok.GetComponentsInChildren<T>(true);
        for (int i = 0; i < liste.Length; i++)
        {
            if (liste[i].gameObject.name == ad) return liste[i];
        }
        return null;
    }

    private void YaziOlustur(Transform ebeveyn, string ad, string metin, float boyut, Color renk, Vector2 konum, Vector2 olcu)
    {
        GameObject go = new GameObject(ad, typeof(RectTransform));
        go.transform.SetParent(ebeveyn, false);

        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = konum;
        r.sizeDelta = olcu;

        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = boyut;
        t.alignment = TextAlignmentOptions.Center;
        t.color = renk;
        t.raycastTarget = false;
        t.text = metin;
    }

    private Button ButonOlustur(Transform ebeveyn, string ad, string yazi, Vector2 konum, Vector2 olcu, float yaziBoyutu, out TextMeshProUGUI etiket)
    {
        GameObject go = new GameObject(ad, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(ebeveyn, false);

        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = konum;
        r.sizeDelta = olcu;

        Image gorsel = go.GetComponent<Image>();
        gorsel.color = butonRengi;

        Button buton = go.GetComponent<Button>();
        buton.targetGraphic = gorsel;

        GameObject yaziObje = new GameObject("Yazi", typeof(RectTransform));
        yaziObje.transform.SetParent(go.transform, false);

        RectTransform yr = yaziObje.GetComponent<RectTransform>();
        yr.anchorMin = Vector2.zero;
        yr.anchorMax = Vector2.one;
        yr.offsetMin = Vector2.zero;
        yr.offsetMax = Vector2.zero;

        etiket = yaziObje.AddComponent<TextMeshProUGUI>();
        if (font != null) etiket.font = font;
        etiket.fontSize = yaziBoyutu;
        etiket.alignment = TextAlignmentOptions.Center;
        etiket.color = new Color(0.25f, 0.1f, 0.12f, 1f);
        etiket.raycastTarget = false;
        etiket.text = yazi;

        return buton;
    }

    private TMP_FontAsset FontBul()
    {
        TextMeshProUGUI[] yazilar = FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < yazilar.Length; i++)
        {
            if (yazilar[i] != null && yazilar[i].font != null)
                return yazilar[i].font;
        }
        return TMP_Settings.defaultFontAsset;
    }
}