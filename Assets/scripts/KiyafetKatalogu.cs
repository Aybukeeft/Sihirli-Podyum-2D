using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Oyundaki tüm kıyafetlerin listesi (Shop bunu okur).
// Dosya Assets/Resources/KiyafetKatalogu.asset olarak OTOMATİK oluşur.
// Design sahnesini Play'de bir kez çalıştırınca kıyafetler kendiliğinden listeye eklenir.
// İsimleri bu dosyadan değiştirebilirsin. Fiyatlar ve seviye şartları kıyafetin sırasına göre aşağıdaki kodda hesaplanır
// (ALTIN_TABAN, ALTIN_SEVIYE_ARTISI, ELMASLI_KIYAFET_ARALIGI sayılarını değiştirerek ucuzlatıp pahalılaştırabilirsin).
public class KiyafetKatalogu : ScriptableObject
{
    [Serializable]
    public class Urun
    {
        public string ad;
        public int id;
        [Tooltip("0: Üst, 1: Alt, 2: Ayakkabı, 3: Aksesuar")]
        public int kategori;
        public Sprite sprite;
        public int altinFiyat;
        public int elmasFiyat;
        [Tooltip("0: seviye şartı kendiliğinden hesaplanır (her seviyede mağazada tek kıyafet açılır). 1 ve üstü: Shop'ta bu seviyede açılır.")]
        public int seviyeSarti;
    }

    public List<Urun> urunler = new List<Urun>();

    private static KiyafetKatalogu ornek;

    public static KiyafetKatalogu Al()
    {
        if (ornek != null) return ornek;

        ornek = Resources.Load<KiyafetKatalogu>("KiyafetKatalogu");

#if UNITY_EDITOR
        if (ornek == null)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");

            KiyafetKatalogu yeni = CreateInstance<KiyafetKatalogu>();
            AssetDatabase.CreateAsset(yeni, "Assets/Resources/KiyafetKatalogu.asset");
            AssetDatabase.SaveAssets();
            ornek = yeni;
            Debug.Log("KiyafetKatalogu dosyası oluşturuldu: Assets/Resources/KiyafetKatalogu");
        }
#endif
        return ornek;
    }

    // Kıyafet butonlarını kuran script çağırır. Sadece editörde çalışır, oyunda hiçbir şey yapmaz.
    public static void Kaydet(int kategori, int id, Sprite sprite)
    {
#if UNITY_EDITOR
        if (sprite == null) return;

        KiyafetKatalogu k = Al();
        if (k == null) return;

        bool degisti = false;
        Urun urun = null;

        for (int i = k.urunler.Count - 1; i >= 0; i--)
        {
            Urun u = k.urunler[i];
            bool ayniKiyafet = (u.kategori == kategori && u.sprite != null && u.sprite.name == sprite.name);
            bool ayniId = (u.kategori == kategori && u.id == id);

            if (ayniKiyafet)
            {
                urun = u;
            }
            else if (ayniId)
            {
                // Aynı ID'yi başka bir kıyafet almış, eski kayıt artık geçersiz
                k.urunler.RemoveAt(i);
                degisti = true;
            }
        }

        if (urun == null)
        {
            urun = new Urun();
            urun.kategori = kategori;
            urun.ad = VarsayilanAd(kategori, id, sprite.name);
            VarsayilanFiyat(id, out urun.altinFiyat, out urun.elmasFiyat);
            k.urunler.Add(urun);
            degisti = true;
        }

        if (urun.id != id) { urun.id = id; degisti = true; }
        if (AdKotuMu(urun.ad))
        {
            urun.ad = VarsayilanAd(kategori, id, sprite.name);
            degisti = true;
        }
        if (urun.sprite != sprite) { urun.sprite = sprite; degisti = true; }

        if (degisti)
        {
            EditorUtility.SetDirty(k);
            AssetDatabase.SaveAssets();
        }
#endif
    }

    // --- SEVİYE ŞARTI ---
    // Her seviyede mağazada TEK kıyafet açılır (Lv.2'den başlayarak). Kıyafet bedava verilmez: açılınca parayla satın alınır.
    // Kıyafetler kategorilere dengeli dağıtılıp sıraya dizilir (üst, alt, ayakkabı, aksesuar karışık).
    // Aksesuarlar ilk iki seviyede açılmaz: en erken Lv.3'te açılır.
    // seviyeSarti 1 ve üstü yazılmışsa o kıyafet için bu sıra yerine yazılan seviye kullanılır.
    public const int AKSESUAR_ILK_SEVIYE = 3;
    public const int ILK_ACILIM_SEVIYESI = 2;
    public const int EN_YUKSEK_SART = 50;

    // --- FİYATLAR (kıyafetin açıldığı seviyeye göre koddan hesaplanır) ---
    // Altın fiyatı = ALTIN_TABAN + ALTIN_SEVIYE_ARTISI x seviye   (Lv.2 -> 270, Lv.10 -> 750, Lv.20 -> 1350)
    // Sıradaki her 6. kıyafet elmasla satılır (fiyat 4 + seviye/4: Lv.7 -> 5, Lv.25 -> 10).
    public const int ALTIN_TABAN = 150;
    public const int ALTIN_SEVIYE_ARTISI = 60;
    public const int ELMASLI_KIYAFET_ARALIGI = 6;

    private static Dictionary<int, int> seviyeHaritasi = new Dictionary<int, int>();
    private static Dictionary<int, int> siraHaritasi = new Dictionary<int, int>();
    private static KiyafetKatalogu haritaKatalogu;
    private static int haritaUrunSayisi = -1;

    public static int GerekenSeviye(Urun u)
    {
        if (u == null) return 1;
        if (u.seviyeSarti > 0) return u.seviyeSarti;
        if (BaslangictaAcikMi(u.id)) return 1;

        ProgramiHazirla();
        int seviye;
        if (seviyeHaritasi.TryGetValue(u.id, out seviye)) return seviye;
        return 1;
    }

    // Katalogdaki her kıyafetin hangi seviyede açılacağını hesaplar (katalog değişirse yeniden hesaplar)
    private static void ProgramiHazirla()
    {
        KiyafetKatalogu k = Al();
        if (k == null || k.urunler == null) return;
        if (k == haritaKatalogu && k.urunler.Count == haritaUrunSayisi) return;

        haritaKatalogu = k;
        haritaUrunSayisi = k.urunler.Count;
        seviyeHaritasi.Clear();
        siraHaritasi.Clear();

        List<int>[] kuyruk = new List<int>[4];
        for (int i = 0; i < 4; i++) kuyruk[i] = new List<int>();

        for (int i = 0; i < k.urunler.Count; i++)
        {
            Urun u = k.urunler[i];
            if (u == null || u.seviyeSarti > 0 || BaslangictaAcikMi(u.id)) continue;
            kuyruk[Mathf.Clamp(u.kategori, 0, 3)].Add(u.id);
        }
        for (int i = 0; i < 4; i++) kuyruk[i].Sort();

        int[] alinan = new int[4];
        float[] puan = new float[4];
        int seviye = ILK_ACILIM_SEVIYESI;
        int sira = 0;

        for (int guvenlik = 0; guvenlik < 1000; guvenlik++)
        {
            int[] kalan = new int[4];
            int toplamKalan = 0;
            for (int c = 0; c < 4; c++)
            {
                kalan[c] = kuyruk[c].Count - alinan[c];
                toplamKalan += kalan[c];
            }
            if (toplamKalan <= 0) break;

            // Dengeli dağıtım: kıyafeti çok olan kategori daha sık sıraya girer
            int secilen = -1;
            for (int c = 0; c < 4; c++)
            {
                if (kalan[c] <= 0) continue;
                puan[c] += kalan[c];
                bool uygun = !(c == 3 && seviye < AKSESUAR_ILK_SEVIYE);
                if (uygun && (secilen < 0 || puan[c] > puan[secilen])) secilen = c;
            }

            if (secilen < 0)
            {
                seviye++;   // Sadece aksesuar kaldıysa ve seviye erkense bir seviye atla
                continue;
            }

            puan[secilen] -= toplamKalan;
            int id = kuyruk[secilen][alinan[secilen]];
            alinan[secilen]++;

            seviyeHaritasi[id] = Mathf.Min(seviye, EN_YUKSEK_SART);
            siraHaritasi[id] = sira;
            sira++;
            seviye++;
        }
    }

    private static bool ElmasliMi(Urun u)
    {
        if (u == null || u.seviyeSarti > 0 || BaslangictaAcikMi(u.id)) return false;

        ProgramiHazirla();
        int sira;
        if (!siraHaritasi.TryGetValue(u.id, out sira)) return false;
        return (sira % ELMASLI_KIYAFET_ARALIGI) == ELMASLI_KIYAFET_ARALIGI - 1;
    }

    public static int AltinFiyati(Urun u)
    {
        if (u == null || BaslangictaAcikMi(u.id) || ElmasliMi(u)) return 0;

        int fiyat = ALTIN_TABAN + ALTIN_SEVIYE_ARTISI * GerekenSeviye(u);
        return Mathf.RoundToInt(fiyat / 10f) * 10;
    }

    public static int ElmasFiyati(Urun u)
    {
        if (u == null || BaslangictaAcikMi(u.id) || !ElmasliMi(u)) return 0;

        return 4 + GerekenSeviye(u) / 4;
    }

    private static bool BaslangictaAcikMi(int id)
    {
        return VeriYoneticisi.BaslangicIdMi(id);
    }

    // eskiSeviye ile yeniSeviye arasında (yeni dahil) mağazada açılan, henüz alınmamış kıyafet sayısı
    public int SeviyedeAcilanSayisi(int eskiSeviye, int yeniSeviye)
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;
        int sayi = 0;

        for (int i = 0; i < urunler.Count; i++)
        {
            Urun u = urunler[i];
            if (u == null || u.sprite == null) continue;

            int sart = GerekenSeviye(u);
            if (sart <= eskiSeviye || sart > yeniSeviye) continue;
            if (v != null && v.KiyafetAcikMi(u.id)) continue;
            sayi++;
        }
        return sayi;
    }

    // Bu seviyede mağazada açılan, henüz alınmamış kıyafetlerin ID'leri (seviye atlama penceresi gösterir)
    public List<int> SeviyedeAcilanIdler(int seviye)
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;
        List<int> liste = new List<int>();

        for (int i = 0; i < urunler.Count; i++)
        {
            Urun u = urunler[i];
            if (u == null || u.sprite == null) continue;
            if (GerekenSeviye(u) != seviye || BaslangictaAcikMi(u.id)) continue;
            if (v != null && v.KiyafetAcikMi(u.id)) continue;
            liste.Add(u.id);
        }
        return liste;
    }

    public Urun IdIleBul(int id)
    {
        for (int i = 0; i < urunler.Count; i++)
        {
            if (urunler[i].id == id) return urunler[i];
        }
        return null;
    }

    private static void VarsayilanFiyat(int id, out int altin, out int elmas)
    {
        altin = 0;
        elmas = 0;

        if (VeriYoneticisi.BaslangicIdMi(id)) return;

        int sira = id % 100; // 1, 2, 3...
        if (sira % 6 == 0)
        {
            elmas = 10 + 5 * ((sira / 6) % 3);   // her 6. kıyafet elmasla satılır
        }
        else
        {
            altin = 200 + 100 * ((sira + 4) % 5); // 200 ile 600 arası
        }
    }

    // İsim boşsa ya da resim dosyasının adı gibi görünüyorsa (Gemini_..., Photoroom_...) "kötü" sayılır
    public static bool AdKotuMu(string ad)
    {
        if (string.IsNullOrEmpty(ad)) return true;
        return ad.Contains("Gemini") || ad.Contains("Photoroom") || ad.Contains("_");
    }

    // Shop'ta kartın üstünde görünecek isim. Kötü isim varsa düzgününü üretir.
    public static string GorunenAd(Urun u)
    {
        if (u == null) return "";
        if (!AdKotuMu(u.ad)) return u.ad;
        string spriteAdi = (u.sprite != null) ? u.sprite.name : u.ad;
        return VarsayilanAd(u.kategori, u.id, spriteAdi);
    }

    private static readonly string[] altAdlari =
    {
        "Mini Etek", "Plise Etek", "Kalem Etek", "A Kesim Midi Etek", "Uzun Etek",
        "Kot Pantolon", "Bol Paça Pantolon", "Şort", "Tayt", "Kargo Pantolon"
    };

    private static readonly string[] kategoriAdlari = { "Üst", "Alt", "Ayakkabı", "Aksesuar" };

    private static string VarsayilanAd(int kategori, int id, string spriteAdi)
    {
        string bilinen = BilinenAd(spriteAdi);
        if (bilinen != null) return bilinen;

        // Alt kıyafetler: dosya adının sonundaki sıra numarasına göre (..._0, ..._1 gibi)
        if (kategori == 1)
        {
            int alt = spriteAdi.LastIndexOf('_');
            int sira;
            if (alt >= 0 && int.TryParse(spriteAdi.Substring(alt + 1), out sira) && sira >= 0 && sira < altAdlari.Length)
                return altAdlari[sira];
        }

        // Hiçbiri uymadıysa: "Alt 11" gibi sade bir isim
        string kat = (kategori >= 0 && kategori < kategoriAdlari.Length) ? kategoriAdlari[kategori] : "Kıyafet";
        return kat + " " + (id % 100);
    }

    private static string BilinenAd(string spriteAdi)
    {
        switch (spriteAdi)
        {
            case "Ust_Tisort": return "Basic Tişört";
            case "Ust_UzunKollu": return "Uzun Kollu Üst";
            case "Ust_KareYaka": return "Ribana Kare Yaka";
            case "Ust_BogazliKolsuz": return "Boğazlı Kolsuz";
            case "Ust_HalterBluz": return "Halter Bluz";
            case "Ust_BalonCrop": return "Kalp Yaka Balon Crop";
            case "Ust_KruvazeBluz": return "Kelebek Kollu Kruvaze";
            case "Ust_KorseTop": return "Korse Top";
            case "Ust_Blazer": return "Blazer Ceket";
            case "Ust_Biker": return "Biker Ceket";
            case "Ust_KorseElbise": return "Korse Elbise";

            case "Alt_Sort": return "Kot Şort";
            case "Alt_Tayt": return "Tayt";
            case "Alt_PliseEtek": return "Plise Etek";
            case "Alt_KusakliSort": return "Kemerli Şort";
            case "Alt_KatliEtek": return "Katlı Etek";
            case "Alt_GenisPaca": return "Palazzo Pantolon";

            case "Ayakkabi_Babet": return "Babet";
            case "Ayakkabi_Sandalet": return "Sandalet";
            case "Ayakkabi_SivriBabet": return "Sivri Burun Babet";
            case "Ayakkabi_KalinTaban": return "Kalın Tabanlı Ayakkabı";
            case "Ayakkabi_Bot": return "Bot";
            case "Ayakkabi_BagcikliBot": return "Bağcıklı Bot";

            case "Aksesuar_Kupe": return "Püsküllü Küpe";
            case "Aksesuar_Gerdanlik": return "Gerdanlık";
            case "Aksesuar_KatliKolye": return "Katlı Kolye";
            case "Aksesuar_YildizKupe": return "Yıldız Halka Küpe";
            case "Aksesuar_Manset": return "Manşet Bileklik";
            case "Aksesuar_Tac": return "Taç";

            case "kıyafet2_0": return "Kısa Kollu Tişört";
            case "kıyafet2_1": return "V Yaka Tişört";
            case "kıyafet2_2": return "Kolsuz Kısa Üst";
            case "kıyafet2_3": return "Askılı Atlet";
            case "kıyafet2_4": return "Balıkçı Yaka";
            case "kıyafet2_5": return "Kapüşonlu Sweatshirt";
            case "kıyafet2_6": return "Kare Yaka Tişört";
            case "kıyafet2_7": return "Gömlek";
            case "kıyafet2_8": return "Hırka";
            case "kıyafet2_9": return "Straplez Üst";

            case "kıyafet3_0": return "Fırfırlı Düşük Omuz";
            case "kıyafet3_1": return "Balon Kollu Crop";
            case "kıyafet3_2": return "Kruvaze Bluz";
            case "kıyafet3_3": return "Tek Omuzlu Üst";
            case "kıyafet3_4": return "Halter Yaka Üst";
            case "kıyafet3_5": return "Peplum Üst";
            case "kıyafet3_6": return "Dökümlü Askılı";
            case "kıyafet3_7": return "İspanyol Kollu Bluz";
            case "kıyafet3_8": return "Fiyonklu Bluz";
            case "kıyafet3_9": return "Büzgülü Atlet";

            case "alt1_0": return "Mini Etek";
            case "alt1_1": return "Plise Etek";
            case "alt1_2": return "Kalem Etek";
            case "alt1_3": return "A Kesim Midi Etek";
            case "alt1_4": return "Uzun Etek";
            case "alt1_5": return "Kot Pantolon";
            case "alt1_6": return "Bol Paça Pantolon";
            case "alt1_7": return "Şort";
            case "alt1_8": return "Tayt";
            case "alt1_9": return "Kargo Pantolon";
        }
        return null;
    }
}