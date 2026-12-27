using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Oyunun ilk açılan sayfası (Sayfa_Giris): arka plan, logo, yükleme çubuğu ve "BAŞLAMAK İÇİN DOKUN".
//
// Arayüz iki şekilde çalışır:
//  - Sahnede "GirisCanvas" objesi VARSA (Inspector'da bu script'in ⋮ menüsünden "Arayüzü Sahneye Kur" ile yapılır)
//    onu kullanır. Böylece Scene ve Game sekmesinde görürsün ve elinle sürükleyip düzenleyebilirsin.
//  - YOKSA oyun açılınca aynı arayüzü kodla kurar.
//  Objelerin ADLARINI değiştirme, script onları adından bulur.
//
// Yükleme çubuğu dolarken Home sahnesi arka planda hazırlanır. Dolunca çubuk gider, "BAŞLAMAK İÇİN DOKUN"
// levhası çıkar; ekrana dokununca Home açılır.
//
// Sağ üstteki üç düğme: Nasıl Oynanır (?), Ses, Ayarlar.
// Görseller: Assets/Resources/Giris klasöründe.
public class GirisEkrani : MonoBehaviour
{
    [Header("Dokununca açılacak sahne")]
    public string homeSahneAdi = "Sayfa_Home";

    [Header("Yükleme çubuğu en az kaç saniye görünsün")]
    public float enAzYuklemeSuresi = 2.6f;

    private static readonly string[] Ipuclari =
    {
        "İpucu: Seviye atladıkça yeni kıyafetler açılır.",
        "İpucu: Her gün hediyeler kısmından bir kıyafet kazan.",
        "İpucu: Konsepte uygun renkler podyumda daha çok oy getirir.",
        "İpucu: Günlük görevleri tamamlayıp altın ve XP topla.",
        "İpucu: Beğendiğin kombinleri galeriye kaydet."
    };

    private RectTransform kok;
    private RectTransform logo;
    private RectTransform levha;
    private RectTransform cubukKok;
    private Image dolgu;
    private TextMeshProUGUI durumYazisi;
    private Button dokunAlani;
    private Image sesIkonu;
    private Image sesKesigi;
    private Image solukluk;
    private PencereGorunumu yardim;
    private PencereGorunumu ayarlar;

    private Image[] yildizlar;
    private float[] yildizFazi;
    private float[] yildizHizi;
    private float[] yildizBoyu;

    private AsyncOperation sahneIslemi;
    private bool hazir = false;
    private bool baslatildi = false;
    private float hazirZamani = 0f;
    private int ipucuSirasi = 0;
    private float ipucuSayaci = 0f;
    private string hataMetni = "";
    private float yuzde = 0f;
    private int sonYuzde = -1;
    private int sonIpucu = -1;

    private const float LOGO_Y = 235f;
    private Vector2 logoBaslangic = new Vector2(0f, LOGO_Y);

    void Awake()
    {
        Time.timeScale = 1f;
        OyunAyarlari.Uygula();
        EventSistemiHazirla();

        // Sahnede hazır arayüz yoksa kodla kur
        if (transform.Find("GirisCanvas") == null) ArayuzuKur();
        Baglan();
    }

    void Start()
    {
        StartCoroutine(Yukle());
    }

    // --- YÜKLEME ---
    private IEnumerator Yukle()
    {
        ipucuSirasi = Random.Range(0, Ipuclari.Length);
        YuzdeyiYaz(0f);

        // Oyun görsellerini önceden belleğe al
        ResourceRequest katalog = Resources.LoadAsync<KiyafetKatalogu>("KiyafetKatalogu");
        while (!katalog.isDone) yield return null;

        Resources.LoadAll<Sprite>("UI_Hazir");
        yield return null;

        // Home sahnesini arka planda hazırla, ama dokunana kadar açma
        sahneIslemi = SceneManager.LoadSceneAsync(homeSahneAdi);
        if (sahneIslemi == null)
        {
            hataMetni = homeSahneAdi + " sahnesi bulunamadı. File > Build Profiles (Build Settings) listesine ekle.";
            if (durumYazisi != null) durumYazisi.text = hataMetni;
            yield break;
        }
        sahneIslemi.allowSceneActivation = false;

        float gecen = 0f;
        float gosterilen = 0f;
        while (true)
        {
            gecen += Time.unscaledDeltaTime;
            float gercek = Mathf.Clamp01(sahneIslemi.progress / 0.9f);
            float sureOrani = Mathf.Clamp01(gecen / Mathf.Max(0.1f, enAzYuklemeSuresi));
            float hedef = Mathf.Min(gercek, sureOrani);   // İkisi de bitince çubuk dolar

            gosterilen = Mathf.MoveTowards(gosterilen, hedef, Time.unscaledDeltaTime * 0.8f);
            YuzdeyiYaz(gosterilen);

            if (gosterilen >= 0.999f) break;
            yield return null;
        }

        yield return new WaitForSecondsRealtime(0.25f);

        // Çubuk gider, "BAŞLAMAK İÇİN DOKUN" çıkar
        if (cubukKok != null) cubukKok.gameObject.SetActive(false);
        if (durumYazisi != null) durumYazisi.gameObject.SetActive(false);
        if (levha != null)
        {
            levha.gameObject.SetActive(true);
            levha.localScale = Vector3.zero;
        }
        hazirZamani = Time.unscaledTime;
        if (dokunAlani != null) dokunAlani.interactable = true;
        hazir = true;
    }

    private void YuzdeyiYaz(float oran)
    {
        yuzde = oran;
        if (dolgu != null) dolgu.fillAmount = oran;
    }

    // --- DOKUNMA ---
    private void Baslat()
    {
        if (!hazir || baslatildi) return;
        baslatildi = true;
        StartCoroutine(Gecis());
    }

    private IEnumerator Gecis()
    {
        float s = 0f;
        const float SURE = 0.35f;
        while (s < SURE)
        {
            s += Time.unscaledDeltaTime;
            if (solukluk != null) solukluk.color = new Color(0f, 0f, 0f, Mathf.Clamp01(s / SURE));
            yield return null;
        }
        sahneIslemi.allowSceneActivation = true;
    }

    // --- ANİMASYON ---
    void Update()
    {
        float t = Time.unscaledTime;

        if (logo != null)
        {
            logo.anchoredPosition = logoBaslangic + new Vector2(0f, Mathf.Sin(t * 1.2f) * 8f);
            float olcek = 1f + 0.015f * Mathf.Sin(t * 1.8f);
            logo.localScale = new Vector3(olcek, olcek, 1f);
        }

        if (yildizlar != null)
        {
            for (int i = 0; i < yildizlar.Length; i++)
            {
                float ani = 0.5f + 0.5f * Mathf.Sin(t * yildizHizi[i] + yildizFazi[i]);
                Color c = yildizlar[i].color;
                c.a = 0.10f + 0.90f * ani * ani;
                yildizlar[i].color = c;
                float b = yildizBoyu[i] * (0.7f + 0.3f * ani);
                yildizlar[i].rectTransform.sizeDelta = new Vector2(b, b);
            }
        }

        if (!hazir && durumYazisi != null && hataMetni == "" && durumYazisi.gameObject.activeSelf)
        {
            ipucuSayaci += Time.unscaledDeltaTime;
            if (ipucuSayaci >= 2f)
            {
                ipucuSayaci = 0f;
                ipucuSirasi = (ipucuSirasi + 1) % Ipuclari.Length;
            }

            // Yazı sadece değişince yeniden yazılır
            int tamYuzde = Mathf.RoundToInt(yuzde * 100f);
            if (tamYuzde != sonYuzde || ipucuSirasi != sonIpucu)
            {
                sonYuzde = tamYuzde;
                sonIpucu = ipucuSirasi;
                durumYazisi.text = "Yükleniyor...  %" + tamYuzde + "\n<size=70%>" + Ipuclari[ipucuSirasi] + "</size>";
            }
        }

        if (hazir && levha != null && !baslatildi)
        {
            // Levha büyüyerek gelir, sonra yavaşça nabız gibi atar
            float gelis = Mathf.Clamp01((t - hazirZamani) / 0.4f);
            float yumusak = 1f - (1f - gelis) * (1f - gelis);
            float nabiz = 1f + 0.03f * Mathf.Sin((t - hazirZamani) * 3.2f);
            float o = yumusak * nabiz;
            levha.localScale = new Vector3(o, o, 1f);
        }
    }

    // --- ARAYÜZ ---
    private static Sprite Resim(string ad)
    {
        return Resources.Load<Sprite>("Giris/" + ad);
    }

    // Resmin oranını bozmadan verilen yüksekliğe göre kutu boyutu
    private static Vector2 Olcu(Sprite s, float yukseklik, float yedekGenislik)
    {
        if (s == null) return new Vector2(yedekGenislik, yukseklik);
        return new Vector2(yukseklik * s.rect.width / s.rect.height, yukseklik);
    }

    private static Vector2 OlcuGenislik(Sprite s, float genislik, float yedekYukseklik)
    {
        if (s == null) return new Vector2(genislik, yedekYukseklik);
        return new Vector2(genislik, genislik * s.rect.height / s.rect.width);
    }

    private Image Gorsel(Transform ebeveyn, string ad, Sprite sprite, Color yedek, Vector2 konum, Vector2 olcu)
    {
        Image im = ArayuzYapici.Resim(ebeveyn, ad, null, yedek, konum, olcu, 0f);
        if (sprite != null)
        {
            im.sprite = sprite;
            im.color = Color.white;
            im.type = Image.Type.Simple;
            im.preserveAspect = true;
        }
        im.raycastTarget = false;
        return im;
    }

    // Arayüz objelerini üretir (dinleyici bağlamaz: onu Baglan yapar). Sahneye Kur komutu da bunu kullanır.
    private void ArayuzuKur()
    {
        // Canvas
        GameObject cgo = new GameObject("GirisCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cgo.transform.SetParent(transform, false);
        Canvas canvas = cgo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler olcekleyici = cgo.GetComponent<CanvasScaler>();
        olcekleyici.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        olcekleyici.referenceResolution = new Vector2(1920f, 1080f);
        olcekleyici.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        olcekleyici.matchWidthOrHeight = 0.5f;
        RectTransform ana = cgo.GetComponent<RectTransform>();

        // Arka plan: ekranı her oranda kaplar (kenarlar kırpılır, görüntü bozulmaz)
        Image arka = Gorsel(ana, "ArkaPlan", Resim("giris_arkaplan"), new Color(0.30f, 0.07f, 0.14f, 1f), Vector2.zero, new Vector2(1920f, 1080f));
        arka.preserveAspect = false;
        AspectRatioFitter oran = arka.gameObject.AddComponent<AspectRatioFitter>();
        oran.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        oran.aspectRatio = 1920f / 1080f;

        // Dokunma alanı (hazır olunca ekranın her yeri başlatır). Düğmelerin ARKASINDA kalır.
        GameObject dokunObje = new GameObject("DokunAlani", typeof(RectTransform), typeof(Image), typeof(Button));
        dokunObje.transform.SetParent(ana, false);
        ArayuzYapici.Doldur(dokunObje.GetComponent<RectTransform>());
        Image dokunResmi = dokunObje.GetComponent<Image>();
        dokunResmi.color = new Color(0f, 0f, 0f, 0f);
        Button dokun = dokunObje.GetComponent<Button>();
        dokun.targetGraphic = dokunResmi;
        dokun.transition = Selectable.Transition.None;

        // Logo
        Sprite logoSprite = Resim("giris_logo");
        Gorsel(ana, "Logo", logoSprite, new Color(1f, 1f, 1f, 0f), new Vector2(0f, LOGO_Y), Olcu(logoSprite, 620f, 1000f));
        if (logoSprite == null)
        {
            TextMeshProUGUI baslik = ArayuzYapici.Yazi(ana, "LogoYazisi", "SİHİRLİ PODYUM", 130f, ArayuzYapici.AltinRengi, new Vector2(0f, LOGO_Y), new Vector2(1400f, 300f), TextAlignmentOptions.Center);
            baslik.fontStyle = FontStyles.Bold;
        }

        // Yükleme çubuğu
        Sprite cerceve = Resim("giris_bar_cerceve");
        Sprite dolguSprite = Resim("giris_bar_dolgu");
        Vector2 cubukOlcu = OlcuGenislik(cerceve, 1100f, 205f);
        Image cerceveResmi = Gorsel(ana, "YuklemeCubugu", cerceve, new Color(0.30f, 0.07f, 0.14f, 1f), new Vector2(0f, -335f), cubukOlcu);

        GameObject dolguObje = new GameObject("Dolgu", typeof(RectTransform), typeof(Image));
        dolguObje.transform.SetParent(cerceveResmi.transform, false);
        RectTransform dr = dolguObje.GetComponent<RectTransform>();
        dr.anchorMin = new Vector2(0.12f, 0.245f);
        dr.anchorMax = new Vector2(0.88f, 0.765f);
        dr.offsetMin = Vector2.zero;
        dr.offsetMax = Vector2.zero;
        Image dolguResmi = dolguObje.GetComponent<Image>();
        dolguResmi.raycastTarget = false;
        if (dolguSprite != null)
        {
            dolguResmi.sprite = dolguSprite;
            dolguResmi.color = Color.white;
        }
        else
        {
            dolguResmi.color = ArayuzYapici.AltinRengi;
        }
        dolguResmi.type = Image.Type.Filled;
        dolguResmi.fillMethod = Image.FillMethod.Horizontal;
        dolguResmi.fillOrigin = (int)Image.OriginHorizontal.Left;
        dolguResmi.fillAmount = 0.6f;   // Sahnede önizleme için. Oyun açılınca 0'dan başlar.

        // "Yükleniyor %45" + ipucu (çubuğun altında)
        TextMeshProUGUI durum = ArayuzYapici.Yazi(ana, "DurumYazisi", "Yükleniyor...  %60\n<size=70%>" + Ipuclari[0] + "</size>", 40f, ArayuzYapici.Bordo, new Vector2(0f, -492f), new Vector2(1300f, 92f), TextAlignmentOptions.Center);
        durum.fontStyle = FontStyles.Bold;
        durum.enableAutoSizing = false;
        durum.richText = true;

        // "BAŞLAMAK İÇİN DOKUN" levhası (yükleme bitince çıkar). Sahnede kapalı durur.
        Sprite levhaSprite = Resim("giris_baslamak");
        Image levhaResmi = Gorsel(ana, "BaslamakLevhasi", levhaSprite, new Color(0.60f, 0.35f, 0.40f, 1f), new Vector2(0f, -320f), OlcuGenislik(levhaSprite, 900f, 350f));
        if (levhaSprite == null)
        {
            TextMeshProUGUI yazi = ArayuzYapici.Yazi(levhaResmi.rectTransform, "Yazi", "BAŞLAMAK İÇİN DOKUN", 60f, ArayuzYapici.Krem, Vector2.zero, new Vector2(800f, 120f), TextAlignmentOptions.Center);
            yazi.fontStyle = FontStyles.Bold;
        }
        levhaResmi.gameObject.SetActive(false);

        // Sağ üst düğmeler: ayarlar, ses, yardım
        IkonDugmesi(ana, "Btn_Ayarlar", "giris_ikon_ayar", new Vector2(880f, 460f));
        Button sesDugmesi = IkonDugmesi(ana, "Btn_Ses", "giris_ikon_ses", new Vector2(730f, 460f));
        IkonDugmesi(ana, "Btn_Yardim", "giris_ikon_yardim", new Vector2(580f, 460f));

        // Ses düğmesinin üstündeki çizgi (ses kapalıyken görünür)
        Image kesik = ArayuzYapici.Resim(sesDugmesi.transform, "Kesik", null, new Color(0.62f, 0.10f, 0.16f, 1f), Vector2.zero, new Vector2(150f, 10f), 0f);
        kesik.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -45f);
        kesik.raycastTarget = false;
        kesik.gameObject.SetActive(false);

        // Siyaha kararma (sahne geçişinde)
        Image kararma = ArayuzYapici.Resim(ana, "Solukluk", null, new Color(0f, 0f, 0f, 0f), Vector2.zero, Vector2.zero, 0f);
        ArayuzYapici.Doldur(kararma.rectTransform);
        kararma.raycastTarget = false;
    }

    // Sahnedeki (ya da az önce kurulan) arayüz objelerini adından bulur ve düğmeleri bağlar
    private void Baglan()
    {
        kok = transform.Find("GirisCanvas") as RectTransform;
        if (kok == null)
        {
            Debug.LogWarning("GirisEkrani: GirisCanvas bulunamadı.");
            return;
        }

        logo = BulRect("Logo");
        levha = BulRect("BaslamakLevhasi");
        cubukKok = BulRect("YuklemeCubugu");
        if (cubukKok != null)
        {
            Transform d = cubukKok.Find("Dolgu");
            dolgu = (d != null) ? d.GetComponent<Image>() : null;
        }
        durumYazisi = Bul<TextMeshProUGUI>("DurumYazisi");
        dokunAlani = Bul<Button>("DokunAlani");
        solukluk = Bul<Image>("Solukluk");

        // Başlangıç durumu (sahnede önizleme için açık bıraktığın şeyler oyunda sıfırlanır)
        if (logo != null) logoBaslangic = logo.anchoredPosition;
        if (dolgu != null) dolgu.fillAmount = 0f;
        if (cubukKok != null) cubukKok.gameObject.SetActive(true);
        if (durumYazisi != null) durumYazisi.gameObject.SetActive(true);
        if (levha != null) levha.gameObject.SetActive(false);
        if (solukluk != null) solukluk.color = new Color(0f, 0f, 0f, 0f);

        if (dokunAlani != null)
        {
            dokunAlani.onClick.RemoveAllListeners();
            dokunAlani.onClick.AddListener(Baslat);
            dokunAlani.interactable = false;
        }

        YildizlariKur();

        // Düğmeler
        Button ayarDugmesi = Bul<Button>("Btn_Ayarlar");
        Button sesDugmesi = Bul<Button>("Btn_Ses");
        Button yardimDugmesi = Bul<Button>("Btn_Yardim");

        if (sesDugmesi != null)
        {
            sesIkonu = sesDugmesi.GetComponent<Image>();
            Transform k = sesDugmesi.transform.Find("Kesik");
            sesKesigi = (k != null) ? k.GetComponent<Image>() : null;
            sesDugmesi.onClick.RemoveAllListeners();
            sesDugmesi.onClick.AddListener(() =>
            {
                OyunAyarlari.SesAcik = !OyunAyarlari.SesAcik;
                SesGorunumunuYenile();
            });
            SesGorunumunuYenile();
        }

        // Pencereler (düğmelerin üstünde açılır)
        yardim = OyunPencereleri.YardimYap(kok);
        ayarlar = OyunPencereleri.AyarlarYap(kok, true);
        if (yardimDugmesi != null)
        {
            yardimDugmesi.onClick.RemoveAllListeners();
            yardimDugmesi.onClick.AddListener(() => PenceresiniAc(yardim));
        }
        if (ayarDugmesi != null)
        {
            ayarDugmesi.onClick.RemoveAllListeners();
            ayarDugmesi.onClick.AddListener(() => PenceresiniAc(ayarlar));
        }

        // Kararma perdesi her zaman en üstte
        if (solukluk != null) solukluk.transform.SetAsLastSibling();
    }

    private RectTransform BulRect(string ad)
    {
        Transform t = (kok != null) ? kok.Find(ad) : null;
        return (t != null) ? t as RectTransform : null;
    }

    private T Bul<T>(string ad) where T : Component
    {
        Transform t = (kok != null) ? kok.Find(ad) : null;
        return (t != null) ? t.GetComponent<T>() : null;
    }

    private Button IkonDugmesi(RectTransform ebeveyn, string ad, string gorselAdi, Vector2 konum)
    {
        Sprite s = Resim(gorselAdi);
        Image im = ArayuzYapici.Resim(ebeveyn, ad, null, new Color(0.86f, 0.64f, 0.55f, 1f), konum, new Vector2(120f, 120f), 0f);
        if (s != null)
        {
            im.sprite = s;
            im.color = Color.white;
            im.preserveAspect = true;
        }
        im.raycastTarget = true;

        Button b = im.gameObject.AddComponent<Button>();
        b.targetGraphic = im;
        ColorBlock c = b.colors;
        c.highlightedColor = new Color(1f, 0.96f, 0.92f, 1f);
        c.pressedColor = new Color(0.78f, 0.72f, 0.70f, 1f);
        b.colors = c;
        return b;
    }

    private void PenceresiniAc(PencereGorunumu g)
    {
        g.kok.SetActive(true);
        g.kok.transform.SetAsLastSibling();
        if (solukluk != null) solukluk.transform.SetAsLastSibling();
    }

    private void SesGorunumunuYenile()
    {
        bool acik = OyunAyarlari.SesAcik;
        if (sesIkonu != null) sesIkonu.color = acik ? Color.white : new Color(1f, 1f, 1f, 0.6f);
        if (sesKesigi != null) sesKesigi.gameObject.SetActive(!acik);
    }

    // Altın renkli küçük parıltılar (kodla çizilen yıldızlar). Her zaman oyun açılınca kurulur.
    private void YildizlariKur()
    {
        const int SAYI = 22;
        yildizlar = new Image[SAYI];
        yildizFazi = new float[SAYI];
        yildizHizi = new float[SAYI];
        yildizBoyu = new float[SAYI];

        // Logonun ve düğmelerin arkasında kalsınlar
        int taban = (dokunAlani != null) ? dokunAlani.transform.GetSiblingIndex() + 1 : 1;

        Sprite yildiz = ArayuzYapici.YildizSprite();
        for (int i = 0; i < SAYI; i++)
        {
            float boy = Random.Range(18f, 46f);
            Vector2 konum = new Vector2(Random.Range(-900f, 900f), Random.Range(-500f, 500f));
            Image im = ArayuzYapici.Resim(kok, "Parilti_" + (i + 1), null, new Color(1f, 0.90f, 0.62f, 1f), konum, new Vector2(boy, boy), 0f);
            im.sprite = yildiz;
            im.type = Image.Type.Simple;
            im.preserveAspect = true;
            im.raycastTarget = false;
            im.transform.SetSiblingIndex(taban + i);

            yildizlar[i] = im;
            yildizFazi[i] = Random.Range(0f, 6.28f);
            yildizHizi[i] = Random.Range(0.8f, 2.2f);
            yildizBoyu[i] = boy;
        }
    }

    // Sahnede EventSystem yoksa (dokunmalar çalışsın diye) kendisi yapar
    private void EventSistemiHazirla()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;

        GameObject go = new GameObject("EventSystem", typeof(EventSystem));
        System.Type modul = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
        if (modul == null) modul = typeof(StandaloneInputModule);
        go.AddComponent(modul);
    }

#if UNITY_EDITOR
    // Arayüzü sahnenin içine gerçek objeler olarak kurar: Scene ve Game sekmesinde Play'e basmadan görünür,
    // elinle sürükleyip boyutlarını değiştirebilirsin. Oyun bu hazır objeleri kullanır.
    [ContextMenu("Arayüzü Sahneye Kur")]
    public void SahneyeKur()
    {
        Transform eski = transform.Find("GirisCanvas");
        if (eski != null) DestroyImmediate(eski.gameObject);

        ArayuzuKur();

        UnityEditor.EditorUtility.SetDirty(gameObject);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        Debug.Log("Giriş arayüzü sahneye kuruldu. Game sekmesinde görünür. Kaydetmek için Ctrl+S.");
    }

    // Sahnedeki hazır arayüzü siler: oyun açılınca yine kodla kurulur
    [ContextMenu("Arayüzü Sahneden Sil")]
    public void SahnedenSil()
    {
        Transform eski = transform.Find("GirisCanvas");
        if (eski != null) DestroyImmediate(eski.gameObject);

        UnityEditor.EditorUtility.SetDirty(gameObject);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }
#endif
}