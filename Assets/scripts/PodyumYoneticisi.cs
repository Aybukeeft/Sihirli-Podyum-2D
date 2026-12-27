using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Rakip botun rastgele seçeceği kıyafet sprite'ları (her kategori için bir liste)
[System.Serializable]
public class KiyafetHavuzu
{
    public Sprite[] sprite;
}

public class PodyumYoneticisi : MonoBehaviour
{
    [Header("1. Sahne İsimleri")]
    public string homeSahneAdi = "Sayfa_Home";
    public string designSahneAdi = "Sayfa_Design";

    [Header("2. Konsept (Üstte Gösterilen)")]
    public TextMeshProUGUI konseptText;      // "Gece Yarısı Şıklığı"
    public Image[] paletKareleri;            // Konsept renk paleti kareleri (opsiyonel, en fazla 3)

    [Header("3. Manken Katmanları (Sırayla: 0 Üst, 1 Alt, 2 Ayakkabı, 3 Aksesuar)")]
    public Image[] oyuncuKatmanlari = new Image[4];   // Soldaki manken
    public Image[] rakipKatmanlari = new Image[4];    // Sağdaki manken

    [Header("4. Rakip Bot Kıyafet Havuzu (Sırayla: 0 Üst, 1 Alt, 2 Ayakkabı, 3 Aksesuar)")]
    public KiyafetHavuzu[] botHavuzlari = new KiyafetHavuzu[4];
    [Range(0f, 1f)] public float botParcaOlasiligi = 0.8f;
    public float botBoyamaMin = 0.3f;        // Botun boyama oranı alt sınırı
    public float botBoyamaMax = 0.9f;        // Botun boyama oranı üst sınırı
    public float botDoygunluk = 0.55f;
    public float botParlaklik = 0.95f;

    [Header("5. Yarış Arayüzü")]
    public Slider kazanmaCubugu;             // Min: 0, Max: 100 (kodla da ayarlanır)
    public TextMeshProUGUI yuzdeText;        // "%64"
    public Button yarisButonu;               // YARIŞ
    public Button tasarimaDonButonu;         // Opsiyonel: yarıştan önce Tasarım'a dönüş
    public TextMeshProUGUI bilgiText;        // Opsiyonel: "Önce Tasarım'da kombin hazırla" gibi uyarılar
    public float cubukSuresi = 2.4f;

    [Header("6. Sonuç Paneli (Yarış bitince açılır)")]
    public GameObject sonucPaneli;
    public TextMeshProUGUI sonucBaslikText;  // "KAZANDIN! Kazanma Oranı %72"
    public TextMeshProUGUI sonucOdulText;    // "+500 Altın, +25 Elmas, +1 Seviye"
    public TextMeshProUGUI puanTablosuText;  // Opsiyonel: ölçüt ölçüt puanlar
    public Button galeriyeKaydetButonu;
    public TextMeshProUGUI galeriyeKaydetYazisi;
    public Button devamEtButonu;
    private TextMeshProUGUI sonucYuzdeText;     // Kodla yapılan süslü panelde "Kazanma Oranı %72" yazısı

    [Header("7. Puan Ağırlıkları (toplamı 1.0 olmalı)")]
    public float agirlikTamlik = 0.20f;      // Kombin Tamlığı
    public float agirlikBoyama = 0.25f;      // Boyama Oranı
    public float agirlikKonsept = 0.30f;     // Günün Konsepti Renk Uyumu
    public float agirlikCesitlilik = 0.15f;  // Araç/Renk Çeşitliliği
    public float halkSapmasi = 10f;          // Halk Oylaması Sapması (±)
    public float tamBoyamaOrani = 0.5f;      // Parçanın bu oranı boyanınca boyama puanı tam sayılır
    public float renkToleransi = 70f;        // Palet renginden bu kadar derece uzaklaşınca uyum 0 olur

    [Header("8. Ödüller")]
    public int kazanmaAltin = 500;
    public int kazanmaElmas = 25;
    public int kazanmaSeviye = 1;
    public int kaybetmeAltin = 100;

    // --- ÇALIŞMA DEĞİŞKENLERİ ---
    private bool yarisBasladi = false;
    private bool yarisBitti = false;
    private bool galeriyeKaydedildi = false;

    private bool[] botVar = new bool[4];
    private float[] botTon = new float[] { -1f, -1f, -1f, -1f };
    private float[] botBoyama = new float[4];
    private int botAracSayisi = 1;

    private int sonYuzde = 50;
    private bool sonKazandi = false;
    private int sonSapma = 0;
    private float[] sonOyuncuPuanlari = new float[4];
    private float[] sonRakipPuanlari = new float[4];

    void Start()
    {
        ZorlukVeOdulleriAyarla();
        OtomatikBagla();
        AyakkabiAksesuarKatmanlariniKur();
        SonucPaneliniOlustur();
        ButonlariBagla();
        TurHazirla();
    }

    // --- OYUN ZORLUĞU VE ÖDÜLLER ---
    // Sahnedeki Inspector değerleri eski kalabildiği için burada kodla belirlenir.
    // Zorluğu değiştirmek istersen sadece aşağıdaki sayıları değiştir.
    private void ZorlukVeOdulleriAyarla()
    {
        // Ödüller (ödül + kıyafet fiyatları dengeli olsun diye VeriYoneticisi'nde tutulur)
        kazanmaAltin = VeriYoneticisi.YARIS_KAZANMA_ALTIN;
        kazanmaElmas = VeriYoneticisi.YARIS_KAZANMA_ELMAS;
        kaybetmeAltin = VeriYoneticisi.YARIS_KAYBETME_ALTIN;

        // Rakip bot biraz daha güçlü: daha çok parça giyer, daha çok boyar, halk oyu daha az şansa bağlı
        botParcaOlasiligi = 0.9f;
        botBoyamaMin = 0.45f;
        botBoyamaMax = 0.95f;
        halkSapmasi = 8f;
    }

    // Her iki mankende de ayakkabı (2) ve aksesuar (3) katmanı yoksa kendisi ekler
    private void AyakkabiAksesuarKatmanlariniKur()
    {
        if (oyuncuKatmanlari == null || oyuncuKatmanlari.Length < 4) System.Array.Resize(ref oyuncuKatmanlari, 4);
        if (rakipKatmanlari == null || rakipKatmanlari.Length < 4) System.Array.Resize(ref rakipKatmanlari, 4);

        KatmanlariKur(oyuncuKatmanlari, "Manken_Oyuncu");
        KatmanlariKur(rakipKatmanlari, "Manken_Rakip");
    }

    private void KatmanlariKur(Image[] katmanlar, string mankenAdi)
    {
        Image manken = MankenParcaYerlestirici.MankenBul(katmanlar);
        if (manken == null)
        {
            GameObject bulunan = GameObject.Find(mankenAdi);
            if (bulunan != null) manken = bulunan.GetComponent<Image>();
        }
        if (manken == null)
        {
            Debug.LogWarning("Podyum: '" + mankenAdi + "' mankeni bulunamadı, ayakkabı/aksesuar katmanı kurulamadı.");
            return;
        }

        katmanlar[2] = MankenParcaYerlestirici.KatmanHazirla(katmanlar[2], manken, 2);
        katmanlar[3] = MankenParcaYerlestirici.KatmanHazirla(katmanlar[3], manken, 3);
    }

    // --- OTOMATİK BAĞLAMA ---
    // Inspector'da boş bırakılan kutuları sahnedeki isimlerden bulur.
    // Elle doldurduğun kutulara dokunmaz.
    private void OtomatikBagla()
    {
        if (kazanmaCubugu == null)
        {
            Slider[] cubuklar = FindObjectsByType<Slider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < cubuklar.Length; i++)
            {
                if (cubuklar[i].name == "OylamaCubugu") { kazanmaCubugu = cubuklar[i]; break; }
            }
        }

        if (yarisButonu == null)
        {
            Button[] butonlar = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < butonlar.Length; i++)
            {
                if (butonlar[i].name == "Btn_Yaris") { yarisButonu = butonlar[i]; break; }
            }
        }

        // Eski tasarımdan kalan yer tutucu yazılar: içeriklerine bakarak bulunur
        TextMeshProUGUI[] yazilar = FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < yazilar.Length; i++)
        {
            string icerik = yazilar[i].text;
            if (string.IsNullOrEmpty(icerik)) continue;

            if (yuzdeText == null && icerik.Contains("YuzdeAText")) yuzdeText = yazilar[i];
            else if (bilgiText == null && icerik.Contains("SonucText")) bilgiText = yazilar[i];
            else if (konseptText == null && icerik.Contains("SureText")) konseptText = yazilar[i];
            else if (icerik.Contains("YuzdeBText")) yazilar[i].text = "";
        }
    }

    // Butonları kodla bağlar (sahnedeki eski On Click bağlantıları kapatılır)
    private void ButonlariBagla()
    {
        ButonBagla(yarisButonu, YarisiBaslat);
        ButonBagla(galeriyeKaydetButonu, GaleriyeKaydet);
        ButonBagla(devamEtButonu, DevamEt);
        ButonBagla(tasarimaDonButonu, TasarimaDon);
    }

    private void ButonBagla(Button buton, UnityAction eylem)
    {
        if (buton == null) return;

        int sayi = buton.onClick.GetPersistentEventCount();
        for (int i = 0; i < sayi; i++)
        {
            buton.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
        }

        buton.onClick.RemoveAllListeners();
        buton.onClick.AddListener(eylem);
    }

    // Sonuç paneli sahnede yoksa, senin arayüz görsellerinle süslü bir tane kodla oluşturur
    private void SonucPaneliniOlustur()
    {
        if (sonucPaneli != null) return;

        Canvas tuval = GetComponentInParent<Canvas>();
        if (tuval == null) tuval = FindFirstObjectByType<Canvas>();
        if (tuval == null) return;
        if (tuval.rootCanvas != null) tuval = tuval.rootCanvas;

        PencereGorunumu g = ArayuzYapici.PencereYap(tuval.transform, "SonucPaneli", "SONUÇ", new Vector2(1100f, 700f));
        g.kok.transform.SetAsLastSibling();
        if (g.kapat != null) g.kapat.gameObject.SetActive(false);   // Sonuçta X yok, Devam Et var

        Transform p = g.pencere;

        // Levhadaki büyük yazı: KAZANDIN! / KAYBETTİN
        sonucBaslikText = g.baslik;

        // Kazanma oranı (altın renkli, büyük)
        sonucYuzdeText = ArayuzYapici.Yazi(p, "YuzdeYazisi", "", 46f, ArayuzYapici.AltinRengi, new Vector2(0f, 175f), new Vector2(900f, 64f), TextAlignmentOptions.Center);
        sonucYuzdeText.fontStyle = FontStyles.Bold;

        // Ödül satırı
        sonucOdulText = ArayuzYapici.Yazi(p, "OdulYazisi", "", 34f, ArayuzYapici.Krem, new Vector2(0f, 112f), new Vector2(940f, 52f), TextAlignmentOptions.Center);

        // Puan tablosu kutusu
        Image kutu = ArayuzYapici.Resim(p, "PuanKutusu", "ui_satir", new Color(0.50f, 0.26f, 0.36f, 1f), new Vector2(0f, -45f), new Vector2(940f, 220f), 26f);
        kutu.raycastTarget = false;
        puanTablosuText = ArayuzYapici.Yazi(kutu.transform, "PuanTablosu", "", 28f, ArayuzYapici.Krem, Vector2.zero, new Vector2(860f, 180f), TextAlignmentOptions.Center);
        puanTablosuText.lineSpacing = 6f;

        // Butonlar
        galeriyeKaydetButonu = ArayuzYapici.Buton(p, "Btn_GaleriyeKaydet", "GALERİYE KAYDET", true, new Vector2(-250f, -235f), new Vector2(440f, 84f), 32f);
        galeriyeKaydetYazisi = galeriyeKaydetButonu.GetComponentInChildren<TextMeshProUGUI>(true);
        devamEtButonu = ArayuzYapici.Buton(p, "Btn_DevamEt", "DEVAM ET", false, new Vector2(250f, -235f), new Vector2(440f, 84f), 34f);

        sonucPaneli = g.kok;
    }

    private TextMeshProUGUI YaziOlustur(Transform ebeveyn, string ad, TMP_FontAsset font, float boyut, Vector2 konum, Vector2 olcu, TextAlignmentOptions hiza, Color renk)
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
        t.alignment = hiza;
        t.color = renk;
        t.raycastTarget = false;
        t.text = "";
        return t;
    }

    private Button ButonOlustur(Transform ebeveyn, string ad, TMP_FontAsset font, string yazi, Vector2 konum, Vector2 olcu, out TextMeshProUGUI etiket)
    {
        GameObject go = new GameObject(ad, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(ebeveyn, false);

        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = konum;
        r.sizeDelta = olcu;

        Image gorsel = go.GetComponent<Image>();
        gorsel.color = new Color(0.85f, 0.66f, 0.36f, 1f);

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
        etiket.fontSize = 36f;
        etiket.alignment = TextAlignmentOptions.Center;
        etiket.color = new Color(0.25f, 0.1f, 0.12f, 1f);
        etiket.raycastTarget = false;
        etiket.text = yazi;

        return buton;
    }

    // Podyuma her girildiğinde ekranı yeni yarışmaya hazırlar
    private void TurHazirla()
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;

        yarisBasladi = false;
        yarisBitti = false;
        galeriyeKaydedildi = false;

        if (kazanmaCubugu != null)
        {
            kazanmaCubugu.minValue = 0f;
            kazanmaCubugu.maxValue = 100f;
            kazanmaCubugu.wholeNumbers = false;
        }

        Konsept k = (v != null) ? v.AktifKonsept : null;
        if (konseptText != null) konseptText.text = (k != null) ? k.ad : "";
        PaletiGoster(k);

        // Soldaki manken: Design sayfasından gelen boyalı parçalar
        for (int i = 0; i < 4; i++)
        {
            Sprite s = (v != null) ? v.SonBoyananGetir(i) : null;
            KatmanGoster(oyuncuKatmanlari, i, s, Color.white);
        }

        BotuOlustur();
        YuzdeGoster(50f);

        if (sonucPaneli != null) sonucPaneli.SetActive(false);
        if (bilgiText != null) bilgiText.text = "";
        if (yarisButonu != null) yarisButonu.interactable = true;
        if (tasarimaDonButonu != null) tasarimaDonButonu.interactable = true;

        // Bu konsept için zaten yarışıldıysa tekrar ödül kazanılamaz
        if (v != null && v.konseptYarisildi)
        {
            KonseptTamamlandiGoster();
            return;
        }

        if (!OyuncuKombiniVarMi())
        {
            if (bilgiText != null) bilgiText.text = "Önce Tasarım sayfasında bir kombin hazırla.";
            if (yarisButonu != null) yarisButonu.interactable = false;
        }
    }

    private void KonseptTamamlandiGoster()
    {
        if (yarisButonu != null) yarisButonu.interactable = false;
        if (tasarimaDonButonu != null) tasarimaDonButonu.interactable = false;

        if (sonucPaneli != null) sonucPaneli.SetActive(true);
        if (sonucBaslikText != null) sonucBaslikText.text = "Bu konsept tamamlandı";
        if (sonucYuzdeText != null) sonucYuzdeText.text = "";
        if (sonucOdulText != null) sonucOdulText.text = "Yeni konsepte geçmek için Devam Et'e bas.";
        if (puanTablosuText != null) puanTablosuText.text = "";
        if (galeriyeKaydetButonu != null) galeriyeKaydetButonu.gameObject.SetActive(false);
    }

    private bool OyuncuKombiniVarMi()
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v == null) return false;

        for (int i = 0; i < 4; i++)
        {
            if (v.SonBoyananGetir(i) != null) return true;
        }
        return false;
    }

    private void PaletiGoster(Konsept k)
    {
        if (paletKareleri == null) return;

        for (int i = 0; i < paletKareleri.Length; i++)
        {
            if (paletKareleri[i] == null) continue;

            bool var = (k != null && k.tonlar != null && i < k.tonlar.Length);
            paletKareleri[i].gameObject.SetActive(var);
            if (var) paletKareleri[i].color = Color.HSVToRGB(Mathf.Repeat(k.tonlar[i], 360f) / 360f, 0.62f, 0.85f);
        }
    }

    private void KatmanGoster(Image[] katmanlar, int indeks, Sprite sprite, Color renk)
    {
        if (katmanlar == null || indeks < 0 || indeks >= katmanlar.Length || katmanlar[indeks] == null) return;

        katmanlar[indeks].gameObject.SetActive(sprite != null);
        if (sprite != null)
        {
            katmanlar[indeks].sprite = sprite;
            katmanlar[indeks].color = renk;
        }
    }

    // --- RAKİP BOT ---
    private Sprite[] HavuzGetir(int kategori)
    {
        // Önce kıyafet kataloğuna bakılır (oyundaki güncel, mankene oturan parçalar). Katalog boşsa sahnedeki havuz kullanılır.
        Sprite[] katalogdakiHavuz = KatalogHavuzu(kategori);
        return (katalogdakiHavuz != null) ? katalogdakiHavuz : SahneHavuzu(kategori);
    }

    private Sprite[] SahneHavuzu(int kategori)
    {
        if (botHavuzlari == null || kategori < 0 || kategori >= botHavuzlari.Length || botHavuzlari[kategori] == null)
            return null;

        Sprite[] havuz = botHavuzlari[kategori].sprite;
        return (havuz != null && havuz.Length > 0) ? havuz : null;
    }

    // Rakip botun giyeceği parçalar kıyafet kataloğundan alınır
    private Sprite[] KatalogHavuzu(int kategori)
    {
        KiyafetKatalogu katalog = KiyafetKatalogu.Al();
        if (katalog == null) return null;

        List<Sprite> liste = new List<Sprite>();
        for (int i = 0; i < katalog.urunler.Count; i++)
        {
            KiyafetKatalogu.Urun u = katalog.urunler[i];
            if (u != null && u.kategori == kategori && u.sprite != null) liste.Add(u.sprite);
        }
        return (liste.Count > 0) ? liste.ToArray() : null;
    }

    private void BotuOlustur()
    {
        bool herhangiBiriVar = false;

        for (int i = 0; i < 4; i++)
        {
            botVar[i] = false;
            botTon[i] = -1f;
            botBoyama[i] = 0f;
            KatmanGoster(rakipKatmanlari, i, null, Color.white);
        }

        for (int i = 0; i < 4; i++)
        {
            Sprite[] havuz = HavuzGetir(i);
            if (havuz != null && Random.value <= botParcaOlasiligi)
            {
                BotParcaEkle(i, havuz);
                herhangiBiriVar = true;
            }
        }

        // Hiç parça seçilmediyse ilk uygun kategoriden bir parça zorla
        if (!herhangiBiriVar)
        {
            for (int i = 0; i < 4; i++)
            {
                Sprite[] havuz = HavuzGetir(i);
                if (havuz != null)
                {
                    BotParcaEkle(i, havuz);
                    break;
                }
            }
        }

        botAracSayisi = Random.Range(1, 5); // 1-4 araç
    }

    private void BotParcaEkle(int kategori, Sprite[] havuz)
    {
        Sprite secilen = havuz[Random.Range(0, havuz.Length)];
        float ton01 = Random.value;
        Color renk = Color.HSVToRGB(ton01, botDoygunluk, botParlaklik);

        KatmanGoster(rakipKatmanlari, kategori, secilen, renk);

        botVar[kategori] = true;
        botTon[kategori] = ton01 * 360f;
        botBoyama[kategori] = Random.Range(botBoyamaMin, botBoyamaMax);
    }

    // --- PUANLAMA ---
    private float RenkUyumu(float ton, Konsept k)
    {
        if (k == null || k.tonlar == null || k.tonlar.Length == 0) return 0f;

        float enYakin = 360f;
        for (int i = 0; i < k.tonlar.Length; i++)
        {
            float d = Mathf.Abs(ton - k.tonlar[i]) % 360f;
            if (d > 180f) d = 360f - d;
            if (d < enYakin) enYakin = d;
        }

        return Mathf.Max(0f, 1f - enYakin / Mathf.Max(1f, renkToleransi));
    }

    // Dönen dizi: [0] Kombin Tamlığı, [1] Boyama Oranı, [2] Konsept Renk Uyumu, [3] Araç/Renk Çeşitliliği (hepsi 0-100)
    private float[] PuanHesapla(bool[] var, float[] boyama, float[] ton, int aracSayisi, Konsept k)
    {
        int parcaSayisi = 0;
        float boyamaToplam = 0f;
        float uyumToplam = 0f;
        bool[] kova = new bool[8]; // 45 derecelik renk kovaları
        int kovaSayisi = 0;

        for (int i = 0; i < 4; i++)
        {
            if (!var[i]) continue;

            parcaSayisi++;
            boyamaToplam += Mathf.Clamp01(boyama[i] / Mathf.Max(0.01f, tamBoyamaOrani));

            if (ton[i] >= 0f)
            {
                uyumToplam += RenkUyumu(ton[i], k);

                int kovaNo = Mathf.RoundToInt(ton[i] / 45f) % 8;
                if (!kova[kovaNo])
                {
                    kova[kovaNo] = true;
                    kovaSayisi++;
                }
            }
        }

        float tamlik = parcaSayisi / 4f * 100f;
        float boyamaPuani = (parcaSayisi > 0) ? boyamaToplam / parcaSayisi * 100f : 0f;
        float uyumPuani = (parcaSayisi > 0) ? uyumToplam / parcaSayisi * 100f : 0f;
        float cesitlilik = (Mathf.Clamp01(aracSayisi / 4f) * 0.5f + Mathf.Clamp01(kovaSayisi / 4f) * 0.5f) * 100f;

        return new float[] { tamlik, boyamaPuani, uyumPuani, cesitlilik };
    }

    private float AgirlikliToplam(float[] puanlar)
    {
        return puanlar[0] * agirlikTamlik
             + puanlar[1] * agirlikBoyama
             + puanlar[2] * agirlikKonsept
             + puanlar[3] * agirlikCesitlilik;
    }

    // --- YARIŞ ---
    // "YARIŞ" butonunun On Click'ine bağlanacak
    public void YarisiBaslat()
    {
        if (yarisBasladi || yarisBitti) return;

        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v == null)
        {
            Debug.LogError("VeriYoneticisi bulunamadı! Sahneye VeriYoneticisi objesi eklenmeli.");
            return;
        }
        if (v.konseptYarisildi || !OyuncuKombiniVarMi()) return;

        yarisBasladi = true;
        if (yarisButonu != null) yarisButonu.interactable = false;
        if (tasarimaDonButonu != null) tasarimaDonButonu.interactable = false;
        if (bilgiText != null) bilgiText.text = "";

        Konsept k = v.AktifKonsept;

        // Oyuncu verisi
        bool[] oyuncuVar = new bool[4];
        bool herhangiBoyama = false;
        for (int i = 0; i < 4; i++)
        {
            oyuncuVar[i] = (v.SonBoyananGetir(i) != null);
            if (oyuncuVar[i] && v.parcaBoyamaOrani[i] > 0f) herhangiBoyama = true;
        }

        int oyuncuAracSayisi = v.KullanilanAracSayisi();
        if (herhangiBoyama) oyuncuAracSayisi = Mathf.Max(1, oyuncuAracSayisi);

        sonOyuncuPuanlari = PuanHesapla(oyuncuVar, v.parcaBoyamaOrani, v.parcaBaskinTon, oyuncuAracSayisi, k);
        sonRakipPuanlari = PuanHesapla(botVar, botBoyama, botTon, botAracSayisi, k);

        float oyuncuToplam = AgirlikliToplam(sonOyuncuPuanlari);
        float rakipToplam = AgirlikliToplam(sonRakipPuanlari);
        float toplam = oyuncuToplam + rakipToplam;

        sonSapma = Mathf.RoundToInt(Random.Range(-halkSapmasi, halkSapmasi));
        float taban = (toplam > 0f) ? oyuncuToplam / toplam * 100f : 50f;

        sonYuzde = Mathf.Clamp(Mathf.RoundToInt(taban + sonSapma), 5, 95);
        sonKazandi = sonYuzde >= 50;

        StartCoroutine(YarisAnimasyonu());
    }

    private IEnumerator YarisAnimasyonu()
    {
        float sure = Mathf.Max(0.1f, cubukSuresi);
        float gecen = 0f;

        while (gecen < sure)
        {
            gecen += Time.deltaTime;
            float t = Mathf.Clamp01(gecen / sure);
            float yumusak = 1f - Mathf.Pow(1f - t, 3f); // Başta hızlı, sonda yavaşlayan kayma
            YuzdeGoster(Mathf.Lerp(50f, sonYuzde, yumusak));
            yield return null;
        }

        YuzdeGoster(sonYuzde);
        YarisiBitir();
    }

    private void YuzdeGoster(float deger)
    {
        if (kazanmaCubugu != null) kazanmaCubugu.value = deger;
        if (yuzdeText != null) yuzdeText.text = "%" + Mathf.RoundToInt(deger);
    }

    private void YarisiBitir()
    {
        yarisBitti = true;

        VeriYoneticisi v = VeriYoneticisi.Instance;
        string odulMetni;

        if (sonKazandi)
        {
            v.ParaEkle(kazanmaAltin, kazanmaElmas);
            int kazanmaXp = VeriYoneticisi.XpDegeri(GorevTuru.PodyumaCik) + VeriYoneticisi.XpDegeri(GorevTuru.PodyumuKazan);
            odulMetni = "+" + kazanmaAltin + " Altın, +" + kazanmaElmas + " Elmas, +" + kazanmaXp + " XP"; // XP aşağıda GorevIlerle ile verilir
        }
        else
        {
            v.ParaEkle(kaybetmeAltin, 0);
            odulMetni = "+" + kaybetmeAltin + " Altın, +" + VeriYoneticisi.XpDegeri(GorevTuru.PodyumaCik) + " XP (Teselli Ödülü)";
        }

        v.YarisiTamamla();

        // Günlük görevler: yarışa katıldın, kazandıysan "yarış kazan" da sayılır
        v.GorevIlerle(GorevTuru.PodyumaCik, 1);
        if (sonKazandi) v.GorevIlerle(GorevTuru.PodyumuKazan, 1);

        if (sonucPaneli != null)
        {
            sonucPaneli.SetActive(true);
            sonucPaneli.transform.SetAsLastSibling();   // Her şeyin üstünde görünsün
        }
        if (sonucBaslikText != null)
        {
            if (sonucYuzdeText != null)
            {
                // Süslü panel: levhada KAZANDIN!/KAYBETTİN, altında oran
                sonucBaslikText.text = sonKazandi ? "KAZANDIN!" : "KAYBETTİN";
                sonucYuzdeText.text = "Kazanma Oranı %" + sonYuzde;
            }
            else
            {
                sonucBaslikText.text = (sonKazandi ? "KAZANDIN!" : "KAYBETTİN") + "  Kazanma Oranı %" + sonYuzde;
            }
        }
        if (sonucOdulText != null) sonucOdulText.text = odulMetni;
        if (puanTablosuText != null) puanTablosuText.text = PuanTablosuMetni();

        if (galeriyeKaydetButonu != null)
        {
            galeriyeKaydetButonu.gameObject.SetActive(true);
            galeriyeKaydetButonu.interactable = true;
        }
        if (galeriyeKaydetYazisi != null) galeriyeKaydetYazisi.text = "GALERİYE KAYDET";

        Debug.Log("Yarış bitti. " + (sonKazandi ? "Kazandın" : "Kaybettin") + " %" + sonYuzde + " | " + odulMetni);
    }

    private string PuanTablosuMetni()
    {
        string[] adlar = { "Kombin Tamlığı", "Boyama Oranı", "Konsept Renk Uyumu", "Araç/Renk Çeşitliliği" };
        float[] agirliklar = { agirlikTamlik, agirlikBoyama, agirlikKonsept, agirlikCesitlilik };

        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < 4; i++)
        {
            sb.AppendLine(adlar[i] + " (%" + Mathf.RoundToInt(agirliklar[i] * 100f) + "):  Sen "
                + Mathf.RoundToInt(sonOyuncuPuanlari[i]) + "  -  Rakip " + Mathf.RoundToInt(sonRakipPuanlari[i]));
        }
        sb.Append("Halk Oylaması Sapması: " + (sonSapma >= 0 ? "+" : "") + sonSapma + "%");
        return sb.ToString();
    }

    // --- SONUÇ BUTONLARI ---
    // "Galeriye Kaydet" butonunun On Click'ine bağlanacak (sadece oyuncu basarsa kaydedilir)
    public void GaleriyeKaydet()
    {
        if (!yarisBitti || galeriyeKaydedildi) return;

        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v == null) return;

        Sprite[] parcalar = new Sprite[4];
        for (int i = 0; i < 4; i++) parcalar[i] = v.SonBoyananGetir(i);

        Konsept k = v.AktifKonsept;
        v.GaleriyeKaydet((k != null) ? k.ad : "Konsept", sonYuzde, sonKazandi, parcalar);

        galeriyeKaydedildi = true;
        if (galeriyeKaydetButonu != null) galeriyeKaydetButonu.interactable = false;
        if (galeriyeKaydetYazisi != null) galeriyeKaydetYazisi.text = "KAYDEDİLDİ";
    }

    // "Devam Et" butonunun On Click'ine bağlanacak: sıradaki konsept + Home sahnesi
    public void DevamEt()
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;

        if (v == null)
        {
            SceneManager.LoadScene(homeSahneAdi);
            return;
        }

        if (!yarisBitti && !v.konseptYarisildi) return;

        v.SonrakiKonsept();
        v.TasarimiSifirla();
        v.SahneYukle(homeSahneAdi);
    }

    // Yarıştan önce Tasarım sayfasına dönmek isteyen buton için (opsiyonel)
    public void TasarimaDon()
    {
        if (yarisBasladi || yarisBitti) return;

        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v != null) v.SahneYukle(designSahneAdi);
        else SceneManager.LoadScene(designSahneAdi);
    }
}