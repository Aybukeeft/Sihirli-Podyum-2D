using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

// Sayfa_Gallery sahnesindeki "Sayfa_Gallery" objesine eklenir.
//
// Podyumda "Galeriye Kaydet"e bastığın kombinleri kart kart gösterir:
// konsept adı, kazanma oranı, kazandın / kaybettin, giydirdiğin parçalar.
//
// ÖZELLİKLER
// - Karta tıkla: büyük detay penceresi açılır (tarih, favori, resim kaydet, sil)
// - Favori yıldızı: kartın köşesinde yıldız görünür
// - Filtre: Hepsi / Kazandıklarım / Kaybettiklerim / Favoriler
// - Sil: iki kere basmak gerekir (yanlışlıkla silinmesin)
// - Sayfa okları: ◀ 1 / 3 ▶ (ekrana sığan kadar kart bir sayfada görünür)
// - Resim Olarak Kaydet: kombini tek bir PNG yapıp Resimler > Sihirli Podyum klasörüne yazar
//
// İKİ KULLANIM ŞEKLİ (Shop ile aynı):
// 1) Hiçbir kutuyu doldurmazsan: galeri ekranını oyun açılınca kendisi oluşturur (hazır, sade tasarım).
// 2) Kendi tasarımını yapmak istersen: bileşenin sağ üstündeki üç noktaya (⋮) tıkla,
//    "Arayüzü Sahneye Oluştur"u seç, sonra "Yeni Öğeleri Sahneye Ekle"yi seç.
//    Tüm objeler sahnede gerçek obje olarak oluşur, görsellerini, renklerini, boyutlarını değiştirirsin.
//    (Objelerin ADLARINI değiştirme: parçaları script adlarından bulur.)
//
// Not: Sayfa okları için SayfaGezgini.cs dosyası da Assets/scripts içinde durmalı.
public class GaleriYoneticisi : MonoBehaviour
{
    [Header("Otomatik arayüz ayarları")]
    public Vector2 panelBoyutu = new Vector2(1500f, 700f);
    public Vector2 panelKonumu = new Vector2(0f, -30f);

    [Header("Senin tasarımın ('Arayüzü Sahneye Oluştur' bunları kendisi doldurur)")]
    public RectTransform icerik;        // Kartların dizildiği Content
    public GameObject kartSablonu;      // Content içindeki örnek kart (oyunda gizlenir, kopyaları çıkar)
    public GameObject bosMesaj;         // Galeri boşken görünen yazı (boş olabilir)
    public GameObject filtreBari;       // 4 filtre butonunun durduğu obje (boşsa kendisi yapar)
    public GameObject detayPaneli;      // Karta tıklayınca açılan pencere (boşsa kendisi yapar)

    [Header("Kart boyutu")]
    [Tooltip("Açıksa kartlar, kaydırma alanına sütunlar sığacak şekilde (senin yaptığın kart oranıyla) boyutlanır")]
    public bool kartBoyunuOtomatikAyarla = true;

    [Header("Kaydırma alanı ince ayarı (piksel). Normalde hepsi 0 kalır. Artı sayı = içeri çeker")]
    public float ekBoslukSol = 0f;
    public float ekBoslukSag = 0f;
    public float ekBoslukUst = 0f;
    public float ekBoslukAlt = 0f;

    [Header("Yazı boyutu")]
    [Tooltip("Bu sayfadaki bütün yazılar (üst bar ve alt bar hariç) bu sayıyla çarpılır. 1 = eskisi gibi, 0.85 = biraz küçük, 0.7 = epey küçük")]
    [Range(0.5f, 1.2f)]
    public float yaziOlcegi = 0.85f;

    private readonly string[] parcaAdlari = { "Parca_Ust", "Parca_Alt", "Parca_Ayakkabi", "Parca_Aksesuar" };
    private readonly string[] detayParcaAdlari = { "Detay_Ust", "Detay_Alt", "Detay_Ayakkabi", "Detay_Aksesuar" };
    private readonly string[] filtreAdlari = { "Filtre_Hepsi", "Filtre_Kazandim", "Filtre_Kaybettim", "Filtre_Favori" };
    private readonly string[] filtreYazilari = { "HEPSİ", "KAZANDIKLARIM", "KAYBETTİKLERİM", "FAVORİLER" };

    private TMP_FontAsset font;
    private ScrollRect kaydirma;
    private TextMeshProUGUI ozetYazisi;
    private bool ozelTasarim = false;

    // Filtre
    private int aktifFiltre = 0; // 0 Hepsi, 1 Kazandıklarım, 2 Kaybettiklerim, 3 Favoriler
    private Button[] filtreButonlari = new Button[4];
    private Color[] filtreAsilRenkleri = new Color[4];

    // Boş mesajı
    private TextMeshProUGUI bosMesajYazisi;
    private string bosMesajIlkMetin = "";

    // Detay penceresi
    private bool detayOzel = false;
    private GaleriKaydi seciliKayit;
    private TextMeshProUGUI detayAd, detayOran, detayDurum, detayTarih, detayFavoriYazisi, detaySilYazisi;
    private Image[] detayParcalar = new Image[4];
    private string silYazisiIlk = "SİL";
    private bool silOnayBekliyor = false;
    private Coroutine silZamanlayici;

    // Sayfa okları
    private SayfaGezgini gezgin = new SayfaGezgini();

    private static Sprite yildizSprite;

    private readonly Color kartRengi = new Color(0.42f, 0.25f, 0.31f, 0.96f);
    private readonly Color altinRengi = new Color(1f, 0.86f, 0.5f, 1f);
    private readonly Color kazanRengi = new Color(1f, 0.86f, 0.5f, 1f);
    private readonly Color kaybetRengi = new Color(0.85f, 0.7f, 0.72f, 1f);
    private readonly Color yuvaRengi = new Color(1f, 1f, 1f, 0.15f);
    private readonly Color butonRengi = new Color(0.85f, 0.66f, 0.36f, 1f);

    void Start()
    {
        font = FontBul();

        ozelTasarim = (icerik != null && kartSablonu != null);

        if (ozelTasarim)
        {
            kartSablonu.SetActive(false);
            kaydirma = icerik.GetComponentInParent<ScrollRect>();

            Vector2 tasarimBoyu = TasarimKartBoyu();
            RozetHazirla(tasarimBoyu);
            KartTasariminiOranaCevir(tasarimBoyu);
            KaydirmaAlaniniDuzelt(tasarimBoyu);
        }
        else
        {
            ArayuzuKur();
        }

        // İsteğe bağlı objeleri adından bul
        if (ozetYazisi == null) ozetYazisi = Bul<TextMeshProUGUI>(gameObject, "OzetText");
        if (bosMesaj == null)
        {
            Transform t = Bul<Transform>(gameObject, "BosMesaj");
            if (t != null) bosMesaj = t.gameObject;
        }
        if (bosMesaj != null)
        {
            bosMesajYazisi = bosMesaj.GetComponentInChildren<TextMeshProUGUI>(true);
            if (bosMesajYazisi != null) bosMesajIlkMetin = bosMesajYazisi.text;
        }

        FiltreBariniHazirla();
        DetayPaneliniHazirla();
        SayfaBariniHazirla();
        YazilariKucult();

        FiltreRenkleriniGuncelle();
        Yenile(true);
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
            SayfaGezgini.BarOlustur(transform, GorunumBul(), IzgaraBul(), font, 90f);
            gezgin.Hazirla(gameObject, () => SayfaDegistir(-1), () => SayfaDegistir(1));
        }
    }

    private void SayfaDegistir(int yon)
    {
        gezgin.Degistir(yon);
        Yenile(false);
        if (kaydirma != null) kaydirma.verticalNormalizedPosition = 1f;
    }

    // --- SENİN TASARIMINI KORUMA (Shop ile aynı yöntem) ---

    // Sahnede yaptığın kartın (Grid hücresinin) boyutu
    private Vector2 TasarimKartBoyu()
    {
        GridLayoutGroup izgara = icerik.GetComponent<GridLayoutGroup>();
        if (izgara != null) return izgara.cellSize;

        RectTransform kr = kartSablonu.transform as RectTransform;
        return (kr != null) ? kr.rect.size : Vector2.zero;
    }

    // Kartın içindeki parçaları pikselden yüzdeye çevirir.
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

    // Görünüm/İçerik objelerini kaydırma alanına oturtur ve kart boyunu hesaplar.
    // (KaydirmaAlani'nın kendi yeri ve boyutu senin ayarında kalır.)
    private void KaydirmaAlaniniDuzelt(Vector2 tasarimBoyu)
    {
        RectTransform gorunum = null;
        if (kaydirma != null && kaydirma.viewport != null) gorunum = kaydirma.viewport;
        if (gorunum == null) gorunum = icerik.parent as RectTransform;

        float alanGenisligi = 0f;

        if (gorunum != null)
        {
            gorunum.anchorMin = Vector2.zero;
            gorunum.anchorMax = Vector2.one;
            gorunum.offsetMin = new Vector2(ekBoslukSol, ekBoslukAlt);
            gorunum.offsetMax = new Vector2(-ekBoslukSag, -ekBoslukUst);

            RectTransform ust = gorunum.parent as RectTransform;
            if (ust != null) alanGenisligi = ust.rect.width - ekBoslukSol - ekBoslukSag;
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
        float oran = (tasarimBoyu.x > 1f && tasarimBoyu.y > 1f) ? tasarimBoyu.y / tasarimBoyu.x : 1.36f;

        izgara.cellSize = new Vector2(hucre, hucre * oran);
    }

    // Senin kartında 'Rozet_Favori' (yıldız) yoksa şablona ekler. Sadece favori kombinlerde görünür.
    private void RozetHazirla(Vector2 tasarimBoyu)
    {
        if (Bul<Transform>(kartSablonu, "Rozet_Favori") != null) return;
        if (tasarimBoyu.x < 1f || tasarimBoyu.y < 1f) return;
        RozetOlustur(kartSablonu.transform, tasarimBoyu, false);
    }

    // --- SAHNEYE OLUŞTUR (kendi tasarımını yapmak için) ---
    [ContextMenu("Arayüzü Sahneye Oluştur")]
    public void SahneyeOlustur()
    {
        if (icerik != null && kartSablonu != null)
        {
            Debug.Log("Galeri arayüzü zaten sahnede var. Yeni özellikler (filtre, detay, favori) için 'Yeni Öğeleri Sahneye Ekle'yi kullan.");
            return;
        }

        font = FontBul();

        GameObject panel = ArayuzuKur();

        GameObject sablon = KartYapisiOlustur(icerik);
        sablon.name = "KartSablonu";
        kartSablonu = sablon;

        GameObject fb = FiltreBariOlustur(transform);
        filtreBari = fb;
        GameObject dp = DetayPaneliOlustur(transform);
        dp.SetActive(false);
        detayPaneli = dp;
        GameObject sb = SayfaGezgini.BarOlustur(transform, GorunumBul(), IzgaraBul(), font, 90f);

#if UNITY_EDITOR
        UnityEditor.Undo.RegisterCreatedObjectUndo(panel, "Galeri arayuzu olustur");
        UnityEditor.Undo.RegisterCreatedObjectUndo(fb, "Galeri filtre");
        UnityEditor.Undo.RegisterCreatedObjectUndo(dp, "Galeri detay");
        UnityEditor.Undo.RegisterCreatedObjectUndo(sb, "Galeri sayfa bari");
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        Debug.Log("Galeri arayüzü sahneye oluşturuldu. Hierarchy'de Sayfa_Gallery altında GaleriPaneli, FiltreBari, DetayPaneli ve SayfaBari var. DetayPaneli kapalı: düzenlemek için seçip Inspector'dan aç.");
    }

    // Eski sürümle yaptığın galeriye yeni özellikleri (filtre butonları, detay penceresi, favori yıldızı) ekler.
    [ContextMenu("Yeni Öğeleri Sahneye Ekle")]
    public void YeniOgeleriSahneyeEkle()
    {
        font = FontBul();
        List<GameObject> yeniler = new List<GameObject>();

        Transform fb = Bul<Transform>(gameObject, "FiltreBari");
        if (fb == null)
        {
            GameObject g = FiltreBariOlustur(transform);
            filtreBari = g;
            yeniler.Add(g);
        }
        else
        {
            filtreBari = fb.gameObject;
        }

        Transform dp = Bul<Transform>(gameObject, "DetayPaneli");
        if (dp == null)
        {
            GameObject g = DetayPaneliOlustur(transform);
            g.SetActive(false);
            detayPaneli = g;
            yeniler.Add(g);
        }
        else
        {
            detayPaneli = dp.gameObject;

            // Eski detay penceresinde "Resim Olarak Kaydet" butonu yoksa ekle
            if (Bul<Button>(dp.gameObject, "Btn_Resim") == null)
            {
                Button rb = ResimButonuEkle(dp.gameObject);
                if (rb != null) yeniler.Add(rb.gameObject);
            }
        }

        // Sayfa okları yoksa kartların altına ekle
        if (Bul<Transform>(gameObject, SayfaGezgini.BarAdi) == null)
        {
            GameObject sb = SayfaGezgini.BarOlustur(transform, GorunumBul(), IzgaraBul(), font, 90f);
            yeniler.Add(sb);
        }

        if (kartSablonu != null && icerik != null && Bul<Transform>(kartSablonu, "Rozet_Favori") == null)
        {
            Vector2 boy = TasarimKartBoyu();
            if (boy.x > 1f && boy.y > 1f)
            {
                GameObject r = RozetOlustur(kartSablonu.transform, boy, true);
                yeniler.Add(r);
            }
        }

#if UNITY_EDITOR
        for (int i = 0; i < yeniler.Count; i++)
            UnityEditor.Undo.RegisterCreatedObjectUndo(yeniler[i], "Galeri yeni ogeler");
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        Debug.Log("Yeni öğeler eklendi: " + yeniler.Count + " obje. Eksik olanlar eklendi: SayfaBari (◀ 1 / 3 ▶), Btn_Resim (DetayPaneli içinde), FiltreBari, DetayPaneli ve karttaki Rozet_Favori. Hierarchy'de bulup istediğin yere sürükleyebilirsin.");
    }

    // --- ARAYÜZ ---
    private GameObject ArayuzuKur()
    {
        GameObject panel = new GameObject("GaleriPaneli", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(transform, false);
        panel.transform.SetSiblingIndex(0); // Üst bar ve alt menü bunun önünde kalsın

        RectTransform pr = panel.GetComponent<RectTransform>();
        pr.anchorMin = new Vector2(0.5f, 0.5f);
        pr.anchorMax = new Vector2(0.5f, 0.5f);
        pr.sizeDelta = panelBoyutu;
        pr.anchoredPosition = panelKonumu;
        panel.GetComponent<Image>().color = new Color(0.12f, 0.05f, 0.08f, 0.60f);

        // Başlık ve özet
        YaziOlustur(panel.transform, "Baslik", "GALERİM", 46f, Color.white, new Vector2(0f, panelBoyutu.y / 2f - 50f), new Vector2(700f, 70f));
        ozetYazisi = YaziOlustur(panel.transform, "OzetText", "", 26f, altinRengi, new Vector2(0f, panelBoyutu.y / 2f - 100f), new Vector2(900f, 40f));

        // Kaydırma alanı
        GameObject kaydirmaObje = new GameObject("KaydirmaAlani", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        kaydirmaObje.transform.SetParent(panel.transform, false);
        RectTransform kr = kaydirmaObje.GetComponent<RectTransform>();
        kr.anchorMin = Vector2.zero;
        kr.anchorMax = Vector2.one;
        kr.offsetMin = new Vector2(20f, 20f);
        kr.offsetMax = new Vector2(-20f, -140f);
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

        // Galeri boşken görünen yazı
        YaziOlustur(panel.transform, "BosMesaj",
            "Henüz galeriye kaydedilmiş bir kombinin yok.\nPodyumda yarışınca \"Galeriye Kaydet\" butonuna bas.",
            34f, Color.white, new Vector2(0f, -40f), new Vector2(1000f, 160f));
        bosMesaj = panel.transform.Find("BosMesaj").gameObject;

        return panel;
    }

    // Kart yapısı: KonseptAdi, Parca_Ust, Parca_Alt, Parca_Ayakkabi, Parca_Aksesuar, OyYuzdesi, Durum, Rozet_Favori.
    // Bu isimleri değiştirme.
    private GameObject KartYapisiOlustur(Transform ebeveyn)
    {
        GameObject kart = new GameObject("Kart", typeof(RectTransform), typeof(Image));
        kart.transform.SetParent(ebeveyn, false);
        kart.GetComponent<Image>().color = kartRengi;

        YaziOlustur(kart.transform, "KonseptAdi", "Konsept Adı", 30f, Color.white, new Vector2(0f, 185f), new Vector2(240f, 44f));

        ParcaOlustur(kart.transform, "Parca_Ust", new Vector2(0f, 95f), new Vector2(180f, 130f));
        ParcaOlustur(kart.transform, "Parca_Alt", new Vector2(0f, -40f), new Vector2(180f, 130f));
        ParcaOlustur(kart.transform, "Parca_Ayakkabi", new Vector2(-65f, -134f), new Vector2(90f, 50f));
        ParcaOlustur(kart.transform, "Parca_Aksesuar", new Vector2(65f, -134f), new Vector2(90f, 50f));

        YaziOlustur(kart.transform, "OyYuzdesi", "Kazanma Oranı: %60", 24f, Color.white, new Vector2(0f, -176f), new Vector2(300f, 32f));
        YaziOlustur(kart.transform, "Durum", "KAZANDIN", 26f, kazanRengi, new Vector2(0f, -207f), new Vector2(300f, 28f));

        RozetOlustur(kart.transform, new Vector2(330f, 450f), false);

        return kart;
    }

    private void ParcaOlustur(Transform ebeveyn, string ad, Vector2 konum, Vector2 olcu)
    {
        GameObject go = new GameObject(ad, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(ebeveyn, false);

        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = konum;
        r.sizeDelta = olcu;

        Image i = go.GetComponent<Image>();
        i.preserveAspect = true;
        i.raycastTarget = false;
        i.color = yuvaRengi; // Soluk kutu = parçanın duracağı yer. Oyunda kıyafet tam görünür.
    }

    // Kartın sağ üst köşesindeki favori yıldızı
    private GameObject RozetOlustur(Transform kart, Vector2 kartBoyu, bool gorunur)
    {
        GameObject go = new GameObject("Rozet_Favori", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(kart, false);

        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(50f, 50f);
        r.anchoredPosition = new Vector2(kartBoyu.x / 2f - 40f, kartBoyu.y / 2f - 50f);

        Image i = go.GetComponent<Image>();
        i.sprite = YildizSpriteUret();
        i.color = altinRengi;
        i.preserveAspect = true;
        i.raycastTarget = false;

        go.SetActive(gorunur);
        return go;
    }

    // --- FİLTRE ---
    private void FiltreBariniHazirla()
    {
        if (filtreBari == null)
        {
            Transform t = Bul<Transform>(gameObject, "FiltreBari");
            if (t != null) filtreBari = t.gameObject;
        }
        if (filtreBari == null) filtreBari = FiltreBariOlustur(transform);

        for (int i = 0; i < 4; i++)
        {
            Button b = Bul<Button>(filtreBari, filtreAdlari[i]);
            filtreButonlari[i] = b;
            if (b == null) continue;

            Image im = b.GetComponent<Image>();
            filtreAsilRenkleri[i] = (im != null) ? im.color : Color.white;

            int secilen = i;
            Baglan(b, () => FiltreSec(secilen));
        }
    }

    // Sağ kenarda dikey 4 buton. Yerini ve görünüşünü sahnede değiştirebilirsin.
    private GameObject FiltreBariOlustur(Transform ebeveyn)
    {
        GameObject kok = new GameObject("FiltreBari", typeof(RectTransform));
        kok.transform.SetParent(ebeveyn, false);

        RectTransform r = kok.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(830f, 20f);
        r.sizeDelta = new Vector2(200f, 300f);

        for (int i = 0; i < 4; i++)
        {
            ButonOlustur(kok.transform, filtreAdlari[i], filtreYazilari[i], new Vector2(0f, 112f - i * 75f), new Vector2(200f, 62f), 22f);
        }
        return kok;
    }

    private void FiltreSec(int filtre)
    {
        aktifFiltre = filtre;
        FiltreRenkleriniGuncelle();
        Yenile(true);
    }

    // Seçili filtre butonu biraz büyük ve parlak, diğerleri biraz koyu görünür
    private void FiltreRenkleriniGuncelle()
    {
        for (int i = 0; i < 4; i++)
        {
            Button b = filtreButonlari[i];
            if (b == null) continue;

            bool aktif = (i == aktifFiltre);
            b.transform.localScale = aktif ? new Vector3(1.08f, 1.08f, 1f) : Vector3.one;

            Image im = b.GetComponent<Image>();
            if (im != null)
            {
                Color asil = filtreAsilRenkleri[i];
                float k = aktif ? 1f : 0.7f;
                im.color = new Color(asil.r * k, asil.g * k, asil.b * k, asil.a);
            }
        }
    }

    private bool FiltreUygunMu(GaleriKaydi k)
    {
        switch (aktifFiltre)
        {
            case 1: return k.kazandi;
            case 2: return !k.kazandi;
            case 3: return k.favori;
            default: return true;
        }
    }

    // --- DETAY PENCERESİ ---
    private void DetayPaneliniHazirla()
    {
        if (detayPaneli == null)
        {
            Transform t = Bul<Transform>(gameObject, "DetayPaneli");
            if (t != null)
            {
                detayPaneli = t.gameObject;
                detayOzel = true;
            }
        }
        else
        {
            detayOzel = true;
        }

        if (detayPaneli == null)
        {
            detayPaneli = DetayPaneliOlustur(transform);
            detayOzel = false;
        }

        GameObject dp = detayPaneli;

        detayAd = Bul<TextMeshProUGUI>(dp, "DetayKonseptAdi");
        detayOran = Bul<TextMeshProUGUI>(dp, "DetayKazanma");
        detayDurum = Bul<TextMeshProUGUI>(dp, "DetayDurum");
        detayTarih = Bul<TextMeshProUGUI>(dp, "DetayTarih");
        for (int i = 0; i < 4; i++) detayParcalar[i] = Bul<Image>(dp, detayParcaAdlari[i]);

        Button favori = Bul<Button>(dp, "Btn_Favori");
        Button sil = Bul<Button>(dp, "Btn_Sil");
        Button kapat = Bul<Button>(dp, "Btn_Kapat");
        Button resim = Bul<Button>(dp, "Btn_Resim");
        if (resim == null) resim = ResimButonuEkle(dp); // Sahnede yoksa kendisi ekler

        detayFavoriYazisi = (favori != null) ? favori.GetComponentInChildren<TextMeshProUGUI>(true) : null;
        detaySilYazisi = (sil != null) ? sil.GetComponentInChildren<TextMeshProUGUI>(true) : null;
        if (detaySilYazisi != null) silYazisiIlk = detaySilYazisi.text;

        Baglan(favori, FavoriDegistir);
        Baglan(sil, SilTikla);
        Baglan(kapat, DetayKapat);
        Baglan(resim, ResimKaydet);

        dp.SetActive(false);
    }

    // "Resim Olarak Kaydet" butonu yoksa yapar. Senin "Kapat" butonun varsa onun görünüşünü kopyalar,
    // Kapat'ın hemen altına koyar. Sonra sahnede istediğin yere sürükleyebilirsin.
    private Button ResimButonuEkle(GameObject dp)
    {
        Button kapat = Bul<Button>(dp, "Btn_Kapat");
        if (kapat != null)
        {
            RectTransform kr = kapat.GetComponent<RectTransform>();
            GameObject kopya = Instantiate(kapat.gameObject, kapat.transform.parent, false);
            kopya.name = "Btn_Resim";

            RectTransform r = kopya.GetComponent<RectTransform>();
            float yeniYukseklik = 52f;
            r.sizeDelta = new Vector2(kr.sizeDelta.x, yeniYukseklik);
            r.anchoredPosition = kr.anchoredPosition + new Vector2(0f, -(kr.sizeDelta.y * 0.5f + 4f + yeniYukseklik * 0.5f));

            TextMeshProUGUI etiket = kopya.GetComponentInChildren<TextMeshProUGUI>(true);
            if (etiket != null) etiket.text = "RESİM OLARAK KAYDET";

            return kopya.GetComponent<Button>();
        }

        Transform pencere = Bul<Transform>(dp, "Pencere");
        Transform ebeveyn = (pencere != null) ? pencere : dp.transform;
        return ButonOlustur(ebeveyn, "Btn_Resim", "RESİM OLARAK KAYDET", new Vector2(250f, -300f), new Vector2(400f, 52f), 26f);
    }

    // Ekranı karartan arka plan + ortada pencere. Sol: kombin, sağ: bilgiler ve butonlar.
    private GameObject DetayPaneliOlustur(Transform ebeveyn)
    {
        GameObject kok = new GameObject("DetayPaneli", typeof(RectTransform), typeof(Image));
        kok.transform.SetParent(ebeveyn, false);

        RectTransform kr = kok.GetComponent<RectTransform>();
        kr.anchorMin = Vector2.zero;
        kr.anchorMax = Vector2.one;
        kr.offsetMin = Vector2.zero;
        kr.offsetMax = Vector2.zero;
        kok.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f); // Arkadaki butonlara tıklanmasın

        GameObject pencere = new GameObject("Pencere", typeof(RectTransform), typeof(Image));
        pencere.transform.SetParent(kok.transform, false);
        RectTransform pr = pencere.GetComponent<RectTransform>();
        pr.anchorMin = new Vector2(0.5f, 0.5f);
        pr.anchorMax = new Vector2(0.5f, 0.5f);
        pr.anchoredPosition = Vector2.zero;
        pr.sizeDelta = new Vector2(1000f, 660f);
        pencere.GetComponent<Image>().color = new Color(0.25f, 0.12f, 0.16f, 0.98f);

        // Sol taraf: kombin
        ParcaOlustur(pencere.transform, "Detay_Ust", new Vector2(-250f, 150f), new Vector2(320f, 200f));
        ParcaOlustur(pencere.transform, "Detay_Alt", new Vector2(-250f, -60f), new Vector2(320f, 210f));
        ParcaOlustur(pencere.transform, "Detay_Ayakkabi", new Vector2(-330f, -250f), new Vector2(130f, 90f));
        ParcaOlustur(pencere.transform, "Detay_Aksesuar", new Vector2(-170f, -250f), new Vector2(130f, 90f));

        // Sağ taraf: bilgiler
        YaziOlustur(pencere.transform, "DetayKonseptAdi", "Konsept Adı", 46f, Color.white, new Vector2(250f, 235f), new Vector2(440f, 70f));
        YaziOlustur(pencere.transform, "DetayKazanma", "Kazanma Oranı: %60", 32f, Color.white, new Vector2(250f, 150f), new Vector2(440f, 50f));
        YaziOlustur(pencere.transform, "DetayDurum", "KAZANDIN", 36f, kazanRengi, new Vector2(250f, 90f), new Vector2(440f, 50f));
        YaziOlustur(pencere.transform, "DetayTarih", "Tarih: 26.12.2026 15:30", 26f, new Color(0.85f, 0.75f, 0.78f, 1f), new Vector2(250f, 35f), new Vector2(440f, 40f));

        // Sağ taraf: butonlar
        ButonOlustur(pencere.transform, "Btn_Favori", "FAVORİYE EKLE", new Vector2(250f, -45f), new Vector2(400f, 66f), 28f);
        ButonOlustur(pencere.transform, "Btn_Resim", "RESİM OLARAK KAYDET", new Vector2(250f, -125f), new Vector2(400f, 66f), 28f);
        ButonOlustur(pencere.transform, "Btn_Sil", "SİL", new Vector2(250f, -205f), new Vector2(400f, 66f), 28f);
        ButonOlustur(pencere.transform, "Btn_Kapat", "KAPAT", new Vector2(250f, -285f), new Vector2(400f, 66f), 28f);

        return kok;
    }

    private void DetayAc(GaleriKaydi kayit)
    {
        if (detayPaneli == null || kayit == null) return;

        seciliKayit = kayit;
        SilOnayiniSifirla();
        DetayiDoldur();

        detayPaneli.SetActive(true);
        detayPaneli.transform.SetAsLastSibling(); // Her şeyin önünde görünsün
    }

    private void DetayiDoldur()
    {
        if (seciliKayit == null) return;
        VeriYoneticisi v = VeriYoneticisi.Instance;

        if (detayAd != null) detayAd.text = string.IsNullOrEmpty(seciliKayit.konseptAdi) ? "Konsept" : seciliKayit.konseptAdi;
        if (detayOran != null) detayOran.text = "Kazanma Oranı: %" + seciliKayit.oyYuzdesi;
        if (detayDurum != null)
        {
            detayDurum.text = seciliKayit.kazandi ? "KAZANDIN" : "KAYBETTİN";
            if (!detayOzel) detayDurum.color = seciliKayit.kazandi ? kazanRengi : kaybetRengi;
        }
        if (detayTarih != null) detayTarih.text = string.IsNullOrEmpty(seciliKayit.tarih) ? "" : "Tarih: " + seciliKayit.tarih;

        for (int i = 0; i < 4; i++)
        {
            Image resim = detayParcalar[i];
            if (resim == null) continue;

            Sprite sp = (v != null) ? v.GaleriSpriteYukle(seciliKayit, i) : null;
            ParcayiGoster(resim, sp);
        }

        FavoriYazisiniGuncelle();
    }

    private void FavoriYazisiniGuncelle()
    {
        if (detayFavoriYazisi == null || seciliKayit == null) return;
        detayFavoriYazisi.text = seciliKayit.favori ? "FAVORİDEN ÇIKAR" : "FAVORİYE EKLE";
    }

    private void DetayKapat()
    {
        SilOnayiniSifirla();
        seciliKayit = null;
        if (detayPaneli != null) detayPaneli.SetActive(false);
    }

    private void FavoriDegistir()
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v == null || seciliKayit == null) return;

        v.GaleriFavoriDegistir(seciliKayit);
        FavoriYazisiniGuncelle();
        v.BildirimGonder(seciliKayit.favori ? "Favorilere eklendi." : "Favorilerden çıkarıldı.");
        Yenile(false);
    }

    // Silmek için iki kere basmak gerekir. İlk basışta uyarır, 3 saniye içinde tekrar basılmazsa vazgeçer.
    private void SilTikla()
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v == null || seciliKayit == null) return;

        if (!silOnayBekliyor)
        {
            silOnayBekliyor = true;
            if (detaySilYazisi != null) detaySilYazisi.text = "EMİN MİSİN? TEKRAR BAS";
            v.BildirimGonder("Silmek için tekrar bas.");
            if (silZamanlayici != null) StopCoroutine(silZamanlayici);
            silZamanlayici = StartCoroutine(SilOnayiniBekle());
            return;
        }

        GaleriKaydi silinecek = seciliKayit;
        DetayKapat();
        v.GaleriSil(silinecek);
        v.BildirimGonder("Kombin silindi.");
        Yenile(false);
    }

    private IEnumerator SilOnayiniBekle()
    {
        yield return new WaitForSeconds(3f);
        silZamanlayici = null;
        SilOnayiniSifirla();
    }

    private void SilOnayiniSifirla()
    {
        if (silZamanlayici != null)
        {
            StopCoroutine(silZamanlayici);
            silZamanlayici = null;
        }
        silOnayBekliyor = false;
        if (detaySilYazisi != null) detaySilYazisi.text = silYazisiIlk;
    }

    // --- RESİM OLARAK KAYDET ---
    // Kombinin parçalarını tek bir PNG'de birleştirir, Resimler > Sihirli Podyum klasörüne yazar.
    private void ResimKaydet()
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v == null || seciliKayit == null) return;

        Sprite[] parcalar = new Sprite[4];
        bool hicVarMi = false;
        for (int i = 0; i < 4; i++)
        {
            parcalar[i] = v.GaleriSpriteYukle(seciliKayit, i);
            if (parcalar[i] != null) hicVarMi = true;
        }

        if (!hicVarMi)
        {
            v.BildirimGonder("Bu kombinde kaydedilecek resim yok.");
            return;
        }

        try
        {
            Texture2D resim = KombinResminiOlustur(parcalar);
            byte[] png = resim.EncodeToPNG();
            Destroy(resim);

            string klasor = System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyPictures);
            if (string.IsNullOrEmpty(klasor)) klasor = Application.persistentDataPath;
            klasor = System.IO.Path.Combine(klasor, "Sihirli Podyum");
            System.IO.Directory.CreateDirectory(klasor);

            string dosyaAdi = "Kombin_" + DosyaAdiTemizle(seciliKayit.konseptAdi) + "_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png";
            string yol = System.IO.Path.Combine(klasor, dosyaAdi);
            System.IO.File.WriteAllBytes(yol, png);

            Debug.Log("Kombin resmi kaydedildi: " + yol);
            v.BildirimGonder("Resim kaydedildi: Resimler > Sihirli Podyum");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Kombin resmi kaydedilemedi: " + e.Message);
            v.BildirimGonder("Resim kaydedilemedi.");
        }
    }

    private string DosyaAdiTemizle(string ad)
    {
        if (string.IsNullOrEmpty(ad)) return "Konsept";

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i < ad.Length; i++)
        {
            char c = ad[i];
            if (char.IsLetterOrDigit(c)) sb.Append(c);
            else if (c == ' ' || c == '-' || c == '_') sb.Append('_');
        }

        string sonuc = sb.ToString();
        if (sonuc.Length > 30) sonuc = sonuc.Substring(0, 30);
        return (sonuc.Length == 0) ? "Konsept" : sonuc;
    }

    // Üst, alt, ayakkabı ve aksesuarı güzel bir arka plan üstüne dizer (1080 piksel genişlik).
    private Texture2D KombinResminiOlustur(Sprite[] parcalar)
    {
        const int GEN = 1080;
        const int KENAR = 60;
        const int UST_Y = 560;
        const int ALT_Y = 560;
        const int KUCUK_Y = 210;
        const int ARA = 20;

        bool kucukVar = (parcalar[2] != null || parcalar[3] != null);
        int yuk = KENAR + UST_Y + ALT_Y + (kucukVar ? ARA + KUCUK_Y : 0) + KENAR;

        Color32[] piksel = new Color32[GEN * yuk];

        // Arka plan: yukarısı biraz açık, aşağısı koyu şarap rengi
        for (int y = 0; y < yuk; y++)
        {
            float t = y / (float)(yuk - 1); // 0 = en alt, 1 = en üst
            Color32 renk = new Color32(
                (byte)(255f * Mathf.Lerp(0.15f, 0.31f, t)),
                (byte)(255f * Mathf.Lerp(0.06f, 0.14f, t)),
                (byte)(255f * Mathf.Lerp(0.10f, 0.20f, t)),
                255);
            for (int x = 0; x < GEN; x++) piksel[y * GEN + x] = renk;
        }

        // Altın çerçeve
        Color32 altin = new Color32(217, 168, 92, 255);
        for (int y = 0; y < yuk; y++)
        {
            for (int x = 0; x < GEN; x++)
            {
                int soldan = Mathf.Min(x, GEN - 1 - x);
                int ustten = Mathf.Min(y, yuk - 1 - y);
                int uzaklik = Mathf.Min(soldan, ustten);
                if (uzaklik >= 22 && uzaklik < 28) piksel[y * GEN + x] = altin;
            }
        }

        int kutuGen = 760;
        int kutuX = (GEN - kutuGen) / 2;
        ParcaCiz(piksel, GEN, yuk, parcalar[0], kutuX, KENAR, kutuGen, UST_Y);
        ParcaCiz(piksel, GEN, yuk, parcalar[1], kutuX, KENAR + UST_Y, kutuGen, ALT_Y);

        if (kucukVar)
        {
            int kucukGen = 420;
            int kucukTop = KENAR + UST_Y + ALT_Y + ARA;
            bool ikisiVar = (parcalar[2] != null && parcalar[3] != null);
            int solX = ikisiVar ? 100 : (GEN - kucukGen) / 2;
            int sagX = ikisiVar ? GEN - 100 - kucukGen : (GEN - kucukGen) / 2;
            ParcaCiz(piksel, GEN, yuk, parcalar[2], solX, kucukTop, kucukGen, KUCUK_Y);
            ParcaCiz(piksel, GEN, yuk, parcalar[3], sagX, kucukTop, kucukGen, KUCUK_Y);
        }

        Texture2D tex = new Texture2D(GEN, yuk, TextureFormat.RGBA32, false);
        tex.SetPixels32(piksel);
        tex.Apply(false, false);
        return tex;
    }

    // Parçayı kutunun içine (oranını bozmadan, ortalayarak) yerleştirir.
    // Kutu konumu: sol üst köşe (ustten saydığımız piksel).
    private void ParcaCiz(Color32[] hedef, int hedefGen, int hedefYuk, Sprite sp, int kutuX, int kutuUst, int kutuGen, int kutuYuk)
    {
        if (sp == null || sp.texture == null) return;

        Texture2D kaynak = sp.texture;
        int kg = kaynak.width;
        int ky = kaynak.height;
        if (kg < 2 || ky < 2) return;

        Color32[] k = kaynak.GetPixels32(); // Alttan yukarı sıralı

        float olcek = Mathf.Min(kutuGen / (float)kg, kutuYuk / (float)ky);
        int cg = Mathf.Max(1, Mathf.RoundToInt(kg * olcek));
        int cy = Mathf.Max(1, Mathf.RoundToInt(ky * olcek));
        int ox = kutuX + (kutuGen - cg) / 2;
        int oUst = kutuUst + (kutuYuk - cy) / 2;

        float[] ofset = { 0.25f, 0.75f };

        for (int dy = 0; dy < cy; dy++)
        {
            int hy = hedefYuk - 1 - (oUst + dy); // Hedefte alttan sayılan satır
            if (hy < 0 || hy >= hedefYuk) continue;

            for (int dx = 0; dx < cg; dx++)
            {
                int hx = ox + dx;
                if (hx < 0 || hx >= hedefGen) continue;

                float r = 0f, g = 0f, b = 0f, a = 0f;
                for (int sy = 0; sy < 2; sy++)
                {
                    for (int sx = 0; sx < 2; sx++)
                    {
                        float u = (dx + ofset[sx]) / cg * kg - 0.5f;
                        float w = ky - (dy + ofset[sy]) / cy * ky - 0.5f;
                        Orneklem(k, kg, ky, u, w, ref r, ref g, ref b, ref a);
                    }
                }
                r *= 0.25f; g *= 0.25f; b *= 0.25f; a *= 0.25f; // 4 örneğin ortalaması (a: 0-1, r,g,b: 0-255 ön çarpımlı)

                if (a <= 0.001f) continue;

                int ix = hy * hedefGen + hx;
                Color32 zemin = hedef[ix];
                float ters = 1f - a;
                hedef[ix] = new Color32(
                    (byte)Mathf.Clamp(Mathf.RoundToInt(r + zemin.r * ters), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(g + zemin.g * ters), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(b + zemin.b * ters), 0, 255),
                    255);
            }
        }
    }

    // Kaynak resimden iki yöne yumuşatılmış (bilinear) renk örneği alır.
    // Saydam kenarlarda koyu çizgi çıkmasın diye renkler saydamlıkla çarpılmış toplanır.
    private void Orneklem(Color32[] k, int kg, int ky, float u, float w, ref float r, ref float g, ref float b, ref float a)
    {
        float fu = Mathf.Floor(u);
        float fw = Mathf.Floor(w);
        float tx = u - fu;
        float ty = w - fw;

        int x0 = Mathf.Clamp((int)fu, 0, kg - 1);
        int x1 = Mathf.Clamp((int)fu + 1, 0, kg - 1);
        int y0 = Mathf.Clamp((int)fw, 0, ky - 1);
        int y1 = Mathf.Clamp((int)fw + 1, 0, ky - 1);

        Color32 c00 = k[y0 * kg + x0];
        Color32 c10 = k[y0 * kg + x1];
        Color32 c01 = k[y1 * kg + x0];
        Color32 c11 = k[y1 * kg + x1];

        float w00 = (1f - tx) * (1f - ty);
        float w10 = tx * (1f - ty);
        float w01 = (1f - tx) * ty;
        float w11 = tx * ty;

        float a00 = c00.a / 255f, a10 = c10.a / 255f, a01 = c01.a / 255f, a11 = c11.a / 255f;

        a += a00 * w00 + a10 * w10 + a01 * w01 + a11 * w11;
        r += c00.r * a00 * w00 + c10.r * a10 * w10 + c01.r * a01 * w01 + c11.r * a11 * w11;
        g += c00.g * a00 * w00 + c10.g * a10 * w10 + c01.g * a01 * w01 + c11.g * a11 * w11;
        b += c00.b * a00 * w00 + c10.b * a10 * w10 + c01.b * a01 * w01 + c11.b * a11 * w11;
    }

    // --- KARTLAR ---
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

        VeriYoneticisi v = VeriYoneticisi.Instance;

        // En yeni kayıt en başta görünsün
        List<GaleriKaydi> hepsi = new List<GaleriKaydi>();
        if (v != null && v.GaleriListesi != null)
        {
            for (int i = v.GaleriListesi.Count - 1; i >= 0; i--)
            {
                if (v.GaleriListesi[i] != null) hepsi.Add(v.GaleriListesi[i]);
            }
        }

        List<GaleriKaydi> gorunen = new List<GaleriKaydi>();
        int galibiyet = 0;
        int rekor = 0;
        for (int i = 0; i < hepsi.Count; i++)
        {
            if (hepsi[i].kazandi) galibiyet++;
            if (hepsi[i].oyYuzdesi > rekor) rekor = hepsi[i].oyYuzdesi;
            if (FiltreUygunMu(hepsi[i])) gorunen.Add(hepsi[i]);
        }

        if (ozetYazisi != null)
        {
            ozetYazisi.text = (hepsi.Count == 0)
                ? ""
                : hepsi.Count + " kombin  •  " + galibiyet + " galibiyet  •  Rekor %" + rekor;
        }

        if (bosMesaj != null)
        {
            bosMesaj.SetActive(gorunen.Count == 0);
            if (bosMesajYazisi != null)
            {
                bosMesajYazisi.text = (hepsi.Count == 0) ? bosMesajIlkMetin : "Bu filtreye uyan kombin yok.";
            }
        }

        // Sayfalama: ekrana kaç kart sığıyorsa bir sayfada o kadarı görünür
        gezgin.sayfaBoyu = SayfaGezgini.SayfaBoyuHesapla(GorunumBul(), IzgaraBul());
        if (basaDon) gezgin.sayfa = 0;
        int ilk = gezgin.Guncelle(gorunen.Count);
        int son = Mathf.Min(gorunen.Count, ilk + gezgin.sayfaBoyu);

        for (int i = ilk; i < son; i++)
        {
            KartOlustur(gorunen[i]);
        }

        if (basaDon && kaydirma != null) kaydirma.verticalNormalizedPosition = 1f;
    }

    private void KartOlustur(GaleriKaydi kayit)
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

        kart.name = "Kart_" + kayit.id;
        KartDoldur(kart, kayit);

        // Karta tıklayınca detay açılır
        Button b = kart.GetComponent<Button>();
        if (b == null) b = kart.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        Image kartResmi = kart.GetComponent<Image>();
        if (kartResmi != null)
        {
            kartResmi.raycastTarget = true;
            b.targetGraphic = kartResmi;
        }
        GaleriKaydi tiklanan = kayit;
        Baglan(b, () => DetayAc(tiklanan));
    }

    private void KartDoldur(GameObject kart, GaleriKaydi kayit)
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;

        TextMeshProUGUI ad = Bul<TextMeshProUGUI>(kart, "KonseptAdi");
        if (ad != null) ad.text = string.IsNullOrEmpty(kayit.konseptAdi) ? "Konsept" : kayit.konseptAdi;

        TextMeshProUGUI oy = Bul<TextMeshProUGUI>(kart, "OyYuzdesi");
        if (oy != null) oy.text = "Kazanma Oranı: %" + kayit.oyYuzdesi;

        TextMeshProUGUI durum = Bul<TextMeshProUGUI>(kart, "Durum");
        if (durum != null)
        {
            durum.text = kayit.kazandi ? "KAZANDIN" : "KAYBETTİN";
            if (!ozelTasarim) durum.color = kayit.kazandi ? kazanRengi : kaybetRengi;
        }

        Transform rozet = Bul<Transform>(kart, "Rozet_Favori");
        if (rozet != null) rozet.gameObject.SetActive(kayit.favori);

        for (int i = 0; i < parcaAdlari.Length; i++)
        {
            Image resim = Bul<Image>(kart, parcaAdlari[i]);
            if (resim == null) continue;

            Sprite sp = (v != null) ? v.GaleriSpriteYukle(kayit, i) : null;
            ParcayiGoster(resim, sp);
        }
    }

    // Parça varsa resmi koyar, yoksa gizler
    private void ParcayiGoster(Image resim, Sprite sp)
    {
        if (sp != null)
        {
            resim.enabled = true;
            resim.sprite = sp;
            resim.preserveAspect = true;
            resim.raycastTarget = false;
            Color c = resim.color; // Örnek kartta soluk olan yuva oyunda tam görünsün
            c.r = 1f; c.g = 1f; c.b = 1f; c.a = 1f;
            resim.color = c;
        }
        else
        {
            resim.enabled = false; // Bu kombinde olmayan parça görünmesin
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

    // Butonun daha önce Inspector'dan bağlanmış çağrılarını kapatır, kendi çağrımızı ekler
    private void Baglan(Button b, UnityAction aksiyon)
    {
        if (b == null) return;

        int adet = b.onClick.GetPersistentEventCount();
        for (int i = 0; i < adet; i++)
        {
            b.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
        }
        b.onClick.RemoveAllListeners();
        b.onClick.AddListener(aksiyon);
    }

    private TextMeshProUGUI YaziOlustur(Transform ebeveyn, string ad, string metin, float boyut, Color renk, Vector2 konum, Vector2 olcu)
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
        t.enableAutoSizing = true;           // Uzun yazı kutuya sığsın diye küçülür
        t.fontSizeMax = boyut;
        t.fontSizeMin = Mathf.Max(8f, boyut * 0.4f);
        t.alignment = TextAlignmentOptions.Center;
        t.color = renk;
        t.raycastTarget = false;
        t.text = metin;
        return t;
    }

    private Button ButonOlustur(Transform ebeveyn, string ad, string yazi, Vector2 konum, Vector2 olcu, float yaziBoyutu)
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
        yr.offsetMin = new Vector2(8f, 4f);
        yr.offsetMax = new Vector2(-8f, -4f);

        TextMeshProUGUI etiket = yaziObje.AddComponent<TextMeshProUGUI>();
        if (font != null) etiket.font = font;
        etiket.fontSize = yaziBoyutu;
        etiket.enableAutoSizing = true;
        etiket.fontSizeMax = yaziBoyutu;
        etiket.fontSizeMin = Mathf.Max(8f, yaziBoyutu * 0.4f);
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

    // Yıldız resmini kodla çizer (yazı tipinde ★ işareti olmasa da çalışsın diye)
    private static Sprite YildizSpriteUret()
    {
        if (yildizSprite != null) return yildizSprite;

        const int N = 64;
        Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Vector2[] nokta = new Vector2[10];
        float disYaricap = 30f;
        float icYaricap = 12.5f;
        for (int i = 0; i < 10; i++)
        {
            float aci = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float yaricap = (i % 2 == 0) ? disYaricap : icYaricap;
            nokta[i] = new Vector2(32f + Mathf.Cos(aci) * yaricap, 31f + Mathf.Sin(aci) * yaricap);
        }

        Color32[] pikseller = new Color32[N * N];
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                int icerideki = 0;
                for (int sy = 0; sy < 3; sy++)
                {
                    for (int sx = 0; sx < 3; sx++)
                    {
                        Vector2 q = new Vector2(x + (sx + 0.5f) / 3f, y + (sy + 0.5f) / 3f);
                        if (NoktaIcinde(nokta, q)) icerideki++;
                    }
                }
                byte alfa = (byte)(255 * icerideki / 9);
                pikseller[y * N + x] = new Color32(255, 255, 255, alfa);
            }
        }

        tex.SetPixels32(pikseller);
        tex.Apply(false, false);

        yildizSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        return yildizSprite;
    }

    private static bool NoktaIcinde(Vector2[] cokgen, Vector2 q)
    {
        bool icinde = false;
        for (int i = 0, j = cokgen.Length - 1; i < cokgen.Length; j = i++)
        {
            bool aralikta = (cokgen[i].y > q.y) != (cokgen[j].y > q.y);
            if (aralikta)
            {
                float kesisimX = (cokgen[j].x - cokgen[i].x) * (q.y - cokgen[i].y) / (cokgen[j].y - cokgen[i].y) + cokgen[i].x;
                if (q.x < kesisimX) icinde = !icinde;
            }
        }
        return icinde;
    }
}