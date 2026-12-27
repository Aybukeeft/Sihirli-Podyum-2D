using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Home ekranındaki "Etkinlikler" penceresi: "Moda Haftası: Kıyafet Eşleştirme" mini oyunu.
//
// Nasıl oynanır: Oyun başlayınca 12 kart kısa süre açık kalır, sonra kapanır. Oyuncu aynı kıyafetli
// kart çiftlerini bulur. Süre 20 saniyedir. Ne kadar az hamle, o kadar çok yıldız.
// Günde 3 hak var. 3. hak reklam izleyerek kullanılır (ReklamServisi.cs).
//
// Sahneye kendin eklemene gerek yok: HomeYoneticisi oyun açılınca bunu kendisi oluşturur
// ve "Etkinlikler" butonuna basınca pencere açılır.
//
// Kartların üstündeki kıyafet resimleri KiyafetKatalogu'ndaki Üst/Alt kıyafetlerden her oyunda rastgele seçilir.
public class EtkinlikPaneli : MonoBehaviour
{
    // --- OYUN AYARLARI (istediğin gibi değiştirebilirsin) ---
    private const float SURE = 20f;           // Oyun süresi (saniye)
    private const float ONIZLEME = 1.5f;      // Başta kartların açık kaldığı süre (saniye)
    private const float BEKLEME = 1f;         // Yanlış çift kapanmadan önce açık kalma süresi (saniye)
    private const int CIFT_SAYISI = 6;        // 6 çift = 12 kart
    private const int UC_YILDIZ_HAMLE = 8;    // Bu kadar ya da daha az hamle: 3 yıldız
    private const int IKI_YILDIZ_HAMLE = 12;  // Bu kadar ya da daha az hamle: 2 yıldız, fazlası 1 yıldız
    private const float REKLAM_SURESI = 3f;   // Örnek reklam ekranının süresi (saniye)

    // Ödül (altın): [0] süre dolunca, [1] 1 yıldız, [2] 2 yıldız, [3] 3 yıldız
    private static readonly int[] OdulAltin = { 10, 20, 40, 600 };

    private const int KART_SAYISI = CIFT_SAYISI * 2;

    // Pencere parçaları
    private GameObject panelKok;
    private GameObject bilgiEkrani;
    private GameObject oyunEkrani;
    private GameObject sonucPaneli;
    private GameObject reklamPaneli;

    // Bilgi ekranı
    private TextMeshProUGUI bitisYazisi;
    private TextMeshProUGUI hakYazisi;
    private TextMeshProUGUI enIyiYazisi;
    private TextMeshProUGUI oynaYazisi;
    private Button oynaButonu;
    private Image[] hakNoktalari = new Image[3];
    private TextMeshProUGUI[] hakYazilari = new TextMeshProUGUI[3];

    // Oyun ekranı
    private TextMeshProUGUI ipucuYazisi;
    private TextMeshProUGUI hamleYazisi;
    private TextMeshProUGUI sureYazisi;
    private RectTransform sureDolgu;
    private Image sureDolguResmi;
    private RectTransform kartAlani;

    // Kartlar
    private RectTransform[] kartKok = new RectTransform[KART_SAYISI];
    private GameObject[] kartArka = new GameObject[KART_SAYISI];
    private GameObject[] kartOn = new GameObject[KART_SAYISI];
    private Image[] kartOnZemin = new Image[KART_SAYISI];
    private Outline[] kartParlama = new Outline[KART_SAYISI];
    private Image[] kartResim = new Image[KART_SAYISI];
    private TextMeshProUGUI[] kartHarf = new TextMeshProUGUI[KART_SAYISI];
    private Coroutine[] cevirmeler = new Coroutine[KART_SAYISI];

    // Sonuç ve reklam ekranı
    private TextMeshProUGUI sonucBaslik;
    private TextMeshProUGUI sonucMetni;
    private RectTransform yildizAlani;
    private TextMeshProUGUI tekrarYazisi;
    private Button tekrarButonu;
    private TextMeshProUGUI reklamSayaci;
    private RectTransform reklamDolgu;

    // Oyun durumu
    private int[] kartDeger = new int[KART_SAYISI];
    private bool[] kartAcik = new bool[KART_SAYISI];
    private bool[] kartEslesti = new bool[KART_SAYISI];
    private int ilkSecim = -1;
    private int hamle = 0;
    private int eslesen = 0;
    private bool kilit = true;
    private bool oynuyor = false;
    private float baslamaZamani = 0f;
    private Coroutine oyunRutini;
    private Coroutine yanlisRutini;
    private Coroutine reklamRutini;

    private bool hazir = false;
    private bool abone = false;
    private float sayac = 0f;

    // "Etkinlikler" butonunun köşesindeki kırmızı işaret (bugün hakkın varsa)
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
        // Oyun süresi (her karede)
        if (oynuyor)
        {
            float kalan = SURE - (Time.unscaledTime - baslamaZamani);
            SureyiGoster(kalan);
            if (kalan <= 0f) Bitir(false);
        }

        // Saniyede bir: rozet ve bilgi ekranındaki yazılar
        sayac += Time.unscaledDeltaTime;
        if (sayac < 1f) return;
        sayac = 0f;

        RozetiGuncelle();
        if (panelKok != null && panelKok.activeSelf && bilgiEkrani != null && bilgiEkrani.activeSelf) BilgiYenile();
    }

    // --- DIŞARIDAN KULLANIM ---

    // HomeYoneticisi: Canvas'ın altında EtkinlikSistemi objesini yapıp bunu ekler
    public static EtkinlikPaneli Olustur()
    {
        Canvas kok = ArayuzYapici.KokCanvasBul();
        if (kok == null)
        {
            Debug.LogWarning("Etkinlik paneli için Canvas bulunamadı.");
            return null;
        }

        GameObject go = new GameObject("EtkinlikSistemi", typeof(RectTransform));
        go.transform.SetParent(kok.transform, false);
        ArayuzYapici.Doldur(go.GetComponent<RectTransform>());
        return go.AddComponent<EtkinlikPaneli>();
    }

    public void Ac()
    {
        Hazirla();
        if (panelKok == null) return;

        transform.SetAsLastSibling();          // Her şeyin önünde görünsün
        panelKok.SetActive(true);
        panelKok.transform.SetAsLastSibling();

        sayac = 0f;
        BilgiEkraniniGoster();
    }

    public void Kapat()
    {
        // Oyun ortasında kapatılırsa oyun biter (harcanan hak geri gelmez)
        OyunRutinleriniDurdur();
        StopAllCoroutines();
        reklamRutini = null;
        oynuyor = false;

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

        Button etkinlikButonu = ArayuzYapici.ButonBul("Btn_Etkinlikler");
        if (etkinlikButonu != null)
        {
            Transform varOlan = etkinlikButonu.transform.Find("Rozet_Etkinlik");
            if (varOlan != null)
            {
                rozet = varOlan.gameObject;
                rozetYazisi = rozet.GetComponentInChildren<TextMeshProUGUI>(true);
            }
            else
            {
                rozetYazisi = ArayuzYapici.RozetYap(etkinlikButonu.transform, "Rozet_Etkinlik", out rozet);
            }
        }

        if (VeriYoneticisi.Instance != null)
        {
            VeriYoneticisi.Instance.VeriDegisti += RozetiGuncelle;
            abone = true;
        }
        RozetiGuncelle();
    }

    private void RozetiGuncelle()
    {
        if (rozet == null) return;

        VeriYoneticisi v = VeriYoneticisi.Instance;
        bool hakVar = (v != null && v.EtkinlikKalanHak() > 0);

        rozet.SetActive(hakVar);
        if (rozetYazisi != null) rozetYazisi.text = "!";
    }

    // --- BİLGİ EKRANI ---
    private void BilgiEkraniniGoster()
    {
        OyunRutinleriniDurdur();
        oynuyor = false;

        oyunEkrani.SetActive(false);
        sonucPaneli.SetActive(false);
        reklamPaneli.SetActive(false);
        bilgiEkrani.SetActive(true);
        BilgiYenile();
    }

    private void BilgiYenile()
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v == null) return;

        int kullanilan = v.EtkinlikKullanilanHak();
        int kalan = v.EtkinlikKalanHak();

        bitisYazisi.text = BitisMetni();
        hakYazisi.text = "Bugünkü hakkın: " + kalan + " / " + VeriYoneticisi.ETKINLIK_GUNLUK_HAK + "  (3. hak reklam izleyerek)";
        enIyiYazisi.text = "En iyi sonucun: " + (v.EtkinlikEnIyi > 0 ? v.EtkinlikEnIyi + " yıldız" : "henüz yok");

        for (int i = 0; i < 3; i++)
        {
            bool kullanildi = (i < kullanilan);
            hakNoktalari[i].color = kullanildi ? new Color(0.25f, 0.12f, 0.17f, 0.9f)
                                               : (i == 2 ? ArayuzYapici.Krem : new Color(0.97f, 0.80f, 0.40f, 1f));
            hakYazilari[i].color = kullanildi ? ArayuzYapici.Krem : ArayuzYapici.Bordo;
        }

        if (kalan <= 0) oynaYazisi.text = "HAKLAR BİTTİ";
        else if (kullanilan >= VeriYoneticisi.ETKINLIK_GUNLUK_HAK - 1) oynaYazisi.text = "REKLAM İZLE VE OYNA";
        else oynaYazisi.text = "OYNA";
        oynaButonu.interactable = (kalan > 0);
    }

    // Etkinlik her hafta Pazar gecesi biter (örnek). Kalan süreyi gün ve saat olarak yazar.
    private string BitisMetni()
    {
        DateTime simdi = DateTime.Now;
        int fark = (7 - (int)simdi.DayOfWeek) % 7;
        DateTime bitis = simdi.Date.AddDays(fark + 1);
        TimeSpan kalan = bitis - simdi;
        if (kalan.TotalSeconds < 0) kalan = TimeSpan.Zero;
        return "Etkinlik bitimine: " + (int)kalan.TotalDays + " gün " + kalan.Hours + " saat";
    }

    // "OYNA" butonu (sonuç ekranındaki "Tekrar oyna" da bunu kullanır)
    private void OynaTiklandi()
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v == null) return;

        if (v.EtkinlikKalanHak() <= 0)
        {
            v.BildirimGonder("Bugünkü haklar bitti");
            return;
        }

        // Son hak (3.) reklam izleyerek kullanılır
        if (v.EtkinlikKullanilanHak() >= VeriYoneticisi.ETKINLIK_GUNLUK_HAK - 1) ReklamIste(OyunuBaslat);
        else OyunuBaslat();
    }

    // --- REKLAM ---
    private void ReklamIste(Action tamam)
    {
        if (ReklamServisi.GercekReklamVar)
        {
            ReklamServisi.GercekReklamGoster(() =>
            {
                // Reklam bitene kadar pencere kapatıldıysa oyunu başlatma
                if (panelKok != null && panelKok.activeSelf && tamam != null) tamam();
            },
            () =>
            {
                VeriYoneticisi v = VeriYoneticisi.Instance;
                if (v != null) v.BildirimGonder("Reklam izlenmedi, hak harcanmadı");
            });
            return;
        }

        if (reklamRutini != null) StopCoroutine(reklamRutini);
        reklamRutini = StartCoroutine(OrnekReklamRutini(tamam));
    }

    // Gerçek reklam yokken 3 saniyelik örnek ekran
    private IEnumerator OrnekReklamRutini(Action tamam)
    {
        reklamPaneli.SetActive(true);
        reklamPaneli.transform.SetAsLastSibling();

        float gecen = 0f;
        while (gecen < REKLAM_SURESI)
        {
            gecen += Time.unscaledDeltaTime;
            float oran = Mathf.Clamp01(gecen / REKLAM_SURESI);
            reklamDolgu.anchorMax = new Vector2(oran, 1f);
            reklamSayaci.text = Mathf.CeilToInt(Mathf.Max(0f, REKLAM_SURESI - gecen)) + " sn";
            yield return null;
        }

        reklamPaneli.SetActive(false);
        reklamRutini = null;
        if (tamam != null) tamam();
    }

    private void ReklamdanVazgec()
    {
        if (reklamRutini != null) StopCoroutine(reklamRutini);
        reklamRutini = null;
        reklamPaneli.SetActive(false);
    }

    // --- OYUN ---
    private void OyunuBaslat()
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v == null || !v.EtkinlikHakKullan()) return;

        OyunRutinleriniDurdur();

        bilgiEkrani.SetActive(false);
        sonucPaneli.SetActive(false);
        reklamPaneli.SetActive(false);
        oyunEkrani.SetActive(true);

        hamle = 0;
        eslesen = 0;
        ilkSecim = -1;
        kilit = true;
        oynuyor = false;

        HamleYaz();
        SureyiGoster(SURE);
        ipucuYazisi.text = "Ezberle! Kartlar kısa süre açık";

        KartlariDagit();
        for (int i = 0; i < KART_SAYISI; i++) KartCevir(i, true, false); // Hepsi açık başlar

        oyunRutini = StartCoroutine(OyunAkisi());
    }

    private IEnumerator OyunAkisi()
    {
        yield return new WaitForSecondsRealtime(ONIZLEME);

        for (int i = 0; i < KART_SAYISI; i++) KartCevir(i, false, true);
        yield return new WaitForSecondsRealtime(0.3f);

        ipucuYazisi.text = "Eşleştir!";
        kilit = false;
        oynuyor = true;
        baslamaZamani = Time.unscaledTime;
        oyunRutini = null;
    }

    private void OyunRutinleriniDurdur()
    {
        if (oyunRutini != null) StopCoroutine(oyunRutini);
        if (yanlisRutini != null) StopCoroutine(yanlisRutini);
        oyunRutini = null;
        yanlisRutini = null;
    }

    private void KartaBasildi(int i)
    {
        if (!oynuyor || kilit || kartAcik[i] || kartEslesti[i]) return;

        kartAcik[i] = true;
        KartCevir(i, true, true);

        if (ilkSecim < 0)
        {
            ilkSecim = i;
            return;
        }

        int a = ilkSecim;
        ilkSecim = -1;
        hamle++;
        HamleYaz();

        if (kartDeger[a] == kartDeger[i])
        {
            kartEslesti[a] = true;
            kartEslesti[i] = true;
            EslesmeIsaretle(a);
            EslesmeIsaretle(i);
            eslesen++;
            if (eslesen >= CIFT_SAYISI) Bitir(true);
        }
        else
        {
            kilit = true;
            yanlisRutini = StartCoroutine(YanlisKapat(a, i));
        }
    }

    // Yanlış çift biraz açık kalır, sonra kapanır
    private IEnumerator YanlisKapat(int a, int b)
    {
        yield return new WaitForSecondsRealtime(BEKLEME);

        kartAcik[a] = false;
        kartAcik[b] = false;
        KartCevir(a, false, true);
        KartCevir(b, false, true);

        kilit = false;
        yanlisRutini = null;
    }

    private void EslesmeIsaretle(int i)
    {
        kartOnZemin[i].color = new Color(1f, 0.95f, 0.78f, 1f);
        kartParlama[i].enabled = true;
    }

    private void Bitir(bool kazandi)
    {
        if (!oynuyor) return;
        oynuyor = false;
        kilit = true;

        int yildiz = 0;
        if (kazandi) yildiz = (hamle <= UC_YILDIZ_HAMLE) ? 3 : ((hamle <= IKI_YILDIZ_HAMLE) ? 2 : 1);
        int altin = OdulAltin[yildiz];
        int xp = VeriYoneticisi.EtkinlikXp(yildiz);

        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v != null)
        {
            v.EtkinlikSonucuIsle(yildiz, altin, 0);
            v.BildirimGonder("Etkinlik ödülü: " + altin + " Altın, +" + xp + " XP");
        }

        sonucBaslik.text = kazandi ? "HARİKA!" : "SÜRE DOLDU";
        sonucMetni.text = (kazandi ? hamle + " hamlede bitirdin.\n" : "") + "Ödül: " + altin + " Altın, +" + xp + " XP";

        for (int i = yildizAlani.childCount - 1; i >= 0; i--)
        {
            GameObject eski = yildizAlani.GetChild(i).gameObject;
            eski.SetActive(false);
            Destroy(eski);
        }
        if (kazandi) ArayuzYapici.YildizSirasiYap(yildizAlani, "Yildizlar", yildiz, Vector2.zero, 64f);

        int kalan = (v != null) ? v.EtkinlikKalanHak() : 0;
        if (kalan <= 0) tekrarYazisi.text = "HAKLAR BİTTİ";
        else if (kalan == 1) tekrarYazisi.text = "REKLAM İZLE VE OYNA";
        else tekrarYazisi.text = "TEKRAR OYNA (" + kalan + " HAK)";
        tekrarButonu.interactable = (kalan > 0);

        sonucPaneli.SetActive(true);
        sonucPaneli.transform.SetAsLastSibling();
    }

    // --- KARTLAR ---
    private void KartlariDagit()
    {
        List<Sprite> secilen = KiyafetResimleriSec(CIFT_SAYISI);

        // Her çiftten iki tane koy, karıştır
        List<int> deste = new List<int>();
        for (int c = 0; c < CIFT_SAYISI; c++)
        {
            deste.Add(c);
            deste.Add(c);
        }
        for (int i = deste.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            int gecici = deste[i];
            deste[i] = deste[j];
            deste[j] = gecici;
        }

        for (int i = 0; i < KART_SAYISI; i++)
        {
            int d = deste[i];
            kartDeger[i] = d;
            kartAcik[i] = false;
            kartEslesti[i] = false;

            Sprite sp = (d < secilen.Count) ? secilen[d] : null;
            Image g = kartResim[i];
            if (sp != null)
            {
                g.sprite = sp;
                g.color = Color.white;
                kartHarf[i].text = "";
            }
            else
            {
                // Katalogda yeterli kıyafet resmi yoksa renkli kutu + harf
                g.sprite = null;
                g.color = Color.HSVToRGB((d * 0.17f) % 1f, 0.45f, 0.95f);
                kartHarf[i].text = ((char)('A' + d)).ToString();
            }

            kartOnZemin[i].color = (kartOnZemin[i].sprite != null) ? Color.white : new Color(0.62f, 0.35f, 0.45f, 1f);
            kartParlama[i].enabled = false;
        }
    }

    // Katalogdaki Üst/Alt kıyafetlerden rastgele, birbirinden farklı resimler seçer
    private List<Sprite> KiyafetResimleriSec(int adet)
    {
        List<Sprite> havuz = new List<Sprite>();
        KiyafetKatalogu k = KiyafetKatalogu.Al();
        if (k != null)
        {
            for (int i = 0; i < k.urunler.Count; i++)
            {
                KiyafetKatalogu.Urun u = k.urunler[i];
                if (u != null && u.sprite != null && u.kategori <= 1 && !havuz.Contains(u.sprite)) havuz.Add(u.sprite);
            }
        }

        for (int i = havuz.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            Sprite gecici = havuz[i];
            havuz[i] = havuz[j];
            havuz[j] = gecici;
        }

        if (havuz.Count > adet) havuz.RemoveRange(adet, havuz.Count - adet);
        return havuz;
    }

    // Kartı çevirir (animasyonlu: önce daralır, yüz değişir, sonra genişler)
    private void KartCevir(int i, bool acik, bool animasyonlu)
    {
        if (cevirmeler[i] != null)
        {
            StopCoroutine(cevirmeler[i]);
            cevirmeler[i] = null;
        }

        if (!animasyonlu || !gameObject.activeInHierarchy)
        {
            YuzuAyarla(i, acik);
            kartKok[i].localScale = Vector3.one;
            return;
        }

        cevirmeler[i] = StartCoroutine(CevirRutini(i, acik));
    }

    private IEnumerator CevirRutini(int i, bool acik)
    {
        const float yarim = 0.12f;
        RectTransform r = kartKok[i];

        float t = 0f;
        while (t < yarim)
        {
            t += Time.unscaledDeltaTime;
            r.localScale = new Vector3(Mathf.Clamp01(1f - t / yarim), 1f, 1f);
            yield return null;
        }

        YuzuAyarla(i, acik);

        t = 0f;
        while (t < yarim)
        {
            t += Time.unscaledDeltaTime;
            r.localScale = new Vector3(Mathf.Clamp01(t / yarim), 1f, 1f);
            yield return null;
        }

        r.localScale = Vector3.one;
        cevirmeler[i] = null;
    }

    private void YuzuAyarla(int i, bool acik)
    {
        kartOn[i].SetActive(acik);
        kartArka[i].SetActive(!acik);
    }

    private void HamleYaz()
    {
        hamleYazisi.text = "Hamle: " + hamle;
    }

    private void SureyiGoster(float kalan)
    {
        float k = Mathf.Max(0f, kalan);
        sureYazisi.text = "Kalan süre: " + Mathf.CeilToInt(k) + " sn";

        sureDolgu.anchorMax = new Vector2(Mathf.Clamp01(k / SURE), 1f);
        sureDolguResmi.color = (k <= 5f) ? new Color(0.88f, 0.25f, 0.28f, 1f) : new Color(0.95f, 0.78f, 0.38f, 1f);
    }

    // --- PENCERE ---
    private void ArayuzuKur()
    {
        Vector2 olcu = new Vector2(1100f, 780f);
        PencereGorunumu g = ArayuzYapici.PencereYap(transform, "EtkinlikPaneli", "ETKİNLİKLER", olcu);
        panelKok = g.kok;
        g.kapat.onClick.AddListener(Kapat);

        bilgiEkrani = ArayuzYapici.Kutu(g.pencere, "BilgiEkrani", Vector2.zero, olcu).gameObject;
        oyunEkrani = ArayuzYapici.Kutu(g.pencere, "OyunEkrani", Vector2.zero, olcu).gameObject;

        BilgiEkraniniKur();
        OyunEkraniniKur();
        SonucPaneliniKur(g.pencere);
        ReklamPaneliniKur(g.pencere);

        oyunEkrani.SetActive(false);
        sonucPaneli.SetActive(false);
        reklamPaneli.SetActive(false);
    }

    private void BilgiEkraniniKur()
    {
        Transform e = bilgiEkrani.transform;

        // Üstteki etkinlik afişi
        Image afis = ArayuzYapici.Resim(e, "Afis", "ui_satir", new Color(0.50f, 0.26f, 0.36f, 1f), new Vector2(0f, 214f), new Vector2(900f, 120f), 26f);
        afis.raycastTarget = false;
        TextMeshProUGUI afisBaslik = ArayuzYapici.Yazi(afis.transform, "AfisBaslik", "Moda Haftası: Kıyafet Eşleştirme", 36f, ArayuzYapici.Krem, new Vector2(0f, 18f), new Vector2(820f, 44f), TextAlignmentOptions.Center);
        afisBaslik.fontStyle = FontStyles.Bold;
        bitisYazisi = ArayuzYapici.Yazi(afis.transform, "BitisYazisi", "", 26f, ArayuzYapici.AltinRengi, new Vector2(0f, -22f), new Vector2(820f, 34f), TextAlignmentOptions.Center);

        // Sol sütun: anlatım, haklar, buton
        string anlatim = "Kartlar kısa süre açılıp kapanır. Aynı kıyafetleri eşleştir, sadece " + (int)SURE + " saniyen var. " +
                         "Ne kadar az hamle yaparsan o kadar çok yıldız kazanırsın.";
        ArayuzYapici.Yazi(e, "Anlatim", anlatim, 27f, ArayuzYapici.Krem, new Vector2(-250f, 78f), new Vector2(440f, 150f), TextAlignmentOptions.TopLeft);

        for (int i = 0; i < 3; i++)
        {
            bool reklam = (i == 2);
            Vector2 konum = (i == 0) ? new Vector2(-418f, -20f) : ((i == 1) ? new Vector2(-366f, -20f) : new Vector2(-262f, -20f));
            Vector2 boy = reklam ? new Vector2(140f, 44f) : new Vector2(44f, 44f);

            Image nokta = ArayuzYapici.Resim(e, "Hak_" + (i + 1), null, Color.white, konum, boy, 0f);
            nokta.sprite = ArayuzYapici.DaireSprite();
            nokta.type = Image.Type.Simple;
            nokta.preserveAspect = false;
            nokta.raycastTarget = false;
            hakNoktalari[i] = nokta;

            TextMeshProUGUI yazi = ArayuzYapici.Yazi(nokta.transform, "Yazi", reklam ? "3 · REKLAM" : (i + 1).ToString(), reklam ? 22f : 26f, ArayuzYapici.Bordo, Vector2.zero, boy, TextAlignmentOptions.Center);
            yazi.fontStyle = FontStyles.Bold;
            hakYazilari[i] = yazi;
        }

        hakYazisi = ArayuzYapici.Yazi(e, "HakYazisi", "", 25f, ArayuzYapici.Krem, new Vector2(-250f, -72f), new Vector2(460f, 34f), TextAlignmentOptions.Left);
        enIyiYazisi = ArayuzYapici.Yazi(e, "EnIyiYazisi", "", 25f, ArayuzYapici.AltinRengi, new Vector2(-250f, -108f), new Vector2(460f, 34f), TextAlignmentOptions.Left);

        oynaButonu = ArayuzYapici.Buton(e, "Btn_Oyna", "OYNA", false, new Vector2(-250f, -190f), new Vector2(400f, 86f), 34f);
        oynaButonu.onClick.AddListener(OynaTiklandi);
        oynaYazisi = oynaButonu.GetComponentInChildren<TextMeshProUGUI>(true);

        // Sağ sütun: ödül tablosu
        Image kutu = ArayuzYapici.Resim(e, "OdulKutusu", "ui_satir", new Color(0.50f, 0.26f, 0.36f, 1f), new Vector2(250f, 0f), new Vector2(430f, 290f), 26f);
        kutu.raycastTarget = false;

        TextMeshProUGUI odulBaslik = ArayuzYapici.Yazi(kutu.transform, "OdulBasligi", "ÖDÜLLER", 32f, ArayuzYapici.AltinRengi, new Vector2(0f, 100f), new Vector2(380f, 44f), TextAlignmentOptions.Center);
        odulBaslik.fontStyle = FontStyles.Bold;

        string[] etiketler =
        {
            "3 yıldız (" + UC_YILDIZ_HAMLE + " hamle ve altı)",
            "2 yıldız (" + (UC_YILDIZ_HAMLE + 1) + " - " + IKI_YILDIZ_HAMLE + " hamle)",
            "1 yıldız (" + (IKI_YILDIZ_HAMLE + 1) + " hamle ve üstü)",
            "Süre biterse"
        };
        int[] altinlar = { OdulAltin[3], OdulAltin[2], OdulAltin[1], OdulAltin[0] };

        for (int r = 0; r < 4; r++)
        {
            float y = 48f - r * 46f;
            ArayuzYapici.Yazi(kutu.transform, "OdulEtiket_" + (r + 1), etiketler[r], 24f, ArayuzYapici.Krem, new Vector2(-62f, y), new Vector2(250f, 40f), TextAlignmentOptions.Left);
            TextMeshProUGUI deger = ArayuzYapici.Yazi(kutu.transform, "OdulDeger_" + (r + 1), altinlar[r] + " Altın", 24f, ArayuzYapici.AltinRengi, new Vector2(122f, y), new Vector2(120f, 40f), TextAlignmentOptions.Right);
            deger.fontStyle = FontStyles.Bold;
        }
    }

    private void OyunEkraniniKur()
    {
        Transform o = oyunEkrani.transform;

        ipucuYazisi = ArayuzYapici.Yazi(o, "Ipucu", "", 30f, ArayuzYapici.AltinRengi, new Vector2(0f, 250f), new Vector2(800f, 40f), TextAlignmentOptions.Center);
        ipucuYazisi.fontStyle = FontStyles.Bold;

        hamleYazisi = ArayuzYapici.Yazi(o, "HamleYazisi", "Hamle: 0", 30f, ArayuzYapici.Krem, new Vector2(-330f, 205f), new Vector2(300f, 38f), TextAlignmentOptions.Left);
        sureYazisi = ArayuzYapici.Yazi(o, "SureYazisi", "", 30f, ArayuzYapici.Krem, new Vector2(330f, 205f), new Vector2(300f, 38f), TextAlignmentOptions.Right);

        Image zemin = ArayuzYapici.Resim(o, "SureZemin", null, new Color(0.14f, 0.06f, 0.09f, 1f), new Vector2(0f, 168f), new Vector2(880f, 24f), 0f);
        zemin.raycastTarget = false;
        sureDolguResmi = ArayuzYapici.Resim(zemin.transform, "SureDolgu", null, new Color(0.95f, 0.78f, 0.38f, 1f), Vector2.zero, Vector2.zero, 0f);
        sureDolguResmi.raycastTarget = false;
        sureDolgu = sureDolguResmi.rectTransform;
        sureDolgu.anchorMin = new Vector2(0f, 0f);
        sureDolgu.anchorMax = new Vector2(1f, 1f);
        sureDolgu.offsetMin = Vector2.zero;
        sureDolgu.offsetMax = Vector2.zero;

        GameObject alanObje = new GameObject("KartAlani", typeof(RectTransform), typeof(GridLayoutGroup));
        alanObje.transform.SetParent(o, false);
        kartAlani = alanObje.GetComponent<RectTransform>();
        kartAlani.anchorMin = new Vector2(0.5f, 0.5f);
        kartAlani.anchorMax = new Vector2(0.5f, 0.5f);
        kartAlani.pivot = new Vector2(0.5f, 1f);
        kartAlani.anchoredPosition = new Vector2(0f, 124f);
        kartAlani.sizeDelta = new Vector2(910f, 364f);

        GridLayoutGroup gl = alanObje.GetComponent<GridLayoutGroup>();
        gl.cellSize = new Vector2(140f, 175f);
        gl.spacing = new Vector2(14f, 14f);
        gl.startCorner = GridLayoutGroup.Corner.UpperLeft;
        gl.startAxis = GridLayoutGroup.Axis.Horizontal;
        gl.childAlignment = TextAnchor.UpperCenter;
        gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        gl.constraintCount = 6;

        for (int i = 0; i < KART_SAYISI; i++) KartYap(i);
    }

    private void KartYap(int i)
    {
        GameObject kart = new GameObject("Kart_" + (i + 1), typeof(RectTransform), typeof(Image), typeof(Button));
        kart.transform.SetParent(kartAlani, false);

        Image kok = kart.GetComponent<Image>();
        kok.color = new Color(0f, 0f, 0f, 0f); // Görünmez ama tıklamayı yakalar
        Button b = kart.GetComponent<Button>();
        b.targetGraphic = kok;
        b.transition = Selectable.Transition.None;
        int sira = i;
        b.onClick.AddListener(() => KartaBasildi(sira));
        kartKok[i] = kart.GetComponent<RectTransform>();

        // Arka yüz (kapalı kart)
        Image arka = ArayuzYapici.Resim(kart.transform, "Arka", "ui_kart_koyu", new Color(0.30f, 0.13f, 0.20f, 1f), Vector2.zero, Vector2.zero, 16f);
        ArayuzYapici.Doldur(arka.rectTransform);
        arka.raycastTarget = false;
        TextMeshProUGUI soru = ArayuzYapici.Yazi(arka.transform, "Soru", "?", 64f, ArayuzYapici.AltinRengi, Vector2.zero, new Vector2(100f, 100f), TextAlignmentOptions.Center);
        soru.fontStyle = FontStyles.Bold;
        kartArka[i] = arka.gameObject;

        // Ön yüz (açık kart: kıyafet resmi)
        Image on = ArayuzYapici.Resim(kart.transform, "On", "ui_kart_acik", new Color(0.62f, 0.35f, 0.45f, 1f), Vector2.zero, Vector2.zero, 16f);
        ArayuzYapici.Doldur(on.rectTransform);
        on.raycastTarget = false;

        Outline parlama = on.gameObject.AddComponent<Outline>();
        parlama.effectColor = new Color(1f, 0.86f, 0.5f, 0.9f);
        parlama.effectDistance = new Vector2(3f, 3f);
        parlama.enabled = false;

        Image resim = ArayuzYapici.Resim(on.transform, "Kiyafet", null, Color.white, Vector2.zero, new Vector2(100f, 125f), 0f);
        resim.type = Image.Type.Simple;
        resim.preserveAspect = true;
        resim.raycastTarget = false;

        TextMeshProUGUI harf = ArayuzYapici.Yazi(on.transform, "Harf", "", 56f, ArayuzYapici.Bordo, Vector2.zero, new Vector2(100f, 100f), TextAlignmentOptions.Center);
        harf.fontStyle = FontStyles.Bold;

        kartOn[i] = on.gameObject;
        kartOnZemin[i] = on;
        kartParlama[i] = parlama;
        kartResim[i] = resim;
        kartHarf[i] = harf;
        on.gameObject.SetActive(false);
    }

    // Oyun bitince çıkan sonuç ekranı (pencerenin içini kaplar)
    private void SonucPaneliniKur(RectTransform pencere)
    {
        GameObject zemin = new GameObject("SonucPaneli", typeof(RectTransform), typeof(Image));
        zemin.transform.SetParent(pencere, false);
        RectTransform zr = zemin.GetComponent<RectTransform>();
        ArayuzYapici.Doldur(zr);
        zr.offsetMin = new Vector2(66f, 66f);
        zr.offsetMax = new Vector2(-66f, -66f);
        zemin.GetComponent<Image>().color = new Color(0.08f, 0.03f, 0.05f, 0.82f);
        sonucPaneli = zemin;

        Image kutu = ArayuzYapici.Resim(zemin.transform, "SonucKutusu", "ui_satir", new Color(0.50f, 0.26f, 0.36f, 1f), new Vector2(0f, -10f), new Vector2(640f, 480f), 30f);
        kutu.raycastTarget = false;

        sonucBaslik = ArayuzYapici.Yazi(kutu.transform, "SonucBasligi", "", 54f, ArayuzYapici.Krem, new Vector2(0f, 160f), new Vector2(560f, 66f), TextAlignmentOptions.Center);
        sonucBaslik.fontStyle = FontStyles.Bold;

        yildizAlani = ArayuzYapici.Kutu(kutu.transform, "YildizAlani", new Vector2(0f, 88f), new Vector2(300f, 70f));
        sonucMetni = ArayuzYapici.Yazi(kutu.transform, "SonucMetni", "", 30f, ArayuzYapici.AltinRengi, new Vector2(0f, 5f), new Vector2(560f, 84f), TextAlignmentOptions.Center);

        tekrarButonu = ArayuzYapici.Buton(kutu.transform, "Btn_TekrarOyna", "TEKRAR OYNA", false, new Vector2(0f, -88f), new Vector2(440f, 72f), 28f);
        tekrarButonu.onClick.AddListener(OynaTiklandi);
        tekrarYazisi = tekrarButonu.GetComponentInChildren<TextMeshProUGUI>(true);

        Button don = ArayuzYapici.Buton(kutu.transform, "Btn_EtkinligeDon", "ETKİNLİĞE DÖN", true, new Vector2(0f, -166f), new Vector2(440f, 72f), 28f);
        don.onClick.AddListener(BilgiEkraniniGoster);
    }

    // 3. hakta çıkan örnek reklam ekranı
    private void ReklamPaneliniKur(RectTransform pencere)
    {
        GameObject zemin = new GameObject("ReklamPaneli", typeof(RectTransform), typeof(Image));
        zemin.transform.SetParent(pencere, false);
        RectTransform zr = zemin.GetComponent<RectTransform>();
        ArayuzYapici.Doldur(zr);
        zr.offsetMin = new Vector2(66f, 66f);
        zr.offsetMax = new Vector2(-66f, -66f);
        zemin.GetComponent<Image>().color = new Color(0.08f, 0.03f, 0.05f, 0.9f);
        reklamPaneli = zemin;

        Image kutu = ArayuzYapici.Resim(zemin.transform, "ReklamKutusu", "ui_satir", new Color(0.50f, 0.26f, 0.36f, 1f), new Vector2(0f, -10f), new Vector2(640f, 400f), 30f);
        kutu.raycastTarget = false;

        TextMeshProUGUI baslik = ArayuzYapici.Yazi(kutu.transform, "ReklamBasligi", "Reklam (örnek)", 48f, ArayuzYapici.Krem, new Vector2(0f, 135f), new Vector2(560f, 60f), TextAlignmentOptions.Center);
        baslik.fontStyle = FontStyles.Bold;
        ArayuzYapici.Yazi(kutu.transform, "ReklamAciklama", "Gerçek oyunda burada reklam oynar. Reklam bitince oyun başlar.", 28f, ArayuzYapici.Krem, new Vector2(0f, 65f), new Vector2(560f, 80f), TextAlignmentOptions.Center);

        Image bar = ArayuzYapici.Resim(kutu.transform, "ReklamZemin", null, new Color(0.14f, 0.06f, 0.09f, 1f), new Vector2(0f, 0f), new Vector2(480f, 22f), 0f);
        bar.raycastTarget = false;
        Image dolgu = ArayuzYapici.Resim(bar.transform, "ReklamDolgu", null, new Color(0.95f, 0.78f, 0.38f, 1f), Vector2.zero, Vector2.zero, 0f);
        dolgu.raycastTarget = false;
        reklamDolgu = dolgu.rectTransform;
        reklamDolgu.anchorMin = new Vector2(0f, 0f);
        reklamDolgu.anchorMax = new Vector2(0f, 1f);
        reklamDolgu.offsetMin = Vector2.zero;
        reklamDolgu.offsetMax = Vector2.zero;

        reklamSayaci = ArayuzYapici.Yazi(kutu.transform, "ReklamSayaci", "3 sn", 30f, ArayuzYapici.AltinRengi, new Vector2(0f, -40f), new Vector2(300f, 40f), TextAlignmentOptions.Center);

        Button vazgec = ArayuzYapici.Buton(kutu.transform, "Btn_Vazgec", "VAZGEÇ", true, new Vector2(0f, -110f), new Vector2(280f, 62f), 26f);
        vazgec.onClick.AddListener(ReklamdanVazgec);
    }
}