using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Oyundaki ses efektleri çeşitleri
public enum SesTuru
{
    Tikla,       // Düğmeye basma (yumuşak parmak şıklatması)
    Geri,        // Kapat / geri / silme
    Pencere,     // Pencere açılışı, hafif bildirim (kumaş hışırtısı)
    Para,        // Altın kazanma
    SatinAl,     // Mağazadan satın alma
    Hata,        // Yetersiz para, kilitli, olmadı
    Odul,        // Ödül / hediye alma
    SeviyeAtla,  // Seviye atlama
    Kazan,       // Yarışı kazanma
    Kaybet,      // Yarışı kaybetme
    Gecis        // Sahne geçişi (perde sesi)
}

// OYUNUN SES SİSTEMİ  ("podyum" havası)
//
// Sahneye eklemen gerekmez: oyun açılınca kendiliğinden çalışır.
// Hiç ses dosyası kullanmaz: bütün sesler ve müzik açılışta kodla üretilir.
// Sesi kapatma/açma Ayarlar'daki SES düğmesiyle çalışır (OyunAyarlari.SesAcik).
//
// Kendiliğinden yaptıkları:
//  - Her düğmeye basınca yumuşak şıklatma sesi
//  - Altın artınca para sesi, satın alınca / hata olunca / ödül alınca bildirime göre ses
//  - Seviye atlayınca fanfar, yarışı kazanınca/kaybedince sonuç sesi
//  - Arka planda sakin bir "podyum house" müziği
//
// Koddan çalmak için: Ses.Cal(SesTuru.Odul);
public class Ses : MonoBehaviour
{
    private const int ORNEK = 44100;          // Saniyedeki örnek sayısı

    // --- GENEL SES SEVİYELERİ (0-1) ---
    private const float MUZIK_SESI = 0.25f;   // Müziğin ses yüksekliği. Fazla yüksekse küçült.
    private const float EFEKT_SESI = 0.70f;   // Efektlerin ses yüksekliği

    // --- MÜZİĞİN KATMANLARI (bir katman fazla duyuluyorsa onun sayısını küçült) ---
    private const double DAVUL_GUCU = 0.32;   // Yumuşak ritim vuruşu
    private const double FISKE_GUCU = 0.70;   // 2. ve 4. vuruştaki parmak şıklatması
    private const double SAPKA_GUCU = 0.15;   // İnce tıkırtı (hi-hat)
    private const double BAS_GUCU = 0.30;     // Bas
    private const double PAD_GUCU = 0.040;    // Arka fon akoru
    private const double AKOR_GUCU = 0.050;   // Akor vuruşları
    private const double MELODI_GUCU = 0.20;  // Parıltılı arpej

    private static Ses ornek;

    private AudioSource efektKaynagi;
    private AudioSource muzikKaynagi;
    private readonly Dictionary<int, AudioClip> klipler = new Dictionary<int, AudioClip>();
    private readonly Dictionary<SesTuru, float> sonCalma = new Dictionary<SesTuru, float>();
    private int tiklaSirasi = 0;

    private readonly Dictionary<int, Button> baglananDugmeler = new Dictionary<int, Button>();
    private float sonTarama = 0f;

    private VeriYoneticisi abone;
    private int sonAltin = -1;
    private float paraZamani = -1f;
    private float sonBuyukSes = -10f;
    private bool sonucAcikti = false;

    private volatile bool muzikHazir = false;
    private float[] muzikVerisi;
    private bool muzikBasladi = false;
    private float yavasMuzikBitisi = 0f;

    // --- AYARLAR (Ayarlar penceresindeki MÜZİK ve TIKLAMA SESİ satırları bunları değiştirir) ---
    private const string MuzikAnahtari = "muzik_acik";
    private const string TiklamaAnahtari = "tiklama_acik";

    public static bool MuzikAcik
    {
        get { return PlayerPrefs.GetInt(MuzikAnahtari, 1) == 1; }
        set
        {
            PlayerPrefs.SetInt(MuzikAnahtari, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static bool TiklamaAcik
    {
        get { return PlayerPrefs.GetInt(TiklamaAnahtari, 1) == 1; }
        set
        {
            PlayerPrefs.SetInt(TiklamaAnahtari, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    // --- DIŞARIDAN ÇALMA ---
    public static void Cal(SesTuru tur)
    {
        Cal(tur, 1f);
    }

    public static void Cal(SesTuru tur, float seviye)
    {
        if (ornek != null) ornek.Oynat(tur, seviye);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Baslat()
    {
        if (ornek != null) return;

        GameObject go = new GameObject("SesSistemi");
        DontDestroyOnLoad(go);
        ornek = go.AddComponent<Ses>();
    }

    void Awake()
    {
        efektKaynagi = gameObject.AddComponent<AudioSource>();
        efektKaynagi.playOnAwake = false;
        efektKaynagi.spatialBlend = 0f;

        muzikKaynagi = gameObject.AddComponent<AudioSource>();
        muzikKaynagi.playOnAwake = false;
        muzikKaynagi.spatialBlend = 0f;
        muzikKaynagi.loop = true;
        muzikKaynagi.volume = 0f;
    }

    void Start()
    {
        // Efektler her karede bir tane üretilir (oyun donmasın)
        StartCoroutine(KlipleriHazirla());

        // Müzik uzun olduğu için arka planda üretilir (oyun donmaz)
        System.Threading.ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                muzikVerisi = MuzikUret();
                muzikHazir = true;
            }
            catch (Exception) { muzikHazir = false; }
        });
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

        ParaKontrol(simdi);
        MuzikGuncelle(simdi);
    }

    private IEnumerator KlipleriHazirla()
    {
        SesTuru[] hepsi = (SesTuru[])Enum.GetValues(typeof(SesTuru));
        for (int i = 0; i < hepsi.Length; i++)
        {
            int adet = (hepsi[i] == SesTuru.Tikla || hepsi[i] == SesTuru.Geri) ? 3 : 1;
            for (int v = 0; v < adet; v++)
            {
                int anahtar = (int)hepsi[i] * 10 + v;
                if (!klipler.ContainsKey(anahtar)) klipler[anahtar] = KlipUret(hepsi[i], v);
                yield return null;
            }
        }
    }

    // ----------------------------------------------------------------------------------------------
    // Oynatma
    // ----------------------------------------------------------------------------------------------
    private void Oynat(SesTuru tur, float seviye)
    {
        if (efektKaynagi == null) return;

        float simdi = Time.unscaledTime;
        float onceki;
        if (sonCalma.TryGetValue(tur, out onceki) && simdi - onceki < 0.08f) return;   // Aynı ses üst üste binmesin
        sonCalma[tur] = simdi;

        // Tıklama sesinin 3 küçük çeşidi sırayla çalar (hep aynı ses sıkmasın)
        int varyant = 0;
        if (tur == SesTuru.Tikla || tur == SesTuru.Geri)
        {
            varyant = tiklaSirasi % 3;
            tiklaSirasi++;
        }

        int anahtar = (int)tur * 10 + varyant;
        AudioClip klip;
        if (!klipler.TryGetValue(anahtar, out klip))
        {
            klip = KlipUret(tur, varyant);
            klipler[anahtar] = klip;
        }
        if (klip == null) return;

        efektKaynagi.PlayOneShot(klip, EFEKT_SESI * Mathf.Clamp01(seviye));

        if (tur == SesTuru.Odul || tur == SesTuru.SeviyeAtla || tur == SesTuru.Kazan || tur == SesTuru.Kaybet || tur == SesTuru.SatinAl)
            sonBuyukSes = simdi;
        if (tur == SesTuru.SeviyeAtla || tur == SesTuru.Kazan || tur == SesTuru.Kaybet)
            yavasMuzikBitisi = simdi + 2.2f;   // Fanfar çalarken müzik biraz kısılır
    }

    // ----------------------------------------------------------------------------------------------
    // Otomatik bağlantılar
    // ----------------------------------------------------------------------------------------------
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
            b.onClick.AddListener(delegate { DugmeTiklandi(kopya); });
        }

        // Yok olan düğmeleri listeden at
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

    private void DugmeTiklandi(Button b)
    {
        if (b == null) return;
        if (!TiklamaAcik) return;

        string ad = b.gameObject.name;
        if (ad.Contains("Kapat") || ad.Contains("Geri") || ad.Contains("Vazgec") || ad.Contains("Sil")) Oynat(SesTuru.Geri, 1f);
        else Oynat(SesTuru.Tikla, 1f);
    }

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
            sonAltin = abone.toplamAltin;
        }
    }

    private void BildirimGeldi(string m)
    {
        if (string.IsNullOrEmpty(m)) return;

        if (m.Contains("satın alındı")) Oynat(SesTuru.SatinAl, 1f);
        else if (m.Contains("Yeterli") || m.Contains("kilitli") || m.Contains("gerekli") || m.Contains("Katalog")
              || m.Contains("henüz kıyafet yok") || m.Contains("kaydedilemedi") || m.Contains("Reklam izlenmedi")
              || m.Contains("haklar bitti")) Oynat(SesTuru.Hata, 1f);
        else if (m.StartsWith("Ödül") || m.StartsWith("Hediye") || m.StartsWith("Etkinlik ödülü") || m.Contains("Resim kaydedildi")) Oynat(SesTuru.Odul, 1f);
        else if (m.Contains("silindi") || m.Contains("çıkarıldı")) Oynat(SesTuru.Geri, 1f);
        else Oynat(SesTuru.Pencere, 0.8f);
    }

    private void SeviyeAtladi(int eski, int yeni, List<int> kiyafetler, int altin, int elmas)
    {
        Oynat(SesTuru.SeviyeAtla, 1f);
    }

    // Altın artınca (başka büyük bir ses çalmıyorsa) para sesi
    private void ParaKontrol(float simdi)
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v == null)
        {
            sonAltin = -1;
            return;
        }

        int a = v.toplamAltin;
        if (sonAltin < 0)
        {
            sonAltin = a;
            return;
        }

        if (a > sonAltin && paraZamani < 0f) paraZamani = simdi + 0.25f;
        sonAltin = a;

        if (paraZamani >= 0f && simdi >= paraZamani)
        {
            paraZamani = -1f;
            if (simdi - sonBuyukSes > 0.6f) Oynat(SesTuru.Para, 0.9f);
        }
    }

    // Yarış sonucu (ve etkinlik sonucu) paneli açılınca kazandın/kaybettin sesini çalar
    private void SonucPaneliniKontrolEt()
    {
        GameObject g = GameObject.Find("SonucPaneli");
        bool acik = (g != null);

        if (acik && !sonucAcikti)
        {
            sonucAcikti = true;
            StartCoroutine(SonucSesi(g));
        }
        else if (!acik)
        {
            sonucAcikti = false;
        }
    }

    private IEnumerator SonucSesi(GameObject g)
    {
        yield return new WaitForSecondsRealtime(0.12f);
        if (g == null) yield break;

        TMP_Text[] metinler = g.GetComponentsInChildren<TMP_Text>(true);
        bool kazandi = false;
        bool kaybetti = false;
        bool harika = false;
        bool sureDoldu = false;

        for (int i = 0; i < metinler.Length; i++)
        {
            string s = metinler[i].text;
            if (string.IsNullOrEmpty(s)) continue;

            if (s.Contains("KAZANDIN") || s.Contains("YOU WON")) kazandi = true;
            else if (s.Contains("KAYBETTİN") || s.Contains("YOU LOST")) kaybetti = true;
            else if (s.Contains("HARİKA") || s.Contains("GREAT")) harika = true;
            else if (s.Contains("SÜRE DOLDU") || s.Contains("TIME'S UP")) sureDoldu = true;
        }

        if (kazandi) Oynat(SesTuru.Kazan, 1f);
        else if (kaybetti) Oynat(SesTuru.Kaybet, 1f);
        else if (harika) Oynat(SesTuru.Odul, 1f);
        else if (sureDoldu) Oynat(SesTuru.Hata, 1f);
    }

    // ----------------------------------------------------------------------------------------------
    // Müzik
    // ----------------------------------------------------------------------------------------------
    private void MuzikGuncelle(float simdi)
    {
        if (muzikHazir && !muzikBasladi)
        {
            muzikBasladi = true;
            if (muzikVerisi != null && muzikVerisi.Length > 0)
            {
                AudioClip klip = AudioClip.Create("Muzik", muzikVerisi.Length, 1, ORNEK, false);
                klip.SetData(muzikVerisi, 0);
                muzikKaynagi.clip = klip;
                muzikKaynagi.Play();
            }
        }

        if (muzikKaynagi != null && muzikKaynagi.clip != null)
        {
            float hedef = MuzikAcik ? MUZIK_SESI * (simdi < yavasMuzikBitisi ? 0.3f : 1f) : 0f;
            muzikKaynagi.volume = Mathf.MoveTowards(muzikKaynagi.volume, hedef, Time.unscaledDeltaTime * (MuzikAcik ? 0.25f : 1f));
        }
    }

    // ----------------------------------------------------------------------------------------------
    // Ses üretimi (dalga formları)
    // ----------------------------------------------------------------------------------------------
    private enum Tini { Can, Yumusak, Saf, Testere }

    private static double Dalga(Tini tini, double frekans, double zaman)
    {
        double w = 2.0 * Math.PI * frekans * zaman;
        switch (tini)
        {
            case Tini.Can:      // Cam / çelenk gibi parıltılı ses
                return Math.Sin(w)
                     + 0.40 * Math.Sin(2.0 * w) * Math.Exp(-6.0 * zaman)
                     + 0.20 * Math.Sin(3.0 * w) * Math.Exp(-9.0 * zaman)
                     + 0.12 * Math.Sin(4.2 * w) * Math.Exp(-14.0 * zaman);
            case Tini.Yumusak:  // Yumuşak, tok ses
                return Math.Sin(w) + 0.25 * Math.Sin(2.0 * w) + 0.08 * Math.Sin(3.0 * w);
            case Tini.Testere:  // Synth sesi (bas, akor vuruşu)
                return 0.6 * (Math.Sin(w) + 0.5 * Math.Sin(2.0 * w) + 0.33 * Math.Sin(3.0 * w)
                            + 0.25 * Math.Sin(4.0 * w) + 0.2 * Math.Sin(5.0 * w));
            default:
                return Math.Sin(w);
        }
    }

    // sonme > 0: ses söner (sayı büyüdükçe daha hızlı söner). sonme = 0: ses uzar ve sonunda kısılır.
    private static void Nota(float[] t, double baslangic, double frekans, double sure, double guc, Tini tini, double sonme, bool dongu)
    {
        int bas = (int)(baslangic * ORNEK);
        int n = (int)(sure * ORNEK);
        double atak = (sonme > 0.0) ? 0.004 : Math.Min(0.35, sure * 0.3);

        for (int i = 0; i < n; i++)
        {
            int k = bas + i;
            if (k >= t.Length)
            {
                if (!dongu) break;
                k = k % t.Length;
            }

            double z = (double)i / ORNEK;
            double zarf = Math.Min(1.0, z / atak);
            if (sonme > 0.0) zarf *= Math.Exp(-z * sonme / sure);
            else zarf *= Math.Min(1.0, (sure - z) / (sure * 0.35));
            zarf *= Math.Min(1.0, (sure - z) / 0.01);   // Sonda çıtlama olmasın

            t[k] += (float)(guc * zarf * Dalga(tini, frekans, z));
        }
    }

    // Parmak şıklatması: süzülmüş gürültü + küçük bir gövde. Tonlu "bip" değil, bu yüzden sıkmaz.
    private static void Fiske(float[] t, double baslangic, double merkez, double govde, double guc, int tohum)
    {
        System.Random rnd = new System.Random(tohum);
        int bas = (int)(baslangic * ORNEK);
        int n = Math.Min(t.Length - bas, (int)(0.085 * ORNEK));
        double aUst = 1.0 - Math.Exp(-2.0 * Math.PI * merkez * 1.8 / ORNEK);
        double aAlt = 1.0 - Math.Exp(-2.0 * Math.PI * merkez * 0.45 / ORNEK);
        double ust = 0.0;
        double alt = 0.0;

        for (int i = 0; i < n; i++)
        {
            double z = (double)i / ORNEK;
            double ham = rnd.NextDouble() * 2.0 - 1.0;
            ust += aUst * (ham - ust);
            alt += aAlt * (ham - alt);

            double bant = ust - alt;
            double zarf = 0.45 * Math.Exp(-z * 450.0) + 0.55 * Math.Exp(-z * 75.0);
            double govdeZarfi = Math.Exp(-z * 130.0);
            double s = bant * zarf * 3.0 + 0.35 * Math.Sin(2.0 * Math.PI * govde * z) * govdeZarfi;
            s *= Math.Min(1.0, z / 0.0008) * Math.Min(1.0, ((double)(n - i) / ORNEK) / 0.008);

            t[bas + i] += (float)(guc * s);
        }
    }

    // Çok ince tıkırtı (hi-hat)
    private static void Sapka(float[] t, double baslangic, double sure, double guc, System.Random rnd)
    {
        int bas = (int)(baslangic * ORNEK);
        int n = Math.Min(t.Length - bas, (int)(sure * ORNEK));
        double a = 1.0 - Math.Exp(-2.0 * Math.PI * 5500.0 / ORNEK);
        double lp = 0.0;

        for (int i = 0; i < n; i++)
        {
            double z = (double)i / ORNEK;
            double ham = rnd.NextDouble() * 2.0 - 1.0;
            lp += a * (ham - lp);
            double yuksek = ham - lp;

            double zarf = Math.Exp(-z * 6.0 / sure) * Math.Min(1.0, z / 0.0008) * Math.Min(1.0, (sure - z) / 0.004);
            t[bas + i] += (float)(guc * zarf * yuksek);
        }
    }

    // Yumuşak ritim vuruşu (kick)
    private static void Davul(float[] t, double baslangic, double guc)
    {
        int bas = (int)(baslangic * ORNEK);
        int n = (int)(0.30 * ORNEK);
        double faz = 0.0;

        for (int i = 0; i < n; i++)
        {
            double z = (double)i / ORNEK;
            double f = 48.0 + 85.0 * Math.Exp(-z * 30.0);
            faz += f / ORNEK;
            double zarf = Math.Min(1.0, z / 0.003) * Math.Exp(-z * 10.0) * Math.Min(1.0, (0.30 - z) / 0.01);
            t[(bas + i) % t.Length] += (float)(guc * zarf * Math.Sin(2.0 * Math.PI * faz));
        }
    }

    // Perde / kumaş hışırtısı: süzülen gürültü
    private static void Ruzgar(float[] t, double sure, double guc)
    {
        System.Random rnd = new System.Random(7);
        int n = Math.Min(t.Length, (int)(sure * ORNEK));
        double lp = 0.0;

        for (int i = 0; i < n; i++)
        {
            double u = (double)i / n;
            double kesme = 200.0 + 1800.0 * u * u;
            double a = 1.0 - Math.Exp(-2.0 * Math.PI * kesme / ORNEK);
            double ham = rnd.NextDouble() * 2.0 - 1.0;
            lp += a * (ham - lp);

            double zarf = Math.Sin(Math.PI * Math.Pow(u, 0.7));
            t[i] += (float)(guc * zarf * lp);
        }
    }

    // Tiz kısımları yumuşatır (tek kutuplu alçak geçiren süzgeç). İki tur: döngü başı/sonu uyumlu olsun.
    private static void Yumusat(float[] t, double kesme)
    {
        double a = 1.0 - Math.Exp(-2.0 * Math.PI * kesme / ORNEK);
        double lp = 0.0;
        for (int tur = 0; tur < 2; tur++)
        {
            for (int i = 0; i < t.Length; i++)
            {
                lp += a * (t[i] - lp);
                if (tur == 1) t[i] = (float)lp;
            }
        }
    }

    private static void Normalle(float[] t, float hedef)
    {
        float tepe = 0f;
        for (int i = 0; i < t.Length; i++)
        {
            float a = Math.Abs(t[i]);
            if (a > tepe) tepe = a;
        }
        if (tepe < 0.000001f) return;

        float k = hedef / tepe;
        for (int i = 0; i < t.Length; i++) t[i] *= k;
    }

    private static double Frekans(int midi)
    {
        return 440.0 * Math.Pow(2.0, (midi - 69) / 12.0);
    }

    private static float[] Bos(double saniye)
    {
        return new float[(int)(saniye * ORNEK)];
    }

    private AudioClip KlipUret(SesTuru tur, int v)
    {
        float[] t;
        float hedef;
        double[] carpanlar = { 1.0, 0.9, 1.12 };
        double c = carpanlar[v % 3];

        switch (tur)
        {
            case SesTuru.Tikla:     // Yumuşak parmak şıklatması
                t = Bos(0.09);
                Fiske(t, 0.0, 2300.0 * c, 220.0 * c, 1.0, 11 + v);
                hedef = 0.30f;
                break;

            case SesTuru.Geri:      // Daha alçak, daha kısık şıklatma
                t = Bos(0.10);
                Fiske(t, 0.0, 1500.0 * c, 160.0 * c, 1.0, 21 + v);
                hedef = 0.26f;
                break;

            case SesTuru.Pencere:   // Kumaş hışırtısı ve küçük bir cam sesi
                t = Bos(0.30);
                Ruzgar(t, 0.22, 1.0);
                Nota(t, 0.10, 1568, 0.18, 0.12, Tini.Can, 7, false);
                hedef = 0.22f;
                break;

            case SesTuru.Para:      // Cam gibi iki "ting"
                t = Bos(0.55);
                Nota(t, 0.00, 988, 0.16, 0.8, Tini.Can, 7, false);
                Nota(t, 0.07, 1319, 0.42, 1.0, Tini.Can, 6, false);
                hedef = 0.30f;
                break;

            case SesTuru.SatinAl:   // Kumaş hışırtısı ve yukarı doğru parıltı
            {
                t = Bos(1.00);
                Ruzgar(t, 0.20, 0.9);
                double[] fs = { 784, 988, 1175, 1568 };
                for (int i = 0; i < fs.Length; i++)
                    Nota(t, 0.08 + i * 0.065, fs[i], 0.55, (i == fs.Length - 1) ? 1.0 : 0.65, Tini.Can, 5, false);
                hedef = 0.42f;
                break;
            }

            case SesTuru.Hata:      // Kısa, kuru "nuh-uh" (iki alçalan nota)
                t = Bos(0.38);
                Nota(t, 0.00, 392, 0.14, 0.9, Tini.Yumusak, 9, false);
                Nota(t, 0.13, 311, 0.20, 0.9, Tini.Yumusak, 9, false);
                hedef = 0.30f;
                break;

            case SesTuru.Odul:      // Arp gibi yukarı doğru parıltı
            {
                t = Bos(1.30);
                int[] ms = { 72, 76, 79, 84, 88, 91, 96 };
                for (int i = 0; i < ms.Length; i++)
                    Nota(t, i * 0.06, Frekans(ms[i]), 0.65, (i == ms.Length - 1) ? 1.0 : 0.6, Tini.Can, 5, false);
                hedef = 0.40f;
                break;
            }

            case SesTuru.SeviyeAtla:    // Arp + parlak akor ("ta-daa")
            {
                t = Bos(2.40);
                int[] arp = { 72, 76, 79, 84, 88, 91 };
                for (int i = 0; i < arp.Length; i++)
                    Nota(t, i * 0.07, Frekans(arp[i]), 0.70, 0.6, Tini.Can, 5, false);
                int[] akor = { 60, 64, 67, 72, 76 };
                for (int i = 0; i < akor.Length; i++)
                    Nota(t, 0.52, Frekans(akor[i]), 1.60, 0.30, Tini.Testere, 2.8, false);
                Nota(t, 0.52, Frekans(96), 1.00, 0.45, Tini.Can, 4, false);
                Nota(t, 0.70, Frekans(100), 0.90, 0.30, Tini.Can, 4, false);
                hedef = 0.50f;
                break;
            }

            case SesTuru.Kazan:     // İki akor vuruşu + parıltı
            {
                t = Bos(2.20);
                int[] f = { 65, 69, 72 };
                for (int i = 0; i < f.Length; i++)
                    Nota(t, 0.00, Frekans(f[i]), 0.30, 0.35, Tini.Testere, 3, false);
                int[] c1 = { 60, 64, 67, 72, 76 };
                for (int i = 0; i < c1.Length; i++)
                    Nota(t, 0.22, Frekans(c1[i]), 1.60, 0.30, Tini.Testere, 2.8, false);
                int[] arp = { 84, 88, 91, 96 };
                for (int i = 0; i < arp.Length; i++)
                    Nota(t, 0.50 + i * 0.08, Frekans(arp[i]), 0.70, 0.5, Tini.Can, 5, false);
                hedef = 0.50f;
                break;
            }

            case SesTuru.Kaybet:    // Yumuşak, alçalan dört nota
            {
                t = Bos(1.50);
                int[] ms = { 64, 62, 60, 57 };
                for (int i = 0; i < ms.Length; i++)
                    Nota(t, i * 0.22, Frekans(ms[i]), 0.70, 0.8, Tini.Yumusak, 4.5, false);
                hedef = 0.34f;
                break;
            }

            default:                // Gecis: perde / kumaş hışırtısı
                t = Bos(0.70);
                Ruzgar(t, 0.65, 1.0);
                hedef = 0.28f;
                break;
        }

        Yumusat(t, 3200.0);
        Normalle(t, hedef);

        AudioClip klip = AudioClip.Create(tur.ToString() + v, t.Length, 1, ORNEK, false);
        klip.SetData(t, 0);
        return klip;
    }

    // ----------------------------------------------------------------------------------------------
    // Müzik üretimi: sakin "podyum house" (arka plan thread'inde çalışır, Unity komutu kullanmaz)
    // ----------------------------------------------------------------------------------------------
    private static float[] MuzikUret()
    {
        const double TEMPO = 112.0;                              // Dakikadaki vuruş
        int vurusN = (int)Math.Round(60.0 / TEMPO * ORNEK);      // Bir vuruşun örnek sayısı
        double vurus = vurusN / (double)ORNEK;
        double olcu = vurus * 4.0;
        double onaltilik = vurus / 4.0;

        // 8 ölçülük akor dizisi (Am7 F C G Am7 F Dm7 E7), müzikte iki kez tekrarlanır
        int[][] akorlar =
        {
            new int[] { 57, 60, 64, 67 },   // Am7
            new int[] { 53, 57, 60, 64 },   // Fmaj7
            new int[] { 60, 64, 67, 71 },   // Cmaj7
            new int[] { 55, 59, 62, 67 },   // G
            new int[] { 57, 60, 64, 67 },   // Am7
            new int[] { 53, 57, 60, 64 },   // Fmaj7
            new int[] { 50, 53, 57, 60 },   // Dm7
            new int[] { 52, 56, 59, 62 }    // E7
        };
        int[] kokler = { 45, 41, 48, 43, 45, 41, 38, 40 };

        int olcuSayisi = 16;
        int uzunluk = vurusN * 4 * olcuSayisi;

        float[] davul = new float[uzunluk];
        float[] bas = new float[uzunluk];
        float[] akorTamponu = new float[uzunluk];
        float[] melodi = new float[uzunluk];
        System.Random rnd = new System.Random(5);

        int[] arpSirasi = { 0, 1, 2, 3, 2, 1, 2, 3, 0, 2, 1, 3, 2, 1, 3, 2 };
        int[] basAdimlari = { 0, 3, 6, 8, 10, 14 };
        int[] basOktavi = { 0, 0, 12, 0, 7, 12 };
        int[] akorAdimlari = { 3, 10 };

        for (int b = 0; b < olcuSayisi; b++)
        {
            int[] akor = akorlar[b % 8];
            int kok = kokler[b % 8];
            double bs = b * olcu;
            bool ikinci = b >= 8;

            // Davul: her vuruşta yumuşak kick, 2. ve 4. vuruşta parmak şıklatması
            for (int k = 0; k < 4; k++) Davul(davul, bs + k * vurus, DAVUL_GUCU);
            Fiske(davul, bs + vurus, 2600.0, 200.0, FISKE_GUCU, rnd.Next());
            Fiske(davul, bs + 3.0 * vurus, 2600.0, 200.0, FISKE_GUCU, rnd.Next());

            // İnce tıkırtı: vuruşların arasında
            for (int s = 2; s < 16; s += 4) Sapka(davul, bs + s * onaltilik, 0.08, SAPKA_GUCU, rnd);
            if (ikinci)
            {
                for (int s = 1; s < 16; s += 2) Sapka(davul, bs + s * onaltilik, 0.03, SAPKA_GUCU * 0.4, rnd);
            }

            // Bas
            for (int i = 0; i < basAdimlari.Length; i++)
                Nota(bas, bs + basAdimlari[i] * onaltilik, Frekans(kok + basOktavi[i]), onaltilik * 2.6, BAS_GUCU, Tini.Testere, 2.5, true);

            // Arka fon akoru ve akor vuruşları
            for (int i = 0; i < akor.Length; i++)
            {
                Nota(akorTamponu, bs, Frekans(akor[i]), olcu * 1.05, PAD_GUCU, Tini.Yumusak, 0, true);
                for (int s = 0; s < akorAdimlari.Length; s++)
                    Nota(akorTamponu, bs + akorAdimlari[s] * onaltilik, Frekans(akor[i] + 12), 0.30, AKOR_GUCU, Tini.Testere, 6, true);
            }

            // Parıltılı arpej (ikinci yarıda daha sık)
            for (int s = 0; s < 16; s++)
            {
                if (!ikinci && (s % 2) == 1) continue;

                double guc = ((s % 4) == 0) ? MELODI_GUCU : MELODI_GUCU * ((s % 2) == 0 ? 0.65 : 0.45);
                int midi = akor[arpSirasi[s]] + 12;
                Nota(melodi, bs + s * onaltilik, Frekans(midi), 0.30, guc, Tini.Can, 6, true);
            }
        }

        // Katmanları yumuşat
        Yumusat(bas, 450.0);
        Yumusat(akorTamponu, 2800.0);
        Yumusat(melodi, 4000.0);

        // Arpej yankısı (noktalı sekizlik gecikme; döngünün başıyla sonu birbirine bağlanır)
        int gecikme = vurusN * 3 / 4;
        float[] kuru = (float[])melodi.Clone();
        float[] yanki = (float[])melodi.Clone();
        for (int tur = 0; tur < 4; tur++)
        {
            for (int i = 0; i < uzunluk; i++)
            {
                int kaynak = i - gecikme;
                if (kaynak < 0) kaynak += uzunluk;
                yanki[i] = kuru[i] + 0.40f * yanki[kaynak];
            }
        }
        for (int i = 0; i < uzunluk; i++) melodi[i] = kuru[i] * 0.55f + yanki[i] * 0.45f;

        // Her vuruşta bas, akor ve arpej biraz kısılır (müziğe nefes aldırır)
        float[] t = new float[uzunluk];
        for (int i = 0; i < uzunluk; i++)
        {
            double faz = (double)(i % vurusN) / ORNEK;
            float nefes = (float)Math.Exp(-faz * 9.0);
            float kisma = 1f - 0.55f * nefes;
            float kismaMelodi = 1f - 0.30f * nefes;
            t[i] = davul[i] + (bas[i] + akorTamponu[i]) * kisma + melodi[i] * kismaMelodi;
        }

        Yumusat(t, 5000.0);

        // Önce ortalama yüksekliği ayarla, sonra sivri tepeleri yumuşakça kırp
        double kare = 0.0;
        for (int i = 0; i < uzunluk; i++) kare += (double)t[i] * t[i];
        double ortalama = Math.Sqrt(kare / uzunluk);
        float carp = (float)(ortalama > 0.0000001 ? 0.14 / ortalama : 1.0);
        for (int i = 0; i < uzunluk; i++) t[i] = (float)Math.Tanh(t[i] * carp);

        Normalle(t, 0.6f);
        return t;
    }
}