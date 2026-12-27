using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public class Konsept
{
    public string ad;
    public float[] tonlar; // Konsept renk paleti (renk tonu derecesi, 0-360)
}

[Serializable]
public class GaleriKaydi
{
    public string id;
    public string konseptAdi;
    public int oyYuzdesi;
    public bool kazandi;
    public bool favori;   // Galeride yıldızlanmış mı
    public string tarih;  // "26.12.2026 15:30" gibi (eski kayıtlarda boş olabilir)
    public bool[] parcaVar = new bool[4]; // 0:Üst, 1:Alt, 2:Ayakkabı, 3:Aksesuar
}

[Serializable]
public class GorevDurumu
{
    public string id;       // GorevKatalogu'ndaki görev kimliği
    public int ilerleme;    // Şu an kaçta
    public bool alindi;     // Ödülü alındı mı
}

[Serializable]
public class KayitVerisi
{
    public int altin;
    public int elmas;
    public int seviye;
    public int konseptIndeksi;
    public List<int> acikKiyafetler = new List<int>();
    public List<GaleriKaydi> galeri = new List<GaleriKaydi>();
    public bool konseptYarisildi;
    public string gorevGunu = "";   // Görevlerin hangi güne ait olduğu (yyyy-MM-dd)
    public List<GorevDurumu> gorevler = new List<GorevDurumu>();
    public List<int> hediyeIdleri = new List<int>();  // 7 günlük hediye takvimindeki kıyafet ID'leri
    public int hediyeSirasi;                          // Takvimde kaç hediye alındı (0-7)
    public string hediyeGunu = "";                    // Son hediyenin alındığı gün (yyyy-MM-dd)
    public int etkinlikEnIyi;                         // Eşleştirme oyununda en iyi yıldız (0-3)
    public string etkinlikGunu = "";                  // Hak sayacının ait olduğu gün
    public int etkinlikKullanilan;                    // O gün kullanılan oyun hakkı
    public int deneyim;                               // Bu seviyede biriken XP
}

public class VeriYoneticisi : MonoBehaviour
{
    public static VeriYoneticisi Instance;

    // Altın/elmas/seviye değişince üst bar kendini günceller
    public event Action VeriDegisti;
    // "Yetersiz bakiye", "Galeriye eklendi" gibi kısa mesajlar için
    public event Action<string> BildirimIstendi;

    [Header("Oyuncu Verileri (kayıt dosyası varsa oradan okunur)")]
    public int toplamAltin = 12500;
    public int toplamElmas = 350;
    public int oyuncuSeviye = 12;

    [Header("Günün Konseptleri")]
    public int konseptIndeksi = 0;
    public Konsept[] konseptler = VarsayilanKonseptler();

    // Oyundaki bütün konseptler: ad + 3 renk tonu (renk tonu derecesi: 0 kırmızı, 60 sarı, 120 yeşil, 180 turkuaz, 240 mavi, 300 mor/pembe).
    // Yeni konsept eklemek için aşağıya bir satır daha ekle. Sıra, konseptlerin oyunda geliş sırasıdır.
    // Bu liste her oyun açılışında buradan okunur (sahnedeki eski liste kullanılmaz).
    public static Konsept[] VarsayilanKonseptler()
    {
        return new Konsept[]
        {
            new Konsept { ad = "Gece Yarısı Şıklığı", tonlar = new float[] { 240f, 270f, 210f } },
            new Konsept { ad = "Pastel Rüya",         tonlar = new float[] { 330f, 170f, 50f } },
            new Konsept { ad = "Altın Saat",          tonlar = new float[] { 45f, 30f, 15f } },
            new Konsept { ad = "Neon Sokak",          tonlar = new float[] { 300f, 160f, 190f } },
            new Konsept { ad = "Gül Bahçesi",         tonlar = new float[] { 350f, 330f, 120f } },
            new Konsept { ad = "Okyanus Esintisi",    tonlar = new float[] { 190f, 210f, 170f } },
            new Konsept { ad = "Orman Masalı",        tonlar = new float[] { 120f, 90f, 150f } },
            new Konsept { ad = "Gün Batımı",          tonlar = new float[] { 15f, 35f, 340f } },
            new Konsept { ad = "Lavanta Sabahı",      tonlar = new float[] { 270f, 290f, 320f } },
            new Konsept { ad = "Kış Masalı",          tonlar = new float[] { 200f, 220f, 280f } },
            new Konsept { ad = "Gökkuşağı Partisi",   tonlar = new float[] { 0f, 120f, 240f } },
            new Konsept { ad = "Mercan Resifi",       tonlar = new float[] { 10f, 175f, 330f } },
            new Konsept { ad = "Sonbahar Yaprakları", tonlar = new float[] { 20f, 45f, 5f } },
            new Konsept { ad = "Kiraz Çiçeği",        tonlar = new float[] { 345f, 330f, 355f } }
        };
    }

    [Header("Başlangıçta Açık Kıyafet ID'leri (Üst 101.., Alt 201.., Ayakkabı 301.., Aksesuar 401..)")]
    public int[] baslangicAcikIdler = new int[] { 101, 102, 201, 202 };

    // Oyun başında 2 üst, 2 alt ve TEK ayakkabı açıktır. Aksesuar yoktur (ilk açılan aksesuar en erken Lv.3'te mağazaya gelir).
    // (sahnedeki listeye yazmana gerek yok, burada kodla eklenir)
    private static readonly int[] ekBaslangicIdleri = new int[] { 301 };

    // --- OYUN DENGESİ (para ve ödüller) ---
    public const int BASLANGIC_ALTIN = 250;        // Oyuna ilk girişte altın
    public const int BASLANGIC_ELMAS = 3;          // Oyuna ilk girişte elmas
    public const int YARIS_KAZANMA_ALTIN = 120;    // Yarışı kazanınca
    public const int YARIS_KAZANMA_ELMAS = 1;
    public const int YARIS_KAYBETME_ALTIN = 40;    // Yarışı kaybedince (teselli)

    public static bool BaslangicIdMi(int id)
    {
        for (int i = 0; i < ekBaslangicIdleri.Length; i++)
        {
            if (ekBaslangicIdleri[i] == id) return true;
        }

        VeriYoneticisi v = Instance;
        if (v != null && v.baslangicAcikIdler != null)
        {
            for (int i = 0; i < v.baslangicAcikIdler.Length; i++)
            {
                if (v.baslangicAcikIdler[i] == id) return true;
            }
        }
        return false;
    }

    [Header("Sahne Arası Taşınan Tasarım")]
    public Sprite sonBoyananUstKiyafet;
    public Sprite sonBoyananAltKiyafet;
    public Sprite sonBoyananAyakkabi;
    public Sprite sonBoyananAksesuar;

    // Bu tasarım sırasında kullanılan araçlar (bit maskesi: 0 Kalem, 1 Sprey, 2 Damga, 3 Silgi)
    [NonSerialized] public int kullanilanAracMaskesi = 0;

    // Her kategorinin boyama oranı (0-1) ve baskın renk tonu (0-360, boyanmadıysa -1)
    // OyunYoneticisi.MankeneGiydir yazar, PodyumYoneticisi puanlamada okur
    [NonSerialized] public float[] parcaBoyamaOrani = new float[4];
    [NonSerialized] public float[] parcaBaskinTon = new float[] { -1f, -1f, -1f, -1f };

    // Bu konsept için yarışıldı mı? (Aynı konseptte tekrar tekrar ödül almayı engeller)
    private bool konseptYarisildiBayragi = false;
    public bool konseptYarisildi { get { return konseptYarisildiBayragi; } }

    private List<int> acikKiyafetler = new List<int>();
    private List<GaleriKaydi> galeri = new List<GaleriKaydi>();
    private string gorevGunu = "";
    private List<GorevDurumu> gorevler = new List<GorevDurumu>();
    private List<int> hediyeIdleri = new List<int>();
    private int hediyeSirasi = 0;
    private string hediyeGunu = "";
    private int etkinlikEnIyi = 0;
    private string etkinlikGunu = "";
    private int etkinlikKullanilan = 0;
    private Dictionary<string, Sprite> galeriSpriteOnbellegi = new Dictionary<string, Sprite>();
    private const int MAKSIMUM_GALERI = 24;

    void Awake()
    {
        // Sahne değişince objeyi korur ve ikinci bir kopya oluşmasını engeller
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        konseptler = VarsayilanKonseptler();   // Konsept listesi sahnede değil, yukarıdaki kodda tutulur
        Yukle();
        GorevleriKontrolEt();
    }

    void OnApplicationPause(bool durdu)
    {
        if (durdu && Instance == this) Kaydet();
    }

    void OnApplicationQuit()
    {
        if (Instance == this) Kaydet();
    }

    // --- KAYIT / YÜKLEME ---
    private string KayitYolu { get { return Path.Combine(Application.persistentDataPath, "kayit.json"); } }
    private string GaleriKlasoru { get { return Path.Combine(Application.persistentDataPath, "galeri"); } }

    public void Kaydet()
    {
        try
        {
            KayitVerisi v = new KayitVerisi();
            v.altin = toplamAltin;
            v.elmas = toplamElmas;
            v.seviye = oyuncuSeviye;
            v.konseptIndeksi = konseptIndeksi;
            v.acikKiyafetler = acikKiyafetler;
            v.galeri = galeri;
            v.konseptYarisildi = konseptYarisildiBayragi;
            v.gorevGunu = gorevGunu;
            v.gorevler = gorevler;
            v.hediyeIdleri = hediyeIdleri;
            v.hediyeSirasi = hediyeSirasi;
            v.hediyeGunu = hediyeGunu;
            v.etkinlikEnIyi = etkinlikEnIyi;
            v.etkinlikGunu = etkinlikGunu;
            v.etkinlikKullanilan = etkinlikKullanilan;
            v.deneyim = deneyim;
            File.WriteAllText(KayitYolu, JsonUtility.ToJson(v));
        }
        catch (Exception e)
        {
            Debug.LogWarning("Kayıt yazılamadı: " + e.Message);
        }
    }

    private void Yukle()
    {
        try
        {
            if (File.Exists(KayitYolu))
            {
                KayitVerisi v = JsonUtility.FromJson<KayitVerisi>(File.ReadAllText(KayitYolu));
                if (v != null)
                {
                    toplamAltin = v.altin;
                    toplamElmas = v.elmas;
                    oyuncuSeviye = Mathf.Max(1, v.seviye);
                    deneyim = Mathf.Max(0, v.deneyim);
                    konseptIndeksi = v.konseptIndeksi;
                    if (v.acikKiyafetler != null) acikKiyafetler = v.acikKiyafetler;
                    if (v.galeri != null) galeri = v.galeri;
                    konseptYarisildiBayragi = v.konseptYarisildi;
                    if (v.gorevGunu != null) gorevGunu = v.gorevGunu;
                    if (v.gorevler != null) gorevler = v.gorevler;
                    if (v.hediyeIdleri != null) hediyeIdleri = v.hediyeIdleri;
                    hediyeSirasi = v.hediyeSirasi;
                    if (v.hediyeGunu != null) hediyeGunu = v.hediyeGunu;
                    etkinlikEnIyi = v.etkinlikEnIyi;
                    if (v.etkinlikGunu != null) etkinlikGunu = v.etkinlikGunu;
                    etkinlikKullanilan = v.etkinlikKullanilan;
                }
            }
            else
            {
                // Kayıt dosyası yoksa (oyun ilk kez açılıyor) seviye 1'den ve az parayla başlar
                oyuncuSeviye = BASLANGIC_SEVIYESI;
                deneyim = 0;
                toplamAltin = BASLANGIC_ALTIN;
                toplamElmas = BASLANGIC_ELMAS;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Kayıt okunamadı, varsayılan değerler kullanılacak: " + e.Message);
        }

        // Başlangıçta açık olması gereken kıyafetleri her zaman ekle
        if (baslangicAcikIdler != null)
        {
            for (int i = 0; i < baslangicAcikIdler.Length; i++)
            {
                if (!acikKiyafetler.Contains(baslangicAcikIdler[i]))
                    acikKiyafetler.Add(baslangicAcikIdler[i]);
            }
        }
        for (int i = 0; i < ekBaslangicIdleri.Length; i++)
        {
            if (!acikKiyafetler.Contains(ekBaslangicIdleri[i]))
                acikKiyafetler.Add(ekBaslangicIdleri[i]);
        }
    }

    // --- İLERLEMEYİ SIFIRLA ---
    // Ayarlar penceresindeki "İLERLEMEYİ SIFIRLA" butonu çağırır: hem hafızadaki hem kayıt dosyasındaki her şey baştan başlar.
    public void TumIlerlemeyiSifirla()
    {
        toplamAltin = BASLANGIC_ALTIN;
        toplamElmas = BASLANGIC_ELMAS;
        oyuncuSeviye = BASLANGIC_SEVIYESI;
        deneyim = 0;
        konseptIndeksi = 0;
        konseptYarisildiBayragi = false;

        acikKiyafetler.Clear();
        if (baslangicAcikIdler != null)
        {
            for (int i = 0; i < baslangicAcikIdler.Length; i++) acikKiyafetler.Add(baslangicAcikIdler[i]);
        }
        for (int i = 0; i < ekBaslangicIdleri.Length; i++)
        {
            if (!acikKiyafetler.Contains(ekBaslangicIdleri[i])) acikKiyafetler.Add(ekBaslangicIdleri[i]);
        }

        galeri.Clear();
        galeriSpriteOnbellegi.Clear();
        try
        {
            if (Directory.Exists(GaleriKlasoru)) Directory.Delete(GaleriKlasoru, true);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Galeri klasörü silinemedi: " + e.Message);
        }

        gorevGunu = "";
        gorevler = new List<GorevDurumu>();
        hediyeIdleri = new List<int>();
        hediyeSirasi = 0;
        hediyeGunu = "";
        etkinlikEnIyi = 0;
        etkinlikGunu = "";
        etkinlikKullanilan = 0;

        GorevleriKontrolEt();
        Kaydet();
        UstBariGuncelle();
    }

    // --- SAHNE GEÇİŞİ ---
    public void SahneYukle(string sahneAdi)
    {
        Kaydet();
        SahneGecisi.Git(sahneAdi);   // Podyum perdesiyle geçiş
    }

    // --- PARA / SEVİYE ---
    public void UstBariGuncelle()
    {
        if (VeriDegisti != null) VeriDegisti.Invoke();
    }

    public void ParaEkle(int altin, int elmas)
    {
        toplamAltin += altin;
        toplamElmas += elmas;
        Kaydet();
        UstBariGuncelle();
    }

    public bool ParaHarca(int altinFiyat, int elmasFiyat)
    {
        if (toplamAltin >= altinFiyat && toplamElmas >= elmasFiyat)
        {
            toplamAltin -= altinFiyat;
            toplamElmas -= elmasFiyat;
            Kaydet();
            UstBariGuncelle();
            return true;
        }
        Debug.Log("Yetersiz bakiye!");
        return false;
    }

    public void SeviyeArtir(int miktar)
    {
        oyuncuSeviye += miktar;
        Kaydet();
        UstBariGuncelle();
    }

    // --- SEVİYE VE DENEYİM (XP) ---
    // Oyuncu etkinliklerden XP kazanır. Çubuk dolunca seviye atlar, ödül olarak altın kazanır ve
    // mağazada o seviyenin TEK kıyafeti satın alınabilir hale gelir (KiyafetKatalogu.GerekenSeviye). Kıyafet bedava verilmez.
    public const int BASLANGIC_SEVIYESI = 1;
    public const int MAKSIMUM_SEVIYE = 50;
    public const int HEDIYE_XP = 10;   // Günlük hediye alınca

    private int deneyim = 0;           // Bu seviyede biriken XP

    // Seviye atlayınca: (eski seviye, yeni seviye, mağazada açılan kıyafet ID'leri, kazanılan altın, kazanılan elmas)
    // Her seviyenin ödülü: altın (+ her 5. seviyede elmas). Ayrıca mağazada o seviyenin TEK kıyafeti satın alınabilir olur.
    public event Action<int, int, List<int>, int, int> SeviyeAtladi;

    public int Deneyim { get { return deneyim; } }
    public int SonrakiSeviyeXp { get { return SeviyeIcinXp(oyuncuSeviye); } }
    public bool EnYuksekSeviye { get { return oyuncuSeviye >= MAKSIMUM_SEVIYE; } }

    // Bu seviyeden bir sonrakine geçmek için gereken XP: Lv.1 -> 100, Lv.2 -> 150, Lv.3 -> 200 ...
    public static int SeviyeIcinXp(int seviye)
    {
        return 100 + 50 * (Mathf.Max(1, seviye) - 1);
    }

    // Çubuğun doluluk oranı (0-1)
    public float SeviyeOrani()
    {
        if (EnYuksekSeviye) return 1f;
        return Mathf.Clamp01(deneyim / (float)SeviyeIcinXp(oyuncuSeviye));
    }

    // Seviye atlayınca kazanılan altın/elmas: Lv.2 -> 50 altın, Lv.5 -> 80 altın + 3 elmas, Lv.10 -> 130 altın + 3 elmas
    public static void SeviyeOdulu(int yeniSeviye, out int altin, out int elmas)
    {
        altin = 30 + 10 * yeniSeviye;
        elmas = (yeniSeviye % 5 == 0) ? 3 : 0;
    }

    // Hangi iş kaç XP verir (günlük görev türleriyle aynı işler)
    public static int XpDegeri(GorevTuru tur)
    {
        switch (tur)
        {
            case GorevTuru.PodyumaCik: return 25;      // Her yarış
            case GorevTuru.PodyumuKazan: return 35;    // Kazanırsan ekstra (kazanan toplam 60)
            case GorevTuru.GaleriyeKaydet: return 15;
            case GorevTuru.KiyafetSatinAl: return 15;
            default: return 0;
        }
    }

    // Görev ödülünü alınca verilen XP (bonus görev daha fazla)
    public static int GorevOdulXp(GorevTanimi t)
    {
        return (t != null && t.tur == GorevTuru.HepsiniTamamla) ? 40 : 20;
    }

    // Eşleştirme etkinliği: 10 XP + yıldız başına 10 XP (süre dolarsa 10)
    public static int EtkinlikXp(int yildiz)
    {
        return 10 + 10 * Mathf.Clamp(yildiz, 0, 3);
    }

    // XP ekler. Gerekirse seviye atlatır, her seviye için altın (+elmas) verir, mağazada açılan kıyafeti gösterir, "SEVİYE ATLADIN" penceresini açtırır.
    public void XpEkle(int miktar)
    {
        if (miktar <= 0) return;

        int eskiSeviye = oyuncuSeviye;
        int odulAltin = 0;
        int odulElmas = 0;
        List<int> odulKiyafetleri = new List<int>();

        if (oyuncuSeviye < MAKSIMUM_SEVIYE)
        {
            deneyim += miktar;
            while (oyuncuSeviye < MAKSIMUM_SEVIYE && deneyim >= SeviyeIcinXp(oyuncuSeviye))
            {
                deneyim -= SeviyeIcinXp(oyuncuSeviye);
                oyuncuSeviye++;

                int a;
                int e;
                SeviyeOdulu(oyuncuSeviye, out a, out e);
                odulAltin += a;
                odulElmas += e;

                // Kıyafet bedava verilmez: sadece mağazada bu seviyede açılanlar pencerede gösterilir
                KiyafetKatalogu katalog = KiyafetKatalogu.Al();
                if (katalog != null) odulKiyafetleri.AddRange(katalog.SeviyedeAcilanIdler(oyuncuSeviye));
            }
            if (oyuncuSeviye >= MAKSIMUM_SEVIYE) deneyim = 0;
        }

        toplamAltin += odulAltin;
        toplamElmas += odulElmas;
        Kaydet();
        UstBariGuncelle();

        if (oyuncuSeviye > eskiSeviye && SeviyeAtladi != null)
            SeviyeAtladi.Invoke(eskiSeviye, oyuncuSeviye, odulKiyafetleri, odulAltin, odulElmas);
    }

    // Test için: Inspector'da VeriYoneticisi'nin sağ üstündeki ⋮ menüsünden çalıştırılır (Play modunda)
    [ContextMenu("Test: 100 XP ver")]
    private void TestXpVer()
    {
        XpEkle(100);
    }

    [ContextMenu("Test: Seviyeyi 1'e sıfırla")]
    private void TestSeviyeSifirla()
    {
        oyuncuSeviye = BASLANGIC_SEVIYESI;
        deneyim = 0;
        Kaydet();
        UstBariGuncelle();
    }

    [ContextMenu("Test: Tüm kıyafetleri aç")]
    private void TestTumKiyafetleriAc()
    {
        KiyafetKatalogu k = KiyafetKatalogu.Al();
        if (k == null) return;

        for (int i = 0; i < k.urunler.Count; i++)
        {
            KiyafetKatalogu.Urun u = k.urunler[i];
            if (u != null && !acikKiyafetler.Contains(u.id)) acikKiyafetler.Add(u.id);
        }
        Kaydet();
        Debug.Log("Katalogdaki tüm kıyafetler açıldı.");
    }

    [ContextMenu("Test: Kıyafet kayıtlarını sıfırla (yeni katalog için)")]
    private void TestKiyafetleriSifirla()
    {
        acikKiyafetler.Clear();
        hediyeIdleri.Clear();
        hediyeSirasi = 0;
        hediyeGunu = "";

        if (baslangicAcikIdler != null)
        {
            for (int i = 0; i < baslangicAcikIdler.Length; i++) acikKiyafetler.Add(baslangicAcikIdler[i]);
        }
        for (int i = 0; i < ekBaslangicIdleri.Length; i++)
        {
            if (!acikKiyafetler.Contains(ekBaslangicIdleri[i])) acikKiyafetler.Add(ekBaslangicIdleri[i]);
        }
        Kaydet();
        Debug.Log("Kıyafet kayıtları sıfırlandı. Başlangıç kıyafetleri açık.");
    }

    // --- KIYAFET KİLİTLERİ ---
    public bool KiyafetAcikMi(int id)
    {
        return acikKiyafetler.Contains(id);
    }

    public void KiyafetKilidiniAc(int id)
    {
        if (acikKiyafetler.Contains(id)) return;
        acikKiyafetler.Add(id);
        Kaydet();
        UstBariGuncelle();
    }

    // --- KONSEPT ---
    public Konsept AktifKonsept
    {
        get
        {
            if (konseptler == null || konseptler.Length == 0) return null;
            return konseptler[Mathf.Abs(konseptIndeksi) % konseptler.Length];
        }
    }

    public void SonrakiKonsept()
    {
        konseptIndeksi++;
        konseptYarisildiBayragi = false;
        Kaydet();
    }

    // --- TASARIM (Design -> Podyum) ---
    public Sprite SonBoyananGetir(int kategori)
    {
        switch (kategori)
        {
            case 0: return sonBoyananUstKiyafet;
            case 1: return sonBoyananAltKiyafet;
            case 2: return sonBoyananAyakkabi;
            case 3: return sonBoyananAksesuar;
            default: return null;
        }
    }

    public void TasarimiSifirla()
    {
        sonBoyananUstKiyafet = null;
        sonBoyananAltKiyafet = null;
        sonBoyananAyakkabi = null;
        sonBoyananAksesuar = null;
        kullanilanAracMaskesi = 0;

        for (int i = 0; i < 4; i++)
        {
            parcaBoyamaOrani[i] = 0f;
            parcaBaskinTon[i] = -1f;
        }
    }

    public void ParcaBoyamaVerisiYaz(int kategori, float boyamaOrani, float baskinTon)
    {
        if (kategori < 0 || kategori > 3) return;
        parcaBoyamaOrani[kategori] = boyamaOrani;
        parcaBaskinTon[kategori] = baskinTon;
    }

    public void YarisiTamamla()
    {
        konseptYarisildiBayragi = true;
        Kaydet();
    }

    public void AracKullanildi(int aracNo)
    {
        if (aracNo >= 0 && aracNo < 16) kullanilanAracMaskesi |= (1 << aracNo);
    }

    public int KullanilanAracSayisi()
    {
        int sayi = 0;
        int maske = kullanilanAracMaskesi;
        while (maske != 0)
        {
            sayi += maske & 1;
            maske >>= 1;
        }
        return sayi;
    }

    // --- BİLDİRİM ---
    public void BildirimGonder(string mesaj)
    {
        if (BildirimIstendi != null) BildirimIstendi.Invoke(mesaj);
    }

    // --- GÜNLÜK GÖREVLER ---
    public List<GorevDurumu> GorevListesi
    {
        get
        {
            GorevleriKontrolEt();
            return gorevler;
        }
    }

    public GorevDurumu GorevDurumuBul(string id)
    {
        if (gorevler == null) return null;
        for (int i = 0; i < gorevler.Count; i++)
        {
            if (gorevler[i] != null && gorevler[i].id == id) return gorevler[i];
        }
        return null;
    }

    // Gün değiştiyse görevleri sıfırlar, listede eksik görev varsa ekler.
    // Sıfırlama yapıldıysa true döner.
    public bool GorevleriKontrolEt()
    {
        string bugun = DateTime.Now.ToString("yyyy-MM-dd");
        if (gorevler == null) gorevler = new List<GorevDurumu>();

        bool yeniGun = (gorevGunu != bugun);
        if (yeniGun)
        {
            gorevler.Clear();
            gorevGunu = bugun;
        }

        bool degisti = yeniGun;
        for (int i = 0; i < GorevKatalogu.Liste.Length; i++)
        {
            if (GorevDurumuBul(GorevKatalogu.Liste[i].id) == null)
            {
                GorevDurumu d = new GorevDurumu();
                d.id = GorevKatalogu.Liste[i].id;
                gorevler.Add(d);
                degisti = true;
            }
        }

        if (degisti)
        {
            Kaydet();
            UstBariGuncelle();
        }
        return yeniGun;
    }

    // Bir görev türünde ilerleme kaydeder. Örnek: GorevIlerle(GorevTuru.PodyumuKazan, 1)
    public void GorevIlerle(GorevTuru tur, int miktar)
    {
        if (tur == GorevTuru.HepsiniTamamla || miktar <= 0) return;
        XpEkle(XpDegeri(tur) * miktar); // Her iş XP verir (görev bitse de bitmese de)
        GorevleriKontrolEt();

        bool degisti = false;
        for (int i = 0; i < GorevKatalogu.Liste.Length; i++)
        {
            GorevTanimi t = GorevKatalogu.Liste[i];
            if (t.tur != tur) continue;

            GorevDurumu d = GorevDurumuBul(t.id);
            if (d == null || d.ilerleme >= t.hedef) continue;

            d.ilerleme = Mathf.Min(t.hedef, d.ilerleme + miktar);
            degisti = true;

            if (d.ilerleme >= t.hedef)
                StartCoroutine(GecikmeliBildirim("Görev tamamlandı: " + t.ad, 2.5f));
        }

        if (!degisti) return;

        BonusGoreviniGuncelle();
        Kaydet();
        UstBariGuncelle();
    }

    // Diğer görevlerin kaçı bittiyse bonus görevin ilerlemesi o kadar olur
    private void BonusGoreviniGuncelle()
    {
        int biten = 0;
        for (int i = 0; i < GorevKatalogu.Liste.Length; i++)
        {
            GorevTanimi t = GorevKatalogu.Liste[i];
            if (t.tur == GorevTuru.HepsiniTamamla) continue;

            GorevDurumu d = GorevDurumuBul(t.id);
            if (d != null && d.ilerleme >= t.hedef) biten++;
        }

        for (int i = 0; i < GorevKatalogu.Liste.Length; i++)
        {
            GorevTanimi t = GorevKatalogu.Liste[i];
            if (t.tur != GorevTuru.HepsiniTamamla) continue;

            GorevDurumu d = GorevDurumuBul(t.id);
            if (d == null) continue;

            int onceki = d.ilerleme;
            d.ilerleme = Mathf.Min(t.hedef, biten);
            if (onceki < t.hedef && d.ilerleme >= t.hedef)
                StartCoroutine(GecikmeliBildirim("Görev tamamlandı: " + t.ad, 5.2f));
        }
    }

    // Tamamlanmış görevin ödülünü verir. Başarılıysa true döner.
    public bool GorevOdulAl(string id)
    {
        GorevleriKontrolEt();

        GorevTanimi t = GorevKatalogu.Bul(id);
        GorevDurumu d = GorevDurumuBul(id);
        if (t == null || d == null || d.alindi || d.ilerleme < t.hedef) return false;

        d.alindi = true;
        ParaEkle(t.odulAltin, t.odulElmas); // Kaydeder ve üst barı günceller
        XpEkle(GorevOdulXp(t));
        return true;
    }

    // Ödülü alınmayı bekleyen (bitmiş ama alınmamış) görev sayısı
    public int AlinabilirGorevSayisi()
    {
        GorevleriKontrolEt();

        int sayi = 0;
        for (int i = 0; i < GorevKatalogu.Liste.Length; i++)
        {
            GorevTanimi t = GorevKatalogu.Liste[i];
            GorevDurumu d = GorevDurumuBul(t.id);
            if (d != null && !d.alindi && d.ilerleme >= t.hedef) sayi++;
        }
        return sayi;
    }

    // Mesajlar üst üste binmesin diye (örn. "satın alındı!" yazısı) biraz sonra gösterir
    private IEnumerator GecikmeliBildirim(string mesaj, float saniye)
    {
        yield return new WaitForSecondsRealtime(saniye);
        BildirimGonder(mesaj);
    }

    // --- GÜNLÜK HEDİYELER (7 günlük kıyafet takvimi, altın ya da elmas VERMEZ) ---
    public const int HEDIYE_GUN_SAYISI = 7;

    private static string BugunAnahtari()
    {
        return DateTime.Now.ToString("yyyy-MM-dd");
    }

    // Takvimde kaç hediye alındı (0-7)
    public int HediyeSirasi
    {
        get
        {
            HediyeleriKontrolEt();
            return hediyeSirasi;
        }
    }

    // Bugünün hediyesi alınabilir mi?
    public bool HediyeAlinabilirMi()
    {
        HediyeleriKontrolEt();
        return hediyeGunu != BugunAnahtari();
    }

    // 7 gün de alındıysa ve yeni gün başladıysa takvimi baştan başlatır
    private void HediyeleriKontrolEt()
    {
        if (hediyeIdleri == null) hediyeIdleri = new List<int>();

        if (hediyeSirasi >= HEDIYE_GUN_SAYISI && hediyeGunu != BugunAnahtari())
        {
            hediyeSirasi = 0;
            hediyeIdleri.Clear();
            Kaydet();
        }
    }

    // Takvimdeki 7 kıyafetin ID'leri (-1: verilecek kıyafet kalmadı). Yoksa kilitli Üst/Alt kıyafetlerden hazırlar.
    public List<int> HediyeListesi()
    {
        HediyeleriKontrolEt();

        bool eklendi = false;
        while (hediyeIdleri.Count < HEDIYE_GUN_SAYISI)
        {
            hediyeIdleri.Add(HediyeKiyafetiSec(hediyeIdleri.Count));
            eklendi = true;
        }
        if (eklendi) Kaydet();
        return hediyeIdleri;
    }

    // Henüz açılmamış bir Üst/Alt kıyafet seçer. Çift günler Üst, tek günler Alt tercih edilir.
    private int HediyeKiyafetiSec(int gunIndeksi)
    {
        KiyafetKatalogu katalog = KiyafetKatalogu.Al();
        if (katalog == null) return -1;

        int tercihKategori = gunIndeksi % 2;
        List<int> tercihli = new List<int>();
        List<int> hepsi = new List<int>();

        for (int i = 0; i < katalog.urunler.Count; i++)
        {
            KiyafetKatalogu.Urun u = katalog.urunler[i];
            if (u == null || u.sprite == null || u.kategori > 1) continue;
            if (KiyafetAcikMi(u.id) || hediyeIdleri.Contains(u.id)) continue;

            hepsi.Add(u.id);
            if (u.kategori == tercihKategori) tercihli.Add(u.id);
        }

        List<int> havuz = (tercihli.Count > 0) ? tercihli : hepsi;
        if (havuz.Count == 0) return -1;
        return havuz[UnityEngine.Random.Range(0, havuz.Count)];
    }

    // Bugünün hediyesini verir. Başarılıysa true döner; kiyafetId açılan kıyafettir (-1: şu an verilecek kıyafet kalmamış).
    public bool HediyeAl(out int kiyafetId)
    {
        kiyafetId = -1;
        if (!HediyeAlinabilirMi()) return false;

        List<int> liste = HediyeListesi();
        int sira = Mathf.Clamp(hediyeSirasi, 0, HEDIYE_GUN_SAYISI - 1);
        int id = liste[sira];

        // Oyuncu bu kıyafeti bu arada mağazadan aldıysa yerine başka bir kilitli kıyafet seç
        if (id < 0 || KiyafetAcikMi(id))
        {
            id = HediyeKiyafetiSec(sira);
            liste[sira] = id;
        }

        hediyeSirasi++;
        hediyeGunu = BugunAnahtari();
        kiyafetId = id;

        if (id >= 0) KiyafetKilidiniAc(id); // Kaydeder ve üst barı günceller
        else { Kaydet(); UstBariGuncelle(); }
        XpEkle(HEDIYE_XP);
        return true;
    }

    // --- ETKİNLİK (kıyafet eşleştirme mini oyunu) ---
    public const int ETKINLIK_GUNLUK_HAK = 3;

    public int EtkinlikEnIyi { get { return etkinlikEnIyi; } }

    // Gün değiştiyse haklar yenilenir
    private void EtkinlikGunuKontrolEt()
    {
        string bugun = BugunAnahtari();
        if (etkinlikGunu != bugun)
        {
            etkinlikGunu = bugun;
            etkinlikKullanilan = 0;
        }
    }

    // Bugün kaç hak kullanıldı (0-3). 3. hak reklamlıdır.
    public int EtkinlikKullanilanHak()
    {
        EtkinlikGunuKontrolEt();
        return etkinlikKullanilan;
    }

    public int EtkinlikKalanHak()
    {
        return Mathf.Max(0, ETKINLIK_GUNLUK_HAK - EtkinlikKullanilanHak());
    }

    // Oyun başlarken bir hak harcar. Hak yoksa false döner.
    public bool EtkinlikHakKullan()
    {
        if (EtkinlikKalanHak() <= 0) return false;

        etkinlikKullanilan++;
        Kaydet();
        UstBariGuncelle();
        return true;
    }

    // Oyun bitince yıldız rekorunu ve ödülü işler
    public void EtkinlikSonucuIsle(int yildiz, int altin, int elmas)
    {
        if (yildiz > etkinlikEnIyi) etkinlikEnIyi = yildiz;
        ParaEkle(altin, elmas); // Kaydeder ve üst barı günceller
        XpEkle(EtkinlikXp(yildiz));
    }

    // --- GALERİ ---
    public List<GaleriKaydi> GaleriListesi { get { return galeri; } }

    private string ParcaYolu(string id, int kategori)
    {
        return Path.Combine(GaleriKlasoru, id + "_" + kategori + ".png");
    }

    public void GaleriyeKaydet(string konseptAdi, int oyYuzdesi, bool kazandi, Sprite[] parcalar)
    {
        GaleriKaydi k = new GaleriKaydi();
        k.id = DateTime.UtcNow.Ticks.ToString();
        k.konseptAdi = konseptAdi;
        k.oyYuzdesi = oyYuzdesi;
        k.kazandi = kazandi;
        k.tarih = DateTime.Now.ToString("dd.MM.yyyy HH:mm");

        try { Directory.CreateDirectory(GaleriKlasoru); }
        catch (Exception e) { Debug.LogWarning("Galeri klasörü açılamadı: " + e.Message); }

        for (int i = 0; i < 4; i++)
        {
            Sprite s = (parcalar != null && i < parcalar.Length) ? parcalar[i] : null;
            if (s == null) continue;

            try
            {
                File.WriteAllBytes(ParcaYolu(k.id, i), s.texture.EncodeToPNG());
                k.parcaVar[i] = true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Galeri görseli kaydedilemedi (Read/Write kapalı olabilir): " + e.Message);
            }
        }

        galeri.Add(k);

        // Sınır aşılırsa en eski kaydı sil; favoriler korunur (hepsi favoriyse en eskisi gider)
        while (galeri.Count > MAKSIMUM_GALERI)
        {
            int silinecek = 0;
            for (int i = 0; i < galeri.Count; i++)
            {
                if (!galeri[i].favori) { silinecek = i; break; }
            }
            GaleriGorselleriniSil(galeri[silinecek]);
            galeri.RemoveAt(silinecek);
        }

        Kaydet();
        GorevIlerle(GorevTuru.GaleriyeKaydet, 1);
    }

    // Galeriden bir kombini siler (kayıt + resim dosyaları)
    public void GaleriSil(GaleriKaydi k)
    {
        if (k == null) return;
        GaleriGorselleriniSil(k);
        galeri.Remove(k);
        Kaydet();
    }

    // Favori yıldızını açar / kapatır
    public void GaleriFavoriDegistir(GaleriKaydi k)
    {
        if (k == null) return;
        k.favori = !k.favori;
        Kaydet();
    }

    private void GaleriGorselleriniSil(GaleriKaydi k)
    {
        for (int i = 0; i < 4; i++)
        {
            try
            {
                string yol = ParcaYolu(k.id, i);
                if (File.Exists(yol)) File.Delete(yol);
            }
            catch (Exception) { }
            galeriSpriteOnbellegi.Remove(k.id + "_" + i);
        }
    }

    public Sprite GaleriSpriteYukle(GaleriKaydi k, int kategori)
    {
        if (k == null || kategori < 0 || kategori > 3) return null;
        if (k.parcaVar == null || kategori >= k.parcaVar.Length || !k.parcaVar[kategori]) return null;

        string anahtar = k.id + "_" + kategori;
        Sprite onbellek;
        if (galeriSpriteOnbellegi.TryGetValue(anahtar, out onbellek) && onbellek != null) return onbellek;

        string yol = ParcaYolu(k.id, kategori);
        if (!File.Exists(yol)) return null;

        try
        {
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(yol));
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            galeriSpriteOnbellegi[anahtar] = sp;
            return sp;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Galeri görseli okunamadı: " + e.Message);
            return null;
        }
    }
}