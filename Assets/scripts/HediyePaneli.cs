using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Home ekranındaki "Hediyeler" penceresi: 7 günlük kıyafet takvimi.
// Her gün bir kıyafet kazanılır. Hediyeler altın ya da elmas VERMEZ, sadece kıyafet açar.
//
// Sahneye kendin eklemene gerek yok: HomeYoneticisi oyun açılınca bunu kendisi oluşturur
// ve "Hediyeler" butonuna basınca pencere açılır.
//
// Hangi kıyafetlerin verileceği: henüz açılmamış Üst/Alt kıyafetlerden rastgele seçilir ve kayda yazılır
// (VeriYoneticisi.HediyeListesi). 7. gün "Sürpriz Kıyafet"tir, alınana kadar ne olduğu gizli kalır.
public class HediyePaneli : MonoBehaviour
{
    private GameObject panelKok;
    private RectTransform izgara;
    private TextMeshProUGUI ustYazi;

    private bool hazir = false;
    private bool abone = false;
    private float sayac = 0f;
    private string gorunenGun = "";

    // "Hediyeler" butonunun köşesindeki kırmızı sayı
    private GameObject rozet;
    private TextMeshProUGUI rozetYazisi;

    void Start()
    {
        Hazirla();
    }

    void OnDestroy()
    {
        if (abone && VeriYoneticisi.Instance != null)
            VeriYoneticisi.Instance.VeriDegisti -= RozetiGuncelle;
    }

    void Update()
    {
        // Saniyede bir: rozeti güncelle, pencere açıksa geri sayımı yenile, gece yarısı geçtiyse kartları yenile
        sayac += Time.unscaledDeltaTime;
        if (sayac < 1f) return;
        sayac = 0f;

        RozetiGuncelle();

        if (panelKok != null && panelKok.activeSelf)
        {
            if (gorunenGun != Bugun()) Yenile();
            else UstYaziyiGuncelle();
        }
    }

    // --- DIŞARIDAN KULLANIM ---

    // HomeYoneticisi: Canvas'ın altında HediyeSistemi objesini yapıp bunu ekler
    public static HediyePaneli Olustur()
    {
        Canvas kok = ArayuzYapici.KokCanvasBul();
        if (kok == null)
        {
            Debug.LogWarning("Hediye paneli için Canvas bulunamadı.");
            return null;
        }

        GameObject go = new GameObject("HediyeSistemi", typeof(RectTransform));
        go.transform.SetParent(kok.transform, false);
        ArayuzYapici.Doldur(go.GetComponent<RectTransform>());
        return go.AddComponent<HediyePaneli>();
    }

    public void Ac()
    {
        Hazirla();
        if (panelKok == null) return;

        transform.SetAsLastSibling();          // Her şeyin önünde görünsün
        panelKok.SetActive(true);
        panelKok.transform.SetAsLastSibling();

        sayac = 0f;
        Yenile();
    }

    public void Kapat()
    {
        if (panelKok != null) panelKok.SetActive(false);
        RozetiGuncelle();
    }

    // --- HAZIRLIK ---
    private void Hazirla()
    {
        if (hazir) return;
        hazir = true;

        ArayuzuKur();
        panelKok.SetActive(false);

        Button hediyeButonu = ArayuzYapici.ButonBul("Btn_Hediyeler");
        if (hediyeButonu != null)
        {
            Transform varOlan = hediyeButonu.transform.Find("Rozet_Hediye");
            if (varOlan != null)
            {
                rozet = varOlan.gameObject;
                rozetYazisi = rozet.GetComponentInChildren<TextMeshProUGUI>(true);
            }
            else
            {
                rozetYazisi = ArayuzYapici.RozetYap(hediyeButonu.transform, "Rozet_Hediye", out rozet);
            }
        }

        if (VeriYoneticisi.Instance != null)
        {
            VeriYoneticisi.Instance.VeriDegisti += RozetiGuncelle;
            abone = true;
        }
        RozetiGuncelle();
    }

    private static string Bugun()
    {
        return DateTime.Now.ToString("yyyy-MM-dd");
    }

    // --- KARTLAR ---
    private void Yenile()
    {
        if (izgara == null) return;

        for (int i = izgara.childCount - 1; i >= 0; i--)
        {
            GameObject eski = izgara.GetChild(i).gameObject;
            eski.SetActive(false);
            Destroy(eski);
        }

        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v == null) return;

        gorunenGun = Bugun();
        List<int> liste = v.HediyeListesi();
        int sira = v.HediyeSirasi;
        bool alinabilir = v.HediyeAlinabilirMi();
        KiyafetKatalogu katalog = KiyafetKatalogu.Al();

        for (int i = 0; i < VeriYoneticisi.HEDIYE_GUN_SAYISI; i++)
        {
            int durum = (i < sira) ? 2 : ((alinabilir && i == sira) ? 1 : 0); // 0 kilitli, 1 bugün, 2 alındı
            int id = (i < liste.Count) ? liste[i] : -1;
            KartYap(i, id, durum, katalog, sira);
        }

        UstYaziyiGuncelle();
        RozetiGuncelle();
    }

    private void KartYap(int gun, int kiyafetId, int durum, KiyafetKatalogu katalog, int sira)
    {
        bool surpriz = (gun == VeriYoneticisi.HEDIYE_GUN_SAYISI - 1);
        bool gizli = surpriz && durum != 2; // Sürpriz kıyafet alınana kadar gizli

        KiyafetKatalogu.Urun urun = (kiyafetId >= 0 && katalog != null) ? katalog.IdIleBul(kiyafetId) : null;

        GameObject kart = new GameObject("Hediye_" + (gun + 1), typeof(RectTransform), typeof(Image));
        kart.transform.SetParent(izgara, false);

        Image zemin = kart.GetComponent<Image>();
        Color yedek = (durum == 0) ? new Color(0.30f, 0.13f, 0.20f, 1f) : new Color(0.62f, 0.35f, 0.45f, 1f);
        ArayuzYapici.GorselUygula(zemin, (durum == 0) ? "ui_kart_koyu" : "ui_kart_acik", yedek, 30f);
        zemin.raycastTarget = false;

        if (durum == 2)
        {
            CanvasGroup grup = kart.AddComponent<CanvasGroup>();
            grup.alpha = 0.72f; // Alınmış kart biraz soluk
        }
        if (durum == 1)
        {
            Outline parlama = kart.AddComponent<Outline>();
            parlama.effectColor = new Color(1f, 0.86f, 0.5f, 0.9f);
            parlama.effectDistance = new Vector2(4f, 4f);
        }

        TextMeshProUGUI gunYazisi = ArayuzYapici.Yazi(kart.transform, "GunYazisi", (gun + 1) + ". GÜN", 24f, ArayuzYapici.AltinRengi, new Vector2(0f, 100f), new Vector2(190f, 32f), TextAlignmentOptions.Center);
        gunYazisi.fontStyle = FontStyles.Bold;

        // Kıyafetin resmi (kilitliyse koyu gölge), sürprizse soru işareti
        if (!gizli && urun != null && urun.sprite != null)
        {
            Image gorsel = ArayuzYapici.Resim(kart.transform, "Kiyafet", null, Color.white, new Vector2(0f, 36f), new Vector2(110f, 110f), 0f);
            gorsel.sprite = urun.sprite;
            gorsel.type = Image.Type.Simple;
            gorsel.preserveAspect = true;
            gorsel.color = (durum == 0) ? new Color(0.20f, 0.12f, 0.18f, 0.9f) : Color.white;
            gorsel.raycastTarget = false;
        }
        else
        {
            TextMeshProUGUI soru = ArayuzYapici.Yazi(kart.transform, "Soru", "?", 90f, ArayuzYapici.AltinRengi, new Vector2(0f, 36f), new Vector2(110f, 110f), TextAlignmentOptions.Center);
            soru.fontStyle = FontStyles.Bold;
        }

        string ad;
        if (gizli) ad = "Sürpriz Kıyafet";
        else if (urun != null) ad = KiyafetKatalogu.GorunenAd(urun);
        else ad = "Kıyafet kalmadı";
        ArayuzYapici.Yazi(kart.transform, "AdYazisi", ad, 24f, ArayuzYapici.Krem, new Vector2(0f, -34f), new Vector2(190f, 48f), TextAlignmentOptions.Center);

        if (durum == 1)
        {
            Button al = ArayuzYapici.Buton(kart.transform, "Btn_Al", "AL", false, new Vector2(0f, -86f), new Vector2(132f, 42f), 26f);
            al.onClick.AddListener(HediyeAl);
        }
        else if (durum == 2)
        {
            TextMeshProUGUI alindi = ArayuzYapici.Yazi(kart.transform, "Durum", "ALINDI", 24f, ArayuzYapici.AltinRengi, new Vector2(0f, -86f), new Vector2(150f, 34f), TextAlignmentOptions.Center);
            alindi.fontStyle = FontStyles.Bold;
        }
        else if (gun == sira)
        {
            ArayuzYapici.Yazi(kart.transform, "Durum", "Yarın", 24f, ArayuzYapici.Krem, new Vector2(0f, -86f), new Vector2(150f, 34f), TextAlignmentOptions.Center);
        }
    }

    private void HediyeAl()
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v == null) return;

        int id;
        if (!v.HediyeAl(out id)) return;

        if (id >= 0)
        {
            KiyafetKatalogu k = KiyafetKatalogu.Al();
            KiyafetKatalogu.Urun u = (k != null) ? k.IdIleBul(id) : null;
            string ad = (u != null) ? KiyafetKatalogu.GorunenAd(u) : "Yeni kıyafet";
            v.BildirimGonder("Hediye: " + ad + " açıldı");
        }
        else
        {
            v.BildirimGonder("Şu an verilecek yeni kıyafet kalmadı");
        }

        Yenile();
    }

    private void UstYaziyiGuncelle()
    {
        if (ustYazi == null) return;

        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v != null && !v.HediyeAlinabilirMi())
        {
            TimeSpan kalan = DateTime.Today.AddDays(1) - DateTime.Now;
            if (kalan.TotalSeconds < 0) kalan = TimeSpan.Zero;
            ustYazi.text = "Bugünkü hediyeni aldın. Yenisine: " + string.Format("{0:00}:{1:00}:{2:00}", (int)kalan.TotalHours, kalan.Minutes, kalan.Seconds);
        }
        else
        {
            ustYazi.text = "Her gün bir kıyafet kazan. Hediyeler altın ya da elmas vermez.";
        }
    }

    private void RozetiGuncelle()
    {
        if (rozet == null) return;

        VeriYoneticisi v = VeriYoneticisi.Instance;
        bool alinabilir = (v != null && v.HediyeAlinabilirMi());

        rozet.SetActive(alinabilir);
        if (rozetYazisi != null) rozetYazisi.text = "1";
    }

    // --- PENCERE ---
    private void ArayuzuKur()
    {
        PencereGorunumu g = ArayuzYapici.PencereYap(transform, "HediyePaneli", "HEDİYELER", new Vector2(1100f, 780f));
        panelKok = g.kok;
        g.kapat.onClick.AddListener(Kapat);

        ustYazi = ArayuzYapici.Yazi(g.pencere, "UstYazi", "", 28f, ArayuzYapici.Krem, new Vector2(0f, 250f), new Vector2(900f, 44f), TextAlignmentOptions.Center);

        GameObject izgaraObje = new GameObject("Izgara", typeof(RectTransform), typeof(GridLayoutGroup));
        izgaraObje.transform.SetParent(g.pencere, false);

        izgara = izgaraObje.GetComponent<RectTransform>();
        izgara.anchorMin = new Vector2(0.5f, 0.5f);
        izgara.anchorMax = new Vector2(0.5f, 0.5f);
        izgara.pivot = new Vector2(0.5f, 1f);
        izgara.anchoredPosition = new Vector2(0f, 218f);
        izgara.sizeDelta = new Vector2(920f, 532f);

        GridLayoutGroup gl = izgaraObje.GetComponent<GridLayoutGroup>();
        gl.cellSize = new Vector2(215f, 256f);
        gl.spacing = new Vector2(20f, 20f);
        gl.startCorner = GridLayoutGroup.Corner.UpperLeft;
        gl.startAxis = GridLayoutGroup.Axis.Horizontal;
        gl.childAlignment = TextAnchor.UpperCenter;
        gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        gl.constraintCount = 4;
    }
}