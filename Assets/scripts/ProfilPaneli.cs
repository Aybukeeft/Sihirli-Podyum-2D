using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Üst bardaki profil kartına basınca açılan "PROFİL" penceresi.
// Seviye, unvan, XP çubuğu, altın/elmas, açılan kıyafet sayısı, galeri ve yarış bilgileri görünür.
// Ayrıca ses düğmesi ve "Nasıl Oynanır?" penceresi buradan açılır.
//
// Sahneye eklemen gerekmez: UstBarBaglayici profil kartına basılınca bunu kendisi kurar.
public class ProfilPaneli : MonoBehaviour
{
    private static ProfilPaneli ornek;

    private PencereGorunumu pencere;
    private PencereGorunumu yardim;
    private PencereGorunumu cikis;
    private RectTransform icerik;
    private Sprite rozetSprite;
    private TextMeshProUGUI sesYazisi;
    private Image sesIkonu;
    private Image sesKesigi;
    private bool hazir = false;

    // UstBarBaglayici çağırır. rozet: kartın üstündeki rozet resmi (profil resminde de kullanılır)
    public static void Ac(Sprite rozet)
    {
        if (ornek == null)
        {
            Canvas kok = ArayuzYapici.KokCanvasBul();
            if (kok == null)
            {
                Debug.LogWarning("Profil paneli için Canvas bulunamadı.");
                return;
            }

            GameObject go = new GameObject("ProfilSistemi", typeof(RectTransform));
            go.transform.SetParent(kok.transform, false);
            ArayuzYapici.Doldur(go.GetComponent<RectTransform>());
            ornek = go.AddComponent<ProfilPaneli>();
        }

        ornek.Goster(rozet);
    }

    private void Goster(Sprite rozet)
    {
        Hazirla();
        if (rozet != null) rozetSprite = rozet;

        transform.SetAsLastSibling();          // Her şeyin önünde görünsün
        yardim.kok.SetActive(false);
        cikis.kok.SetActive(false);
        pencere.kok.SetActive(true);
        pencere.kok.transform.SetAsFirstSibling();
        Doldur();
    }

    public void Kapat()
    {
        if (pencere != null) pencere.kok.SetActive(false);
        if (yardim != null) yardim.kok.SetActive(false);
        if (cikis != null) cikis.kok.SetActive(false);
    }

    private void Hazirla()
    {
        if (hazir) return;
        hazir = true;

        // Pencere "ÇIKIŞ" düğmesine yer açmak için biraz uzatıldı; içerik 60 birim yukarı kaydırıldı
        pencere = ArayuzYapici.PencereYap(transform, "ProfilPaneli", "PROFİL", new Vector2(1100f, 980f));
        pencere.kapat.onClick.AddListener(Kapat);
        icerik = ArayuzYapici.Kutu(pencere.pencere, "Icerik", new Vector2(0f, 60f), new Vector2(1100f, 860f));

        yardim = OyunPencereleri.YardimYap(transform);
        CikisOnayiniKur();
    }

    // "Oyundan çıkmak istiyor musun?" küçük onay penceresi (kapalı gelir)
    private void CikisOnayiniKur()
    {
        cikis = ArayuzYapici.PencereYap(transform, "CikisOnayi", "ÇIKIŞ", new Vector2(820f, 460f));
        cikis.kapat.onClick.AddListener(CikisOnayiniKapat);

        TextMeshProUGUI soru = ArayuzYapici.Yazi(cikis.pencere, "Soru", "Oyundan çıkmak istiyor musun?", 40f, ArayuzYapici.Krem, new Vector2(0f, 50f), new Vector2(700f, 56f), TextAlignmentOptions.Center);
        soru.fontStyle = FontStyles.Bold;
        ArayuzYapici.Yazi(cikis.pencere, "Not", "İlerlemen kaydedilir.", 28f, ArayuzYapici.Krem, new Vector2(0f, -12f), new Vector2(700f, 36f), TextAlignmentOptions.Center);

        Button hayir = ArayuzYapici.Buton(cikis.pencere, "Btn_Hayir", "HAYIR", false, new Vector2(-170f, -100f), new Vector2(300f, 76f), 34f);
        hayir.onClick.AddListener(CikisOnayiniKapat);

        Button evet = ArayuzYapici.Buton(cikis.pencere, "Btn_Evet", "EVET", true, new Vector2(170f, -100f), new Vector2(300f, 76f), 34f);
        evet.onClick.AddListener(OyundanCik);

        cikis.kok.SetActive(false);
    }

    private void CikisOnayiniAc()
    {
        cikis.kok.SetActive(true);
        cikis.kok.transform.SetAsLastSibling();
    }

    private void CikisOnayiniKapat()
    {
        cikis.kok.SetActive(false);
    }

    private void OyundanCik()
    {
        // İlerleme çıkarken VeriYoneticisi tarafından da kaydedilir; yine de önce kaydet
        if (VeriYoneticisi.Instance != null) VeriYoneticisi.Instance.Kaydet();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Pencere her açıldığında bilgiler yeniden yazılır
    private void Doldur()
    {
        for (int i = icerik.childCount - 1; i >= 0; i--)
        {
            GameObject eski = icerik.GetChild(i).gameObject;
            eski.SetActive(false);
            Destroy(eski);
        }

        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v == null) return;

        // --- ÜST KISIM: rozet, unvan, seviye, XP çubuğu ---
        Image rozet = ArayuzYapici.Resim(icerik, "Rozet", null, new Color(0.86f, 0.64f, 0.55f, 1f), new Vector2(-390f, 190f), new Vector2(200f, 200f), 0f);
        if (rozetSprite != null)
        {
            rozet.sprite = rozetSprite;
            rozet.color = Color.white;
            rozet.preserveAspect = true;
        }
        rozet.raycastTarget = false;

        TextMeshProUGUI unvan = ArayuzYapici.Yazi(icerik, "Unvan", UnvanBul(v.oyuncuSeviye), 40f, ArayuzYapici.AltinRengi, new Vector2(130f, 250f), new Vector2(700f, 56f), TextAlignmentOptions.Left);
        unvan.fontStyle = FontStyles.Bold;

        TextMeshProUGUI seviye = ArayuzYapici.Yazi(icerik, "Seviye", "SEVİYE " + v.oyuncuSeviye, 66f, ArayuzYapici.Krem, new Vector2(130f, 185f), new Vector2(700f, 76f), TextAlignmentOptions.Left);
        seviye.fontStyle = FontStyles.Bold;

        // XP çubuğu (altın dolgu)
        Image zemin = ArayuzYapici.Resim(icerik, "XpZemin", null, new Color(0.13f, 0.05f, 0.09f, 1f), new Vector2(130f, 125f), new Vector2(700f, 34f), 0f);
        zemin.raycastTarget = false;

        float oran = v.EnYuksekSeviye ? 1f : Mathf.Clamp01(v.SeviyeOrani());
        if (oran > 0.01f)
        {
            GameObject dolguObje = new GameObject("XpDolgu", typeof(RectTransform), typeof(Image));
            dolguObje.transform.SetParent(zemin.transform, false);
            RectTransform dr = dolguObje.GetComponent<RectTransform>();
            dr.anchorMin = new Vector2(0f, 0f);
            dr.anchorMax = new Vector2(oran, 1f);
            dr.offsetMin = new Vector2(3f, 3f);
            dr.offsetMax = new Vector2(-3f, -3f);
            Image dolgu = dolguObje.GetComponent<Image>();
            dolgu.color = ArayuzYapici.AltinRengi;
            dolgu.raycastTarget = false;
        }

        string xpMetni = v.EnYuksekSeviye ? "En yüksek seviyedesin" : (v.Deneyim + " / " + v.SonrakiSeviyeXp + " XP");
        ArayuzYapici.Yazi(icerik, "XpYazisi", xpMetni, 28f, ArayuzYapici.Krem, new Vector2(130f, 88f), new Vector2(700f, 36f), TextAlignmentOptions.Left);

        // --- ORTA KISIM: bilgi kartları ---
        KiyafetKatalogu katalog = KiyafetKatalogu.Al();
        int acik = 0;
        int toplam = 0;
        if (katalog != null)
        {
            toplam = katalog.urunler.Count;
            for (int i = 0; i < katalog.urunler.Count; i++)
            {
                if (v.KiyafetAcikMi(katalog.urunler[i].id)) acik++;
            }
        }

        int kazanilan = 0;
        for (int i = 0; i < v.GaleriListesi.Count; i++)
        {
            if (v.GaleriListesi[i].kazandi) kazanilan++;
        }

        KartYap("Kart_Altin", "ALTIN", v.toplamAltin.ToString("N0"), new Vector2(-330f, -25f));
        KartYap("Kart_Elmas", "ELMAS", v.toplamElmas.ToString("N0"), new Vector2(0f, -25f));
        KartYap("Kart_Kiyafet", "KIYAFET", acik + " / " + toplam, new Vector2(330f, -25f));
        KartYap("Kart_Kombin", "KOMBİN", v.GaleriListesi.Count.ToString(), new Vector2(-330f, -180f));
        KartYap("Kart_Yaris", "KAZANILAN YARIŞ", kazanilan.ToString(), new Vector2(0f, -180f));
        KartYap("Kart_Etkinlik", "ETKİNLİK", v.EtkinlikEnIyi + " / 3 yıldız", new Vector2(330f, -180f));

        // --- ALT KISIM: ses ve yardım ---
        Button ses = ArayuzYapici.Buton(icerik, "Btn_Ses", "", false, new Vector2(-250f, -315f), new Vector2(360f, 76f), 32f);
        sesYazisi = ses.GetComponentInChildren<TextMeshProUGUI>(true);
        ses.onClick.AddListener(SesDegistir);

        Sprite ikon = Resources.Load<Sprite>("Giris/giris_ikon_ses");
        if (ikon != null)
        {
            sesIkonu = ArayuzYapici.Resim(ses.transform, "Ikon", null, Color.white, new Vector2(-135f, 0f), new Vector2(56f, 56f), 0f);
            sesIkonu.sprite = ikon;
            sesIkonu.preserveAspect = true;
            sesIkonu.raycastTarget = false;

            sesKesigi = ArayuzYapici.Resim(sesIkonu.transform, "Kesik", null, new Color(0.62f, 0.10f, 0.16f, 1f), Vector2.zero, new Vector2(70f, 8f), 0f);
            sesKesigi.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -45f);
            sesKesigi.raycastTarget = false;
        }
        else
        {
            sesIkonu = null;
            sesKesigi = null;
        }
        SesGorunumunuYenile();

        Button yardimDugmesi = ArayuzYapici.Buton(icerik, "Btn_Yardim", "NASIL OYNANIR?", false, new Vector2(190f, -315f), new Vector2(440f, 76f), 32f);
        yardimDugmesi.onClick.AddListener(YardimiAc);

        Button cikisDugmesi = ArayuzYapici.Buton(icerik, "Btn_Cikis", "OYUNDAN ÇIK", true, new Vector2(0f, -420f), new Vector2(440f, 76f), 32f);
        cikisDugmesi.onClick.AddListener(CikisOnayiniAc);
    }

    private void KartYap(string ad, string etiket, string deger, Vector2 konum)
    {
        Image kart = ArayuzYapici.Resim(icerik, ad, "ui_kart_koyu", new Color(0.30f, 0.13f, 0.20f, 1f), konum, new Vector2(300f, 140f), 30f);
        kart.raycastTarget = false;

        ArayuzYapici.Yazi(kart.transform, "Etiket", etiket, 26f, ArayuzYapici.Krem, new Vector2(0f, 36f), new Vector2(260f, 34f), TextAlignmentOptions.Center);

        TextMeshProUGUI d = ArayuzYapici.Yazi(kart.transform, "Deger", deger, 46f, ArayuzYapici.AltinRengi, new Vector2(0f, -16f), new Vector2(260f, 64f), TextAlignmentOptions.Center);
        d.fontStyle = FontStyles.Bold;
    }

    private void SesDegistir()
    {
        OyunAyarlari.SesAcik = !OyunAyarlari.SesAcik;
        SesGorunumunuYenile();
    }

    private void SesGorunumunuYenile()
    {
        bool acik = OyunAyarlari.SesAcik;
        if (sesYazisi != null) sesYazisi.text = acik ? "SES: AÇIK" : "SES: KAPALI";
        if (sesIkonu != null) sesIkonu.color = acik ? Color.white : new Color(1f, 1f, 1f, 0.55f);
        if (sesKesigi != null) sesKesigi.gameObject.SetActive(!acik);
    }

    private void YardimiAc()
    {
        yardim.kok.SetActive(true);
        yardim.kok.transform.SetAsLastSibling();
    }

    // Seviyeye göre unvan
    private static string UnvanBul(int seviye)
    {
        if (seviye < 3) return "Çırak Tasarımcı";
        if (seviye < 6) return "Genç Stilist";
        if (seviye < 10) return "Moda Tasarımcısı";
        if (seviye < 16) return "Podyum Yıldızı";
        if (seviye < 25) return "Moda Ustası";
        if (seviye < 40) return "Stil Efsanesi";
        return "Sihirli Podyum Kraliçesi";
    }
}