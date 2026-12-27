using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// SAHNE GEÇİŞİ: PODYUM PERDESİ
//
// Sahneye eklemen gerekmez: oyun açılınca kendiliğinden hazır olur.
// Sayfa değişirken iki bordo perde ortada kapanır, yeni sayfa yüklenince yanlara doğru açılır.
//
// Kullanımı (VeriYoneticisi.SahneYukle bunu zaten kullanır, yani tüm sayfa geçişleri perdeli olur):
//   SahneGecisi.Git("SayfaShop");
public class SahneGecisi : MonoBehaviour
{
    // --- PERDENİN HAREKETİ (süzülme hissini buradan ayarlayabilirsin) ---
    private const float KAPANMA_SURESI = 0.75f;    // Perdelerin kapanma süresi (saniye). Büyütürsen daha yavaş süzülür.
    private const float ACILMA_SURESI = 1.00f;     // Perdelerin açılma süresi (saniye)
    private const float SALLANMA_ACISI = 2.5f;     // Hareket sırasında perdenin hafifçe yana yatma açısı (derece). 0 yaparsan düz kayar.
    private const float KIVRIM_SALINIMI = 18f;     // Kumaş kıvrımlarının dalgalanma miktarı. 0 yaparsan dalgalanmaz.

    private const float BINDIRME = 12f;   // Perdeler ortada üst üste biner, aralarında boşluk kalmaz
    private const float TASMA = 80f;      // Perdeler yukarı ve aşağı taşar (yana yatınca köşelerde boşluk kalmasın)

    private static SahneGecisi ornek;
    // Renkler arayüzündeki pencere ve levha görsellerinden ölçüldü: soluk gül-bordo kadife, gül altını şerit
    private static readonly Color Kadife = new Color(0.40f, 0.20f, 0.27f, 1f);
    private static readonly Color Altin = new Color(0.89f, 0.64f, 0.55f, 1f);
    private static readonly Color Isik = new Color(0.87f, 0.62f, 0.53f, 1f);

    private GameObject kok;
    private RectTransform kanvasRect;
    private RectTransform solPerde;
    private RectTransform sagPerde;
    private readonly List<RectTransform> solKivrimlar = new List<RectTransform>();
    private readonly List<RectTransform> sagKivrimlar = new List<RectTransform>();
    private RectTransform yildiz;
    private Image yildizResmi;
    private bool suruyor = false;

    // Geçiş sürerken true. Bu sırada yeni geçiş istekleri yok sayılır.
    public static bool Suruyor
    {
        get { return ornek != null && ornek.suruyor; }
    }

    // Perde kapanır, sahne yüklenir, perde açılır. Sistem hazır değilse sahne doğrudan yüklenir.
    public static void Git(string sahneAdi)
    {
        if (ornek == null)
        {
            SceneManager.LoadScene(sahneAdi);
            return;
        }
        if (ornek.suruyor) return;

        ornek.StartCoroutine(ornek.Gecis(sahneAdi));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Baslat()
    {
        if (ornek != null) return;

        GameObject go = new GameObject("SahneGecisiSistemi");
        DontDestroyOnLoad(go);
        ornek = go.AddComponent<SahneGecisi>();
    }

    void Awake()
    {
        Kur();
    }

    void OnDestroy()
    {
        if (ornek == this) ornek = null;
    }

    // ----------------------------------------------------------------------------------------------
    // Kurulum: tuval, iki perde, ortadaki yıldız
    // ----------------------------------------------------------------------------------------------
    private void Kur()
    {
        kok = new GameObject("PerdeKanvasi", typeof(RectTransform));
        kok.transform.SetParent(transform, false);

        Canvas kanvas = kok.AddComponent<Canvas>();
        kanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        kanvas.sortingOrder = 1000;   // Konfeti ve tüm pencerelerin üstünde

        CanvasScaler olcekleyici = kok.AddComponent<CanvasScaler>();
        olcekleyici.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        olcekleyici.referenceResolution = new Vector2(1920f, 1080f);
        olcekleyici.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        olcekleyici.matchWidthOrHeight = 0.5f;

        // Geçiş sürerken tıklamaları engeller
        kok.AddComponent<GraphicRaycaster>();

        kanvasRect = kok.GetComponent<RectTransform>();

        // Tamamen saydam, tüm ekranı kaplayan engel
        Image engel = ResimYap("Engel", kanvasRect, new Color(0f, 0f, 0f, 0f));
        Doldur(engel.rectTransform);
        engel.raycastTarget = true;

        solPerde = PerdeYap("SolPerde", true, solKivrimlar);
        sagPerde = PerdeYap("SagPerde", false, sagKivrimlar);

        // Perdeler kapanınca ortada beliren altın yıldız
        yildizResmi = ResimYap("Yildiz", kanvasRect, new Color(Altin.r, Altin.g, Altin.b, 0f));
        yildizResmi.sprite = ArayuzYapici.YildizSprite();
        yildizResmi.raycastTarget = false;
        yildiz = yildizResmi.rectTransform;
        yildiz.anchorMin = new Vector2(0.5f, 0.5f);
        yildiz.anchorMax = new Vector2(0.5f, 0.5f);
        yildiz.pivot = new Vector2(0.5f, 0.5f);
        yildiz.sizeDelta = new Vector2(150f, 150f);
        yildiz.anchoredPosition = Vector2.zero;

        kok.SetActive(false);
    }

    private static Image ResimYap(string ad, RectTransform ebeveyn, Color renk)
    {
        GameObject go = new GameObject(ad, typeof(RectTransform));
        go.transform.SetParent(ebeveyn, false);
        Image im = go.AddComponent<Image>();
        im.color = renk;
        im.raycastTarget = false;
        return im;
    }

    private static void Doldur(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // Kadife perde: bordo zemin + kıvrım şeritleri + ortada altın şerit
    private RectTransform PerdeYap(string ad, bool sol, List<RectTransform> kivrimlar)
    {
        Image zemin = ResimYap(ad, kanvasRect, Kadife);
        RectTransform rt = zemin.rectTransform;
        rt.anchorMin = new Vector2(sol ? 0f : 0.5f, 0f);
        rt.anchorMax = new Vector2(sol ? 0.5f : 1f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(sol ? 0f : -BINDIRME, -TASMA);
        rt.offsetMax = new Vector2(sol ? BINDIRME : 0f, TASMA);

        // Kıvrımlar: dar ve geniş, koyu ve açık dikey şeritler
        int adet = 10;
        for (int i = 0; i < adet; i++)
        {
            bool koyu = (i % 2 == 0);
            float a = koyu ? 0.20f : 0.08f;
            Color c = koyu ? new Color(0f, 0f, 0f, a) : new Color(Isik.r, Isik.g, Isik.b, a);

            Image serit = ResimYap("Kivrim" + i, rt, c);
            RectTransform sr = serit.rectTransform;
            sr.anchorMin = new Vector2(i / (float)adet, 0f);
            sr.anchorMax = new Vector2((i + 1) / (float)adet, 1f);
            sr.offsetMin = Vector2.zero;
            sr.offsetMax = Vector2.zero;
            kivrimlar.Add(sr);

            // Her kıvrımın bir kenarı biraz daha koyu: derinlik hissi
            Image golge = ResimYap("Golge" + i, sr, new Color(0f, 0f, 0f, koyu ? 0.12f : 0.05f));
            RectTransform gr = golge.rectTransform;
            gr.anchorMin = new Vector2(0.65f, 0f);
            gr.anchorMax = new Vector2(1f, 1f);
            gr.offsetMin = Vector2.zero;
            gr.offsetMax = Vector2.zero;
        }

        // Ortadaki altın şerit (perdelerin birleştiği kenar)
        Image altinSerit = ResimYap("AltinSerit", rt, new Color(Altin.r, Altin.g, Altin.b, 0.9f));
        RectTransform ar = altinSerit.rectTransform;
        ar.anchorMin = new Vector2(sol ? 1f : 0f, 0f);
        ar.anchorMax = new Vector2(sol ? 1f : 0f, 1f);
        ar.pivot = new Vector2(sol ? 1f : 0f, 0.5f);
        ar.sizeDelta = new Vector2(10f, 0f);
        ar.anchoredPosition = new Vector2(sol ? -BINDIRME : BINDIRME, 0f);

        // Üstte ince altın saçak
        Image ust = ResimYap("UstSerit", rt, new Color(Altin.r, Altin.g, Altin.b, 0.8f));
        RectTransform ur = ust.rectTransform;
        ur.anchorMin = new Vector2(0f, 1f);
        ur.anchorMax = new Vector2(1f, 1f);
        ur.pivot = new Vector2(0.5f, 1f);
        ur.sizeDelta = new Vector2(0f, 10f);
        ur.anchoredPosition = new Vector2(0f, -TASMA);

        return rt;
    }

    // ----------------------------------------------------------------------------------------------
    // Geçiş
    // ----------------------------------------------------------------------------------------------
    private IEnumerator Gecis(string sahneAdi)
    {
        suruyor = true;

        kok.SetActive(true);
        Canvas.ForceUpdateCanvases();
        PerdeyiAyarla(0f, 0f, 1f);

        Ses.Cal(SesTuru.Gecis, 0.9f);
        yield return Hareket(0f, 1f, KAPANMA_SURESI);

        AsyncOperation islem = SceneManager.LoadSceneAsync(sahneAdi);
        if (islem == null)
        {
            Debug.LogError("SahneGecisi: '" + sahneAdi + "' sahnesi bulunamadı. File > Build Profiles (Build Settings) listesine ekle.");
        }
        else
        {
            while (!islem.isDone) yield return null;

            // Yeni sahnenin Start fonksiyonları çalışıp sayfa kurulsun
            yield return null;
            yield return null;
        }

        Ses.Cal(SesTuru.Gecis, 0.6f);
        yield return Hareket(1f, 0f, ACILMA_SURESI);

        kok.SetActive(false);
        suruyor = false;
    }

    private IEnumerator Hareket(float baslangic, float bitis, float sure)
    {
        float yon = (bitis > baslangic) ? 1f : -1f;
        float gecen = 0f;
        while (gecen < sure)
        {
            gecen += Time.unscaledDeltaTime;
            float x = Mathf.Clamp01(gecen / sure);

            // Yumuşak başlayıp yumuşak biten süzülme (sinüs eğrisi)
            float e = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * x);
            // Hareketin en hızlı olduğu ortada 1, uçlarda 0 (sallanma bununla orantılı)
            float hiz = Mathf.Sin(Mathf.PI * x);

            PerdeyiAyarla(Mathf.Lerp(baslangic, bitis, e), hiz, yon);
            yield return null;
        }
        PerdeyiAyarla(bitis, 0f, yon);
    }

    // kapali: 0 = perdeler tamamen yanlarda (ekran açık), 1 = ortada birleşmiş (ekran kapalı)
    // hiz: 0-1 arası, hareketin hızı (sallanma ve dalgalanma için)
    // yon: +1 kapanıyor, -1 açılıyor
    private void PerdeyiAyarla(float kapali, float hiz, float yon)
    {
        float genislik = kanvasRect.rect.width;
        if (genislik < 100f) genislik = 2400f;   // Tuval henüz ölçülmediyse perdeler ekran dışında kalsın
        float yarim = genislik * 0.5f + BINDIRME;
        float kayma = (1f - kapali) * yarim;

        solPerde.anchoredPosition = new Vector2(-kayma, 0f);
        sagPerde.anchoredPosition = new Vector2(kayma, 0f);

        // Giden perdenin alt kısmı biraz geride kalır, kumaş gibi sallanır
        float aci = SALLANMA_ACISI * hiz * yon;
        solPerde.localRotation = Quaternion.Euler(0f, 0f, -aci);
        sagPerde.localRotation = Quaternion.Euler(0f, 0f, aci);

        // Kıvrımlar dalga dalga kayar (kenarlardaki kıvrımlar az, ortadakiler çok)
        float genlik = KIVRIM_SALINIMI * hiz;
        float zaman = Time.unscaledTime * 5f;
        int adet = solKivrimlar.Count;
        for (int i = 0; i < adet; i++)
        {
            float agirlik = Mathf.Sin(Mathf.PI * (i + 0.5f) / adet);
            float d = Mathf.Sin(zaman + i * 0.8f) * genlik * agirlik;
            solKivrimlar[i].anchoredPosition = new Vector2(d, 0f);
            sagKivrimlar[i].anchoredPosition = new Vector2(-d, 0f);
        }

        float a = kapali * kapali * kapali;
        Color c = yildizResmi.color;
        c.a = a;
        yildizResmi.color = c;
        yildiz.localRotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * 40f);
        float s = 0.6f + 0.4f * kapali;
        yildiz.localScale = new Vector3(s, s, 1f);
    }
}