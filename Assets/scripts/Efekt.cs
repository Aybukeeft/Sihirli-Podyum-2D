using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// OYUNUN GÖRSEL EFEKTLERİ
//
// Sahneye eklemen gerekmez: oyun açılınca kendiliğinden çalışır (Ses ve Animasyon gibi).
//  1) Yarışı kazanınca, etkinliği geçince ve seviye atlayınca konfeti yağar.
//  2) Satın alınca ve ödül alınca butonun etrafında altın yıldız parıltısı çıkar.
//  3) Altın ya da elmas değişince üst bardaki sayının yanında "+120" (ya da harcayınca "-250") yazısı süzülür.
//
// Koddan çağırmak için:
//   Efekt.Konfeti(1f);
//   Efekt.Parilti(ekranNoktasi, 14);
//   Efekt.YukselenYazi("+50", ekranNoktasi, renk, 80f);
public class Efekt : MonoBehaviour
{
    private const int EN_COK_PARCA = 320;
    private const int EN_COK_YAZI = 8;

    private static Efekt ornek;

    private static readonly Color[] KonfetiRenkleri =
    {
        new Color(0.97f, 0.83f, 0.47f, 1f),   // altın
        new Color(0.98f, 0.92f, 0.87f, 1f),   // krem
        new Color(0.93f, 0.55f, 0.66f, 1f),   // gül
        new Color(0.88f, 0.33f, 0.55f, 1f),   // pembe
        new Color(1.00f, 0.80f, 0.86f, 1f),   // açık pembe
        new Color(0.95f, 0.70f, 0.55f, 1f)    // şeftali
    };

    private static readonly Color[] PariltiRenkleri =
    {
        new Color(0.97f, 0.83f, 0.47f, 1f),   // altın
        new Color(1.00f, 0.93f, 0.70f, 1f),   // açık altın
        new Color(0.98f, 0.92f, 0.87f, 1f)    // krem
    };

    private class Parca
    {
        public RectTransform rt;
        public Image img;
        public bool aktif;
        public bool yildiz;
        public Vector2 konum;
        public Vector2 hiz;
        public float aci;
        public float aciHizi;
        public float yas;
        public float omur;
        public float yercekimi;
        public float surtunme;
        public float savrulma;
        public float cevirme;
        public float faz;
        public Color renk;
    }

    private class YaziParcasi
    {
        public TextMeshProUGUI yazi;
        public RectTransform rt;
        public CanvasGroup grup;
        public bool aktif;
        public float yas;
        public float omur;
        public float hareket;
        public Vector2 baslangic;
    }

    private Canvas kanvas;
    private RectTransform kanvasRect;
    private readonly List<Parca> parcalar = new List<Parca>();
    private readonly List<YaziParcasi> yazilar = new List<YaziParcasi>();

    private readonly Dictionary<int, Button> baglananDugmeler = new Dictionary<int, Button>();
    private Vector2 sonTiklamaNoktasi;
    private float sonTiklamaZamani = -10f;
    private float sonTarama = 0f;

    private VeriYoneticisi abone;
    private int sonAltin = -1;
    private int sonElmas = -1;
    private int pariltiAdedi = 0;

    private bool sonucAcikti = false;
    private GameObject sonucNesnesi;
    private float sonucZamani = 0f;

    // --- DIŞARIDAN ÇAĞIRMA ---
    public static void Konfeti(float siddet)
    {
        if (ornek != null) ornek.KonfetiPatlat(siddet);
    }

    public static void Parilti(Vector2 ekranNoktasi, int adet)
    {
        if (ornek != null) ornek.PariltiPatlat(ekranNoktasi, adet);
    }

    public static void YukselenYazi(string metin, Vector2 ekranNoktasi, Color renk, float hareket)
    {
        if (ornek != null) ornek.YaziCikar(metin, ekranNoktasi, renk, hareket);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Baslat()
    {
        if (ornek != null) return;

        GameObject go = new GameObject("EfektSistemi");
        DontDestroyOnLoad(go);
        ornek = go.AddComponent<Efekt>();
    }

    void Awake()
    {
        // Her şeyin üstünde duran, tıklamayı engellemeyen kendi tuvali
        GameObject kgo = new GameObject("EfektKanvasi", typeof(RectTransform));
        kgo.transform.SetParent(transform, false);

        kanvas = kgo.AddComponent<Canvas>();
        kanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        kanvas.sortingOrder = 900;

        CanvasScaler olcekleyici = kgo.AddComponent<CanvasScaler>();
        olcekleyici.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        olcekleyici.referenceResolution = new Vector2(1920f, 1080f);
        olcekleyici.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        olcekleyici.matchWidthOrHeight = 0.5f;

        kanvasRect = kgo.GetComponent<RectTransform>();
    }

    void OnDestroy()
    {
        if (abone != null)
        {
            abone.BildirimIstendi -= BildirimGeldi;
            abone.SeviyeAtladi -= SeviyeAtladi;
        }
        if (ornek == this) ornek = null;
    }

    void Update()
    {
        float simdi = Time.unscaledTime;

        if (simdi >= sonTarama)
        {
            sonTarama = simdi + 0.25f;
            AbonelikleriKontrolEt();
            DugmeleriBagla();
            SonucPaneliniKontrolEt();
        }

        if (sonucNesnesi != null && simdi >= sonucZamani)
        {
            GameObject g = sonucNesnesi;
            sonucNesnesi = null;
            SonucuOku(g);
        }

        ParaKontrol();

        // Bildirimler tıklama dinleyicilerinden önce gelir; parıltı bir sonraki karede, doğru konumda çıkar
        if (pariltiAdedi > 0)
        {
            int adet = pariltiAdedi;
            pariltiAdedi = 0;

            Vector2 nokta;
            if (simdi - sonTiklamaZamani < 0.8f) nokta = sonTiklamaNoktasi;
            else nokta = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            PariltiPatlat(nokta, adet);
        }

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        ParcalariGuncelle(dt);
        YazilariGuncelle(dt);
    }

    // ----------------------------------------------------------------------------------------------
    // Otomatik bağlantılar
    // ----------------------------------------------------------------------------------------------
    private void AbonelikleriKontrolEt()
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v == abone) return;

        if (abone != null)
        {
            abone.BildirimIstendi -= BildirimGeldi;
            abone.SeviyeAtladi -= SeviyeAtladi;
        }
        abone = v;
        if (abone != null)
        {
            abone.BildirimIstendi += BildirimGeldi;
            abone.SeviyeAtladi += SeviyeAtladi;
        }
    }

    private void BildirimGeldi(string m)
    {
        if (string.IsNullOrEmpty(m)) return;

        if (m.Contains("satın alındı")) pariltiAdedi = 16;
        else if (m.StartsWith("Ödül") || m.StartsWith("Hediye") || m.StartsWith("Etkinlik ödülü")) pariltiAdedi = 14;
    }

    private void SeviyeAtladi(int eski, int yeni, List<int> kiyafetler, int altin, int elmas)
    {
        KonfetiPatlat(1.3f);
        PariltiPatlat(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), 24);
    }

    // Son basılan düğmenin yerini hatırla (parıltı orada çıksın)
    private void DugmeleriBagla()
    {
        Button[] dugmeler = FindObjectsByType<Button>(FindObjectsSortMode.None);
        for (int i = 0; i < dugmeler.Length; i++)
        {
            Button b = dugmeler[i];
            if (b == null) continue;

            int id = b.GetInstanceID();
            if (baglananDugmeler.ContainsKey(id)) continue;

            baglananDugmeler[id] = b;
            Button kopya = b;
            b.onClick.AddListener(delegate
            {
                if (kopya == null) return;
                sonTiklamaNoktasi = EkranNoktasi(kopya.transform);
                sonTiklamaZamani = Time.unscaledTime;
            });
        }

        if (baglananDugmeler.Count > 600)
        {
            List<int> silinecek = new List<int>();
            foreach (KeyValuePair<int, Button> kv in baglananDugmeler)
            {
                if (kv.Value == null) silinecek.Add(kv.Key);
            }
            for (int i = 0; i < silinecek.Count; i++) baglananDugmeler.Remove(silinecek[i]);
        }
    }

    // Yarış sonucu / etkinlik sonucu açılınca kazandıysan konfeti
    private void SonucPaneliniKontrolEt()
    {
        GameObject g = GameObject.Find("SonucPaneli");
        bool acik = (g != null);

        if (acik && !sonucAcikti)
        {
            sonucAcikti = true;
            sonucNesnesi = g;
            sonucZamani = Time.unscaledTime + 0.15f;
        }
        else if (!acik)
        {
            sonucAcikti = false;
        }
    }

    private void SonucuOku(GameObject g)
    {
        if (g == null) return;

        TMP_Text[] metinler = g.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < metinler.Length; i++)
        {
            string s = metinler[i].text;
            if (string.IsNullOrEmpty(s)) continue;

            if (s.Contains("KAZANDIN") || s.Contains("YOU WON"))
            {
                KonfetiPatlat(1f);
                return;
            }
            if (s.Contains("HARİKA") || s.Contains("GREAT"))
            {
                KonfetiPatlat(0.7f);
                return;
            }
        }
    }

    // ----------------------------------------------------------------------------------------------
    // Altın / elmas değişince süzülen yazı
    // ----------------------------------------------------------------------------------------------
    private void ParaKontrol()
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v == null)
        {
            sonAltin = -1;
            sonElmas = -1;
            return;
        }

        if (sonAltin < 0)
        {
            sonAltin = v.toplamAltin;
            sonElmas = v.toplamElmas;
            return;
        }

        int da = v.toplamAltin - sonAltin;
        int de = v.toplamElmas - sonElmas;
        sonAltin = v.toplamAltin;
        sonElmas = v.toplamElmas;

        // İlerleme sıfırlama gibi dev sıçramalarda yazı çıkmasın
        if (Mathf.Abs(da) > 200000 || Mathf.Abs(de) > 5000) return;

        if (da != 0) FarkYazisi(da, false);
        if (de != 0) FarkYazisi(de, true);
    }

    private void FarkYazisi(int fark, bool elmas)
    {
        Vector2 nokta;
        if (!SayacNoktasi(elmas, out nokta))
            nokta = new Vector2(Screen.width * (elmas ? 0.62f : 0.45f), Screen.height * 0.9f);

        nokta.y -= Screen.height * 0.06f;

        string metin = (fark > 0 ? "+" : "-") + Mathf.Abs(fark).ToString("N0");
        Color renk;
        if (fark < 0) renk = new Color(0.93f, 0.55f, 0.66f, 1f);
        else renk = elmas ? ArayuzYapici.Krem : ArayuzYapici.AltinRengi;

        YaziCikar(metin, nokta, renk, -70f);
    }

    private bool SayacNoktasi(bool elmas, out Vector2 nokta)
    {
        UstBarBaglayici[] barlar = FindObjectsByType<UstBarBaglayici>(FindObjectsSortMode.None);
        for (int i = 0; i < barlar.Length; i++)
        {
            TextMeshProUGUI t = elmas ? barlar[i].elmasText : barlar[i].altinText;
            if (t != null && t.gameObject.activeInHierarchy)
            {
                nokta = EkranNoktasi(t.transform);
                return true;
            }
        }

        nokta = Vector2.zero;
        return false;
    }

    // ----------------------------------------------------------------------------------------------
    // Parçacıklar
    // ----------------------------------------------------------------------------------------------
    private static Vector2 EkranNoktasi(Transform t)
    {
        Canvas c = t.GetComponentInParent<Canvas>();
        Camera cam = null;
        if (c != null)
        {
            Canvas kok = c.rootCanvas;
            if (kok != null && kok.renderMode != RenderMode.ScreenSpaceOverlay) cam = kok.worldCamera;
        }
        return RectTransformUtility.WorldToScreenPoint(cam, t.position);
    }

    private Vector2 KanvasBoyutu()
    {
        Rect r = kanvasRect.rect;
        if (r.width < 100f || r.height < 100f) return new Vector2(1920f, 1080f);
        return new Vector2(r.width, r.height);
    }

    private Parca ParcaAl()
    {
        for (int i = 0; i < parcalar.Count; i++)
        {
            if (!parcalar[i].aktif) return parcalar[i];
        }
        if (parcalar.Count >= EN_COK_PARCA) return null;

        GameObject go = new GameObject("Parca", typeof(RectTransform));
        go.transform.SetParent(kanvasRect, false);

        Parca p = new Parca();
        p.rt = go.GetComponent<RectTransform>();
        p.rt.anchorMin = new Vector2(0.5f, 0.5f);
        p.rt.anchorMax = new Vector2(0.5f, 0.5f);
        p.rt.pivot = new Vector2(0.5f, 0.5f);
        p.img = go.AddComponent<Image>();
        p.img.raycastTarget = false;
        parcalar.Add(p);
        return p;
    }

    private void KonfetiBaslat(Parca p, Vector2 konum, Vector2 hiz, float yercekimi, float surtunme, float omur)
    {
        float boy = Random.Range(16f, 30f);
        p.yildiz = false;
        p.img.sprite = null;
        p.rt.sizeDelta = new Vector2(boy * Random.Range(0.45f, 0.7f), boy);
        p.renk = KonfetiRenkleri[Random.Range(0, KonfetiRenkleri.Length)];
        p.konum = konum;
        p.hiz = hiz;
        p.yercekimi = yercekimi;
        p.surtunme = surtunme;
        p.omur = omur;
        p.yas = 0f;
        p.aci = Random.Range(0f, 360f);
        p.aciHizi = Random.Range(-360f, 360f);
        p.savrulma = Random.Range(20f, 70f);
        p.cevirme = Random.Range(4f, 9f);
        p.faz = Random.Range(0f, 6.28f);
        p.aktif = true;
        p.rt.gameObject.SetActive(true);
    }

    private void KonfetiPatlat(float siddet)
    {
        if (kanvasRect == null) return;

        Vector2 b = KanvasBoyutu();
        float W = b.x;
        float H = b.y;

        // Yukarıdan yağmur
        int yagmur = Mathf.RoundToInt(70f * siddet);
        for (int i = 0; i < yagmur; i++)
        {
            Parca p = ParcaAl();
            if (p == null) break;
            KonfetiBaslat(p,
                new Vector2(Random.Range(-W * 0.5f, W * 0.5f), H * 0.5f + Random.Range(20f, 800f)),
                new Vector2(Random.Range(-140f, 140f), Random.Range(-450f, -150f)),
                900f, 1.8f, Random.Range(4.2f, 5.2f));
        }

        // İki yandan yukarı fırlayan toplar
        int top = Mathf.RoundToInt(32f * siddet);
        for (int i = 0; i < top; i++)
        {
            Parca sol = ParcaAl();
            if (sol != null)
                KonfetiBaslat(sol,
                    new Vector2(-W * 0.5f + 30f, -H * 0.5f + 60f),
                    new Vector2(Random.Range(350f, 900f), Random.Range(900f, 1500f)),
                    1500f, 1.1f, Random.Range(2.6f, 3.4f));

            Parca sag = ParcaAl();
            if (sag != null)
                KonfetiBaslat(sag,
                    new Vector2(W * 0.5f - 30f, -H * 0.5f + 60f),
                    new Vector2(Random.Range(-900f, -350f), Random.Range(900f, 1500f)),
                    1500f, 1.1f, Random.Range(2.6f, 3.4f));
        }
    }

    private void PariltiPatlat(Vector2 ekranNoktasi, int adet)
    {
        if (kanvasRect == null) return;

        Vector2 yerel;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(kanvasRect, ekranNoktasi, null, out yerel)) return;

        Sprite yildiz = ArayuzYapici.YildizSprite();

        for (int i = 0; i < adet; i++)
        {
            Parca p = ParcaAl();
            if (p == null) break;

            float aci = Random.Range(0f, Mathf.PI * 2f);
            float hiz = Random.Range(180f, 520f);
            float boy = Random.Range(22f, 46f);

            p.yildiz = true;
            p.img.sprite = yildiz;
            p.rt.sizeDelta = new Vector2(boy, boy);
            p.renk = PariltiRenkleri[Random.Range(0, PariltiRenkleri.Length)];
            p.konum = yerel;
            p.hiz = new Vector2(Mathf.Cos(aci), Mathf.Sin(aci)) * hiz;
            p.yercekimi = 350f;
            p.surtunme = 3f;
            p.omur = Random.Range(0.7f, 1.1f);
            p.yas = 0f;
            p.aci = Random.Range(0f, 360f);
            p.aciHizi = Random.Range(-240f, 240f);
            p.savrulma = 0f;
            p.cevirme = 0f;
            p.faz = 0f;
            p.aktif = true;
            p.rt.gameObject.SetActive(true);
        }
    }

    private void ParcalariGuncelle(float dt)
    {
        for (int i = 0; i < parcalar.Count; i++)
        {
            Parca p = parcalar[i];
            if (!p.aktif) continue;

            p.yas += dt;
            if (p.yas >= p.omur)
            {
                p.aktif = false;
                p.rt.gameObject.SetActive(false);
                continue;
            }

            p.hiz.y -= p.yercekimi * dt;
            p.hiz -= p.hiz * Mathf.Min(1f, p.surtunme * dt);
            p.konum += p.hiz * dt;
            p.aci += p.aciHizi * dt;

            float k = p.yas / p.omur;
            float alfa = (k > 0.75f) ? Mathf.Clamp01((1f - k) / 0.25f) : 1f;

            float sallanma = p.yildiz ? 0f : Mathf.Sin(p.yas * 3f + p.faz) * p.savrulma;
            p.rt.anchoredPosition = new Vector2(p.konum.x + sallanma, p.konum.y);
            p.rt.localRotation = Quaternion.Euler(0f, 0f, p.aci);

            if (p.yildiz)
            {
                float s = Mathf.Lerp(1f, 0.15f, k * k);
                p.rt.localScale = new Vector3(s, s, 1f);
            }
            else
            {
                // Konfeti havada dönüp yüzünü çevirir
                float cevir = Mathf.Max(0.08f, Mathf.Abs(Mathf.Cos(p.yas * p.cevirme + p.faz)));
                p.rt.localScale = new Vector3(cevir, 1f, 1f);
            }

            Color c = p.renk;
            c.a = alfa;
            p.img.color = c;
        }
    }

    // ----------------------------------------------------------------------------------------------
    // Süzülen yazılar
    // ----------------------------------------------------------------------------------------------
    private YaziParcasi YaziAl()
    {
        for (int i = 0; i < yazilar.Count; i++)
        {
            if (!yazilar[i].aktif) return yazilar[i];
        }
        if (yazilar.Count >= EN_COK_YAZI) return null;

        YaziParcasi y = new YaziParcasi();
        y.yazi = ArayuzYapici.Yazi(kanvasRect, "SuzulenYazi", "", 54f, Color.white, Vector2.zero, new Vector2(420f, 90f), TextAlignmentOptions.Center);
        y.yazi.fontStyle = FontStyles.Bold;
        y.yazi.enableAutoSizing = false;
        y.yazi.outlineWidth = 0.2f;
        y.yazi.outlineColor = new Color32(61, 26, 41, 255);

        y.rt = y.yazi.rectTransform;
        y.rt.anchorMin = new Vector2(0.5f, 0.5f);
        y.rt.anchorMax = new Vector2(0.5f, 0.5f);
        y.rt.pivot = new Vector2(0.5f, 0.5f);

        y.grup = y.yazi.gameObject.AddComponent<CanvasGroup>();
        y.grup.blocksRaycasts = false;
        y.grup.interactable = false;

        yazilar.Add(y);
        return y;
    }

    private void YaziCikar(string metin, Vector2 ekranNoktasi, Color renk, float hareket)
    {
        if (kanvasRect == null) return;

        Vector2 yerel;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(kanvasRect, ekranNoktasi, null, out yerel)) return;

        YaziParcasi y = YaziAl();
        if (y == null) return;

        y.yazi.text = metin;
        y.yazi.color = renk;
        y.baslangic = yerel;
        y.hareket = hareket;
        y.yas = 0f;
        y.omur = 1.3f;
        y.aktif = true;
        y.grup.alpha = 1f;
        y.rt.anchoredPosition = yerel;
        y.rt.localScale = Vector3.one * 0.6f;
        y.yazi.gameObject.SetActive(true);
    }

    private void YazilariGuncelle(float dt)
    {
        for (int i = 0; i < yazilar.Count; i++)
        {
            YaziParcasi y = yazilar[i];
            if (!y.aktif) continue;

            y.yas += dt;
            float k = y.yas / y.omur;
            if (k >= 1f)
            {
                y.aktif = false;
                y.yazi.gameObject.SetActive(false);
                continue;
            }

            float e = 1f - (1f - k) * (1f - k) * (1f - k);
            y.rt.anchoredPosition = y.baslangic + new Vector2(0f, y.hareket * e);

            float pop;
            if (k < 0.15f) pop = Mathf.Lerp(0.6f, 1.15f, k / 0.15f);
            else pop = Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((k - 0.15f) / 0.15f));
            y.rt.localScale = new Vector3(pop, pop, 1f);

            y.grup.alpha = (k > 0.6f) ? Mathf.Clamp01((1f - k) / 0.4f) : 1f;
        }
    }
}