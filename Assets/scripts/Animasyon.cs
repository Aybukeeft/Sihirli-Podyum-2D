using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// OYUNUN ANİMASYONLARI
//
// Sahneye eklemen gerekmez: oyun açılınca kendiliğinden çalışır (Ses scripti gibi).
//  1) Her düğmeye basınca düğme hafifçe küçülür, bırakınca yaylanarak eski haline döner.
//  2) Adı "Pencere" olan süslü pencereler açılırken küçükten büyüyerek yaylanır (ve hafif bir hışırtı sesi çıkar).
//  3) Üst bardaki altın ve elmas sayıları, değişince birden atlamaz: sayarak artar/azalır ve hafifçe büyüyüp küçülür.
public class Animasyon : MonoBehaviour
{
    // Yeni eklenen bileşenin ilk açılışında ses çalmasın diye
    public static bool AtamaSuruyor = false;

    private static Animasyon ornek;

    private float sonDugmeTarama = 0f;
    private float sonPencereTarama = 0f;
    private float sonSayacTarama = 0f;

    private class Sayac
    {
        public TextMeshProUGUI yazi;
        public bool elmas;
        public bool baslandi;
        public int hedef;
        public float gosterilen;
        public float baslangic;
        public float gecen;
        public float sure;
        public bool animasyonda;
        public Vector3 temelOlcek = Vector3.one;
    }

    private readonly List<Sayac> sayaclar = new List<Sayac>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Baslat()
    {
        if (ornek != null) return;

        GameObject go = new GameObject("AnimasyonSistemi");
        DontDestroyOnLoad(go);
        ornek = go.AddComponent<Animasyon>();
    }

    void OnDestroy()
    {
        if (ornek == this) ornek = null;
    }

    void Update()
    {
        float simdi = Time.unscaledTime;

        if (simdi >= sonDugmeTarama)
        {
            sonDugmeTarama = simdi + 0.3f;
            DugmeleriBul();
        }

        if (simdi >= sonPencereTarama)
        {
            sonPencereTarama = simdi + 0.12f;
            PencereleriBul();
        }

        if (simdi >= sonSayacTarama)
        {
            sonSayacTarama = simdi + 0.5f;
            SayaclariBul();
        }
    }

    void LateUpdate()
    {
        SayaclariGuncelle();
    }

    // ----------------------------------------------------------------------------------------------
    // 1) Düğme basma efekti
    // ----------------------------------------------------------------------------------------------
    private void DugmeleriBul()
    {
        Button[] dugmeler = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < dugmeler.Length; i++)
        {
            Button b = dugmeler[i];
            if (b == null) continue;
            if (b.GetComponent<DugmeBasmaEfekti>() != null) continue;

            AtamaSuruyor = true;
            b.gameObject.AddComponent<DugmeBasmaEfekti>();
            AtamaSuruyor = false;
        }
    }

    // ----------------------------------------------------------------------------------------------
    // 2) Pencere açılış efekti
    // ----------------------------------------------------------------------------------------------
    private void PencereleriBul()
    {
        Image[] resimler = FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < resimler.Length; i++)
        {
            Image r = resimler[i];
            if (r == null) continue;
            if (r.gameObject.name != "Pencere") continue;
            if (r.GetComponent<PencereAcilisEfekti>() != null) continue;

            AtamaSuruyor = true;
            r.gameObject.AddComponent<PencereAcilisEfekti>();
            AtamaSuruyor = false;
        }
    }

    // ----------------------------------------------------------------------------------------------
    // 3) Altın / elmas sayacı
    // ----------------------------------------------------------------------------------------------
    private void SayaclariBul()
    {
        // Yok olmuş yazıları listeden at
        for (int i = sayaclar.Count - 1; i >= 0; i--)
        {
            if (sayaclar[i].yazi == null) sayaclar.RemoveAt(i);
        }

        UstBarBaglayici[] barlar = FindObjectsByType<UstBarBaglayici>(FindObjectsSortMode.None);
        for (int i = 0; i < barlar.Length; i++)
        {
            SayaciEkle(barlar[i].altinText, false);
            SayaciEkle(barlar[i].elmasText, true);
        }
    }

    private void SayaciEkle(TextMeshProUGUI yazi, bool elmas)
    {
        if (yazi == null) return;

        for (int i = 0; i < sayaclar.Count; i++)
        {
            if (sayaclar[i].yazi == yazi) return;
        }

        Sayac s = new Sayac();
        s.yazi = yazi;
        s.elmas = elmas;
        sayaclar.Add(s);
    }

    private void SayaclariGuncelle()
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v == null) return;

        for (int i = 0; i < sayaclar.Count; i++)
        {
            Sayac s = sayaclar[i];
            if (s.yazi == null) continue;

            int hedef = s.elmas ? v.toplamElmas : v.toplamAltin;

            if (!s.baslandi)
            {
                // Sahne ilk açıldığında sayı animasyonsuz doğrudan görünür
                s.baslandi = true;
                s.hedef = hedef;
                s.gosterilen = hedef;
                s.temelOlcek = s.yazi.rectTransform.localScale;
                continue;
            }

            if (hedef != s.hedef)
            {
                s.baslangic = s.gosterilen;
                s.hedef = hedef;
                s.gecen = 0f;
                float fark = Mathf.Abs(hedef - s.gosterilen);
                s.sure = Mathf.Clamp(0.45f + fark * 0.0015f, 0.5f, 1.2f);
                if (!s.animasyonda) s.temelOlcek = s.yazi.rectTransform.localScale;
                s.animasyonda = true;
            }

            if (!s.animasyonda) continue;

            s.gecen += Time.unscaledDeltaTime;
            float x = Mathf.Clamp01(s.gecen / s.sure);
            float e = 1f - (1f - x) * (1f - x) * (1f - x);
            s.gosterilen = Mathf.Lerp(s.baslangic, s.hedef, e);

            if (x >= 1f)
            {
                s.animasyonda = false;
                s.gosterilen = s.hedef;
                s.yazi.text = s.hedef.ToString("N0");
                s.yazi.rectTransform.localScale = s.temelOlcek;
            }
            else
            {
                s.yazi.text = Mathf.RoundToInt(s.gosterilen).ToString("N0");
                float buyume = 1f + 0.22f * Mathf.Sin(Mathf.PI * x);
                s.yazi.rectTransform.localScale = s.temelOlcek * buyume;
            }
        }
    }
}

// Düğmeye basınca küçülür, bırakınca yaylanarak geri gelir. Animasyon sistemi her düğmeye kendisi ekler.
public class DugmeBasmaEfekti : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    private const float BASILI_OLCEK = 0.90f;

    private Button dugme;
    private Vector3 temel = Vector3.one;
    private int durum = 0;              // 0: boşta, 1: basılı, 2: yaylanıyor
    private float carpan = 1f;
    private float gecen = 0f;
    private float baslangicCarpani = 1f;

    void Awake()
    {
        dugme = GetComponent<Button>();
    }

    private bool Uygun()
    {
        if (dugme != null && !dugme.interactable) return false;

        // Ekranı kaplayan görünmez/karartma düğmeleri küçülmesin
        RectTransform rt = transform as RectTransform;
        if (rt != null && (rt.rect.width > 1300f || rt.rect.height > 800f)) return false;

        return true;
    }

    public void OnPointerDown(PointerEventData veri)
    {
        if (!Uygun()) return;

        if (durum == 0) temel = transform.localScale;
        durum = 1;
        carpan = Mathf.Min(carpan, 0.95f);
        transform.localScale = temel * carpan;
    }

    public void OnPointerUp(PointerEventData veri)
    {
        Birak();
    }

    public void OnPointerExit(PointerEventData veri)
    {
        Birak();
    }

    private void Birak()
    {
        if (durum != 1) return;

        durum = 2;
        gecen = 0f;
        baslangicCarpani = carpan;
    }

    void Update()
    {
        if (durum == 0) return;

        float dt = Time.unscaledDeltaTime;

        if (durum == 1)
        {
            carpan = Mathf.MoveTowards(carpan, BASILI_OLCEK, dt * 1.2f);
        }
        else
        {
            gecen += dt;
            if (gecen >= 0.5f)
            {
                durum = 0;
                carpan = 1f;
                transform.localScale = temel;
                return;
            }

            // Sönümlü yay: bırakınca biraz aşıp geri oturur
            carpan = 1f + (baslangicCarpani - 1f) * Mathf.Exp(-7f * gecen) * Mathf.Cos(16f * gecen);
        }

        transform.localScale = temel * carpan;
    }

    // Basılıyken düğme kapanırsa (pencere kapatma, sahne değişimi) boyutu bozuk kalmasın
    void OnDisable()
    {
        if (durum != 0)
        {
            transform.localScale = temel;
            durum = 0;
            carpan = 1f;
        }
    }
}

// "Pencere" adlı süslü pencere açılırken küçükten büyüyerek yaylanır. Animasyon sistemi ekler.
public class PencereAcilisEfekti : MonoBehaviour
{
    private const float SURE = 0.30f;
    private const float BASLANGIC_OLCEK = 0.75f;

    private Vector3 temel = Vector3.one;
    private bool temelAlindi = false;
    private float gecen = 0f;
    private bool oynuyor = false;

    void Awake()
    {
        temel = transform.localScale;
        temelAlindi = true;
    }

    void OnEnable()
    {
        if (!temelAlindi)
        {
            temel = transform.localScale;
            temelAlindi = true;
        }

        gecen = 0f;
        oynuyor = true;
        transform.localScale = temel * BASLANGIC_OLCEK;

        if (!Animasyon.AtamaSuruyor) Ses.Cal(SesTuru.Pencere, 0.7f);
    }

    void OnDisable()
    {
        if (temelAlindi) transform.localScale = temel;
        oynuyor = false;
    }

    void Update()
    {
        if (!oynuyor) return;

        gecen += Time.unscaledDeltaTime;
        float x = Mathf.Clamp01(gecen / SURE);

        // Yaylanarak oturma (easeOutBack)
        float y = x - 1f;
        float e = 1f + 2.70158f * y * y * y + 1.70158f * y * y;
        float olcek = Mathf.LerpUnclamped(BASLANGIC_OLCEK, 1f, e);
        transform.localScale = temel * olcek;

        if (x >= 1f)
        {
            oynuyor = false;
            transform.localScale = temel;
        }
    }
}