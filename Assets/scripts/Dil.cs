using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

// OYUNUN DİL SİSTEMİ (Türkçe / İngilizce)
//
// Sahneye eklemen gerekmez: oyun açılınca kendiliğinden çalışır ve Ayarlar > DİL satırından değiştirilir.
// Seçilen dil kaydedilir, oyun kapanıp açılınca hatırlanır.
//
// Nasıl çalışır: ekrandaki her TextMeshPro yazısına bakar. İngilizce seçiliyse bilinen Türkçe yazıları
// İngilizceye çevirir, Türkçe seçiliyse eski haline döndürür. Diğer scriptlerin değişmesi gerekmez.
//
// Yeni bir yazı eklersen ve İngilizcede Türkçe kalırsa: aşağıdaki "sozluk" listesine
// "Türkçe yazı", "English text" şeklinde bir çift ekle. Sayılar için {0}, {1} kullanılır
// (örnek: "Hamle: {0}", "Moves: {0}").
public class Dil : MonoBehaviour
{
    public const int TURKCE = 0;
    public const int INGILIZCE = 1;
    private const string KayitAnahtari = "dil";

    // Dil değişince çalışır (isteyen scriptler dinleyebilir)
    public static event Action DilDegisti;

    private static int aktif = -1;
    private static Dil ornek;

    public static int Aktif
    {
        get
        {
            if (aktif < 0) aktif = PlayerPrefs.GetInt(KayitAnahtari, TURKCE) == INGILIZCE ? INGILIZCE : TURKCE;
            return aktif;
        }
    }

    public static bool Ingilizce { get { return Aktif == INGILIZCE; } }

    // Ayarlar'daki düğmede görünen ad (diller kendi adlarıyla yazılır, çevrilmez)
    public static string AktifDilAdi { get { return Ingilizce ? "ENGLISH" : "TÜRKÇE"; } }

    public static void Degistir(int yeniDil)
    {
        yeniDil = (yeniDil == INGILIZCE) ? INGILIZCE : TURKCE;
        if (yeniDil == Aktif) return;

        aktif = yeniDil;
        PlayerPrefs.SetInt(KayitAnahtari, yeniDil);
        PlayerPrefs.Save();
        bellek.Clear();

        if (ornek != null) ornek.YazilariSifirla();
        if (DilDegisti != null) DilDegisti.Invoke();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Baslat()
    {
        if (ornek != null) return;

        GameObject go = new GameObject("DilCeviricisi");
        DontDestroyOnLoad(go);
        ornek = go.AddComponent<Dil>();
    }

    // ----------------------------------------------------------------------------------------------
    // Ekrandaki yazıları dolaşıp çeviren kısım
    // ----------------------------------------------------------------------------------------------
    private class Kayit
    {
        public TMP_Text yazi;
        public string orijinal;   // Scriptin yazdığı ilk (Türkçe) yazı
        public string cevrilen;   // Bizim yazdığımız yazı
    }

    private readonly Dictionary<int, Kayit> kayitlar = new Dictionary<int, Kayit>();
    private int kareSayaci = 0;

#if UNITY_EDITOR
    private readonly HashSet<string> bildirilenler = new HashSet<string>();
#endif

    void OnDestroy()
    {
        if (ornek == this) ornek = null;
    }

    void LateUpdate()
    {
        TMP_Text[] hepsi = FindObjectsByType<TMP_Text>(FindObjectsSortMode.None);

        for (int i = 0; i < hepsi.Length; i++)
        {
            TMP_Text t = hepsi[i];
            if (t == null) continue;

            string su = t.text;
            if (string.IsNullOrEmpty(su)) continue;

            int id = t.GetInstanceID();
            Kayit k;
            kayitlar.TryGetValue(id, out k);

            // Hâlâ bizim yazdığımız yazı duruyorsa dokunma
            if (k != null && su == k.cevrilen) continue;

            string sonuc = Cevir(su);
            if (sonuc == su)
            {
                if (k != null) kayitlar.Remove(id);
#if UNITY_EDITOR
                if (Ingilizce) CevrilmeyeniBildir(su);
#endif
                continue;
            }

            t.text = sonuc;
            if (k == null)
            {
                k = new Kayit();
                k.yazi = t;
                kayitlar[id] = k;
            }
            k.orijinal = su;
            k.cevrilen = sonuc;
        }

        kareSayaci++;
        if (kareSayaci % 300 == 0) YokOlanlariTemizle();
    }

    private void YokOlanlariTemizle()
    {
        List<int> silinecek = null;
        foreach (KeyValuePair<int, Kayit> kv in kayitlar)
        {
            if (kv.Value.yazi == null)
            {
                if (silinecek == null) silinecek = new List<int>();
                silinecek.Add(kv.Key);
            }
        }
        if (silinecek != null)
        {
            for (int i = 0; i < silinecek.Count; i++) kayitlar.Remove(silinecek[i]);
        }
    }

    // Dil değişince çevrilmiş yazıları ilk haline döndürür (sonra LateUpdate yeni dile göre yeniden çevirir)
    private void YazilariSifirla()
    {
        foreach (KeyValuePair<int, Kayit> kv in kayitlar)
        {
            Kayit k = kv.Value;
            if (k.yazi != null && k.yazi.text == k.cevrilen) k.yazi.text = k.orijinal;
        }
        kayitlar.Clear();
    }

#if UNITY_EDITOR
    // Sadece Unity editöründe: İngilizcede çevrilmemiş kalan yazıları Console'a bir kez yazar
    private void CevrilmeyeniBildir(string metin)
    {
        if (!Regex.IsMatch(metin, @"[A-Za-zÇĞİÖŞÜçğıöşü]{3}")) return;
        if (metin == "TÜRKÇE" || metin == "ENGLISH" || metin == "XP" || metin == "SİHİRLİ PODYUM") return;
        if (bildirilenler.Add(metin)) Debug.Log("[Dil] Çevrilmedi: \"" + metin + "\"");
    }
#endif

    // ----------------------------------------------------------------------------------------------
    // Çeviri
    // ----------------------------------------------------------------------------------------------
    private static readonly Dictionary<string, string> bellek = new Dictionary<string, string>();

    // Bir yazıyı seçili dile çevirir. Çeviri yoksa yazıyı olduğu gibi döndürür.
    public static string Cevir(string metin)
    {
        if (string.IsNullOrEmpty(metin)) return metin;

        string sonuc;
        if (bellek.TryGetValue(metin, out sonuc)) return sonuc;

        sonuc = Hesapla(metin);
        if (bellek.Count > 3000) bellek.Clear();   // Sayaç gibi sürekli değişen yazılar şişirmesin
        bellek[metin] = sonuc;
        return sonuc;
    }

    private static string Hesapla(string metin)
    {
        string t = TurkceDuzelt(metin);
        if (!Ingilizce) return t;

        // Renk/boyut etiketleri (<size=70%> gibi) olduğu gibi kalır, aralarındaki yazılar çevrilir
        string[] parcalar = etiketAyirici.Split(t);
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < parcalar.Length; i++)
        {
            string p = parcalar[i];
            if (p.Length > 1 && p[0] == '<' && p[p.Length - 1] == '>') sb.Append(p);
            else sb.Append(SatirlariCevir(p));
        }
        return tekilDeseni.Replace(sb.ToString(), m => "1 " + m.Groups[1].Value.Substring(0, m.Groups[1].Value.Length - 1));
    }

    private static string SatirlariCevir(string parca)
    {
        if (parca.IndexOf('\n') < 0) return SatirCevir(parca);

        string[] satirlar = parca.Split('\n');
        for (int i = 0; i < satirlar.Length; i++) satirlar[i] = SatirCevir(satirlar[i]);
        return string.Join("\n", satirlar);
    }

    // Satırın başındaki/sonundaki boşluklar korunur, ortası çevrilir
    private static string SatirCevir(string satir)
    {
        int bas = 0;
        while (bas < satir.Length && char.IsWhiteSpace(satir[bas])) bas++;
        int son = satir.Length;
        while (son > bas && char.IsWhiteSpace(satir[son - 1])) son--;
        if (bas >= son) return satir;

        string cekirdek = satir.Substring(bas, son - bas);
        return satir.Substring(0, bas) + CekirdekCevir(cekirdek) + satir.Substring(son);
    }

    private static string CekirdekCevir(string c)
    {
        EnsureHazir();

        // 1) Birebir aynı yazı
        string e;
        if (sozlukTablosu.TryGetValue(c, out e)) return e;

        // 2) Sayı içeren kalıplar ("Hamle: 5" -> "Hamle: {0}")
        MatchCollection sayilar = sayiDeseni.Matches(c);
        if (sayilar.Count > 0)
        {
            StringBuilder anahtar = new StringBuilder();
            List<string> degerler = new List<string>();
            int onceki = 0;
            for (int i = 0; i < sayilar.Count; i++)
            {
                Match m = sayilar[i];
                anahtar.Append(c, onceki, m.Index - onceki);
                anahtar.Append('{').Append(i).Append('}');
                degerler.Add(m.Value);
                onceki = m.Index + m.Length;
            }
            anahtar.Append(c, onceki, c.Length - onceki);

            if (sozlukTablosu.TryGetValue(anahtar.ToString(), out e)) return Doldur(e, degerler);
        }

        // 3) Ad içeren cümleler (kıyafet adı, konsept adı gibi)
        for (int i = 0; i < kurallar.Length; i++)
        {
            Match m = kurallar[i].desen.Match(c);
            if (!m.Success) continue;

            List<string> gruplar = new List<string>();
            for (int g = 1; g < m.Groups.Count; g++) gruplar.Add(CekirdekCevir(m.Groups[g].Value));
            return Doldur(kurallar[i].bicim, gruplar);
        }

        // 4) Altın / elmas miktarları ve kalan küçük parçalar
        string r = c;
        r = r.Replace("Etkinlik ödülü: ", "Event reward: ");
        r = r.Replace("Ödül alındı: ", "Reward claimed: ");
        r = r.Replace("Ödül: ", "Reward: ");
        r = r.Replace("(Teselli Ödülü)", "(Consolation Prize)");
        r = r.Replace(" kıyafet daha)", " more items)");
        r = altinDeseni.Replace(r, "$1 Gold");
        r = elmasDeseni.Replace(r, m2 => m2.Groups[1].Value + (m2.Groups[1].Value == "1" ? " Gem" : " Gems"));
        return r;
    }

    private static string Doldur(string sablon, List<string> degerler)
    {
        for (int i = 0; i < degerler.Count; i++) sablon = sablon.Replace("{" + i + "}", degerler[i]);
        return sablon;
    }

    // Türkçede düzeltilen yerler (her iki dilde de uygulanır): Lv. -> Sv., Shop -> Mağaza, İngilizce kıyafet adları
    private static string TurkceDuzelt(string t)
    {
        EnsureHazir();

        t = seviyeAcilirDeseni.Replace(t, "Sv. $1 gerekli");
        t = seviyeDeseni.Replace(t, "Sv. $1");
        for (int i = 0; i + 1 < turkceDuzeltme.Length; i += 2)
        {
            if (t.IndexOf(turkceDuzeltme[i], StringComparison.Ordinal) >= 0) t = t.Replace(turkceDuzeltme[i], turkceDuzeltme[i + 1]);
        }
        return t;
    }

    private static readonly Regex etiketAyirici = new Regex("(<[^>]*>)");
    private static readonly Regex sayiDeseni = new Regex(@"\d+");
    private static readonly Regex tekilDeseni = new Regex(@"\b1 (stars|outfits|wins|moves|races|seconds|items)\b");   // "1 stars" -> "1 star"
    private static readonly Regex altinDeseni = new Regex(@"(\d+) Altın");
    private static readonly Regex elmasDeseni = new Regex(@"(\d+) Elmas");
    private static readonly Regex seviyeAcilirDeseni = new Regex(@"\b[Ll][Vv]\.\s*(\d+)'(?:de|te|da|ta) açılır");
    private static readonly Regex seviyeDeseni = new Regex(@"\b[Ll][Vv]\.\s*(\d+)");

    private class Kural
    {
        public Regex desen;
        public string bicim;
        public Kural(string desen, string bicim)
        {
            this.desen = new Regex(desen);
            this.bicim = bicim;
        }
    }

    private static Dictionary<string, string> sozlukTablosu;

    private static void EnsureHazir()
    {
        if (sozlukTablosu != null) return;

        sozlukTablosu = new Dictionary<string, string>();
        for (int i = 0; i + 1 < sozluk.Length; i += 2) sozlukTablosu[sozluk[i]] = sozluk[i + 1];
    }

    // ----------------------------------------------------------------------------------------------
    // SÖZLÜK: "Türkçe", "English" çiftleri
    // ----------------------------------------------------------------------------------------------
    private static readonly string[] sozluk =
    {
        "ANA SAYFA", "HOME",
        "ALIŞVERİŞ", "SHOP",
        "GALERİ", "GALLERY",
        "PODYUM", "RUNWAY",
        "TASARIM", "DESIGN",
        "TASARLA", "DESIGN",
        "BOYA", "PAINT",
        "YARIŞ", "RACE",
        "GÖREV VE HEDİYE", "QUESTS & GIFTS",
        "KAPAT", "CLOSE",
        "Altın", "Gold",
        "Elmas", "Gems",
        "AL", "CLAIM",
        "ALINDI", "CLAIMED",
        "MAKSİMUM", "MAX",
        "HARİKA!", "GREAT!",
        "NASIL OYNANIR?", "HOW TO PLAY?",
        "AYARLAR", "SETTINGS",
        "SES", "SOUND",
        "MÜZİK", "MUSIC",
        "TIKLAMA SESİ", "CLICK SOUND",
        "AÇIK", "ON",
        "KAPALI", "OFF",
        "DİL", "LANGUAGE",
        "OYUNDAN ÇIK", "QUIT GAME",
        "ÇIKIŞ", "QUIT",
        "Oyundan çıkmak istiyor musun?", "Do you want to quit the game?",
        "İlerlemen kaydedilir.", "Your progress will be saved.",
        "EVET", "YES",
        "HAYIR", "NO",
        "İLERLEMEYİ SIFIRLA", "RESET PROGRESS",
        "EMİN MİSİN? TEKRAR DOKUN", "SURE? TAP AGAIN",
        "SIFIRLANDI", "RESET DONE",
        "Altın, elmas, seviye, kıyafetler ve galeri baştan başlar.", "Gold, gems, level, items and gallery start over.",
        "SES: AÇIK", "SOUND: ON",
        "SES: KAPALI", "SOUND: OFF",
        "Ana sayfadan Tasarıma Başla'ya dokun, mankene üst, alt, ayakkabı ve aksesuar giydir.", "Tap Start Designing on the home page and dress the mannequin with a top, bottom, shoes and an accessory.",
        "Kıyafetleri palet ve araçlarla boya. Konsepte uygun renkler daha çok oy getirir.", "Paint the items with the palette and tools. Colors that fit the concept earn more votes.",
        "Kombinini podyumda rakibinle yarıştır, oyları kazan ve altın, elmas, XP topla.", "Race your outfit against your rival on the runway, win the votes and collect gold, gems and XP.",
        "Altın ve elmasla yeni kıyafetler al. Seviye atladıkça yeni kıyafetler açılır.", "Buy new items with gold and gems. New items unlock in the shop as you level up.",
        "Günlük görevleri tamamla, her gün hediye kıyafetini al, etkinlikte kartları eşleştir.", "Complete daily quests, claim your gift item every day and match the cards in the event.",
        "PROFİL", "PROFILE",
        "SEVİYE {0}", "LEVEL {0}",
        "En yüksek seviyedesin", "You reached the top level",
        "ALTIN", "GOLD",
        "ELMAS", "GEMS",
        "KIYAFET", "ITEMS",
        "KOMBİN", "OUTFITS",
        "KAZANILAN YARIŞ", "RACES WON",
        "ETKİNLİK", "EVENT",
        "{0} / {1} yıldız", "{0} / {1} stars",
        "Çırak Tasarımcı", "Apprentice Designer",
        "Genç Stilist", "Young Stylist",
        "Moda Tasarımcısı", "Fashion Designer",
        "Podyum Yıldızı", "Runway Star",
        "Moda Ustası", "Fashion Master",
        "Stil Efsanesi", "Style Legend",
        "Sihirli Podyum Kraliçesi", "Queen of the Magic Runway",
        "Sv. {0}", "Lv. {0}",
        "Sv. {0} gerekli", "Lv. {0} required",
        "SEVİYE ATLADIN!", "LEVEL UP!",
        "Altınla satın alabilirsin!", "You can buy it with gold!",
        "BAŞLAMAK İÇİN DOKUN", "TAP TO START",
        "Yükleniyor...  %{0}", "Loading...  {0}%",
        "İpucu: Seviye atladıkça yeni kıyafetler açılır.", "Tip: New items unlock in the shop as you level up.",
        "İpucu: Her gün hediyeler kısmından bir kıyafet kazan.", "Tip: Win a free item from Gifts every day.",
        "İpucu: Konsepte uygun renkler podyumda daha çok oy getirir.", "Tip: Colors that fit the concept earn more votes on the runway.",
        "İpucu: Günlük görevleri tamamlayıp altın ve XP topla.", "Tip: Complete daily quests to collect gold and XP.",
        "İpucu: Beğendiğin kombinleri galeriye kaydet.", "Tip: Save the outfits you like to the gallery.",
        "GÜNLÜK GÖREVLER", "DAILY QUESTS",
        "{0} yarışa katıl", "Join {0} races",
        "{0} yarış kazan", "Win {0} race",
        "Bir kombini galeriye kaydet", "Save an outfit to the gallery",
        "Mağazadan kıyafet satın al", "Buy an item from the shop",
        "Tüm görevleri tamamla", "Complete all quests",
        "Yenilenmesine: {0}:{1}:{2}", "Resets in: {0}:{1}:{2}",
        "HEDİYELER", "GIFTS",
        "{0}. GÜN", "DAY {0}",
        "Yarın", "Tomorrow",
        "Şu an verilecek yeni kıyafet kalmadı", "No new items left to give right now",
        "Bugünkü hediyeni aldın. Yenisine: {0}:{1}:{2}", "You claimed today's gift. Next one in: {0}:{1}:{2}",
        "Her gün bir kıyafet kazan. Hediyeler altın ya da elmas vermez.", "Win an item every day. Gifts don't give gold or gems.",
        "ETKİNLİKLER", "EVENTS",
        "Moda Haftası: Kıyafet Eşleştirme", "Fashion Week: Outfit Match",
        "Bugünkü hakkın: {0} / {1}  ({2}. hak reklam izleyerek)", "Plays left today: {0} / {1}  (play {2} needs an ad)",
        "En iyi sonucun: {0} yıldız", "Your best: {0} stars",
        "En iyi sonucun: henüz yok", "Your best: none yet",
        "HAKLAR BİTTİ", "NO PLAYS LEFT",
        "REKLAM İZLE VE OYNA", "WATCH AD & PLAY",
        "OYNA", "PLAY",
        "TEKRAR OYNA", "PLAY AGAIN",
        "TEKRAR OYNA ({0} HAK)", "PLAY AGAIN ({0} LEFT)",
        "Etkinlik bitimine: {0} gün {1} saat", "Event ends in: {0} d {1} h",
        "Bugünkü haklar bitti", "No plays left today",
        "Reklam izlenmedi, hak harcanmadı", "Ad not watched, no play used",
        "{0} sn", "{0} s",
        "Kalan süre: {0} sn", "Time left: {0} s",
        "Ezberle! Kartlar kısa süre açık", "Memorize! Cards are open briefly",
        "Eşleştir!", "Match them!",
        "SÜRE DOLDU", "TIME'S UP",
        "{0} hamlede bitirdin.", "You finished in {0} moves.",
        "Hamle: {0}", "Moves: {0}",
        "Kartlar kısa süre açılıp kapanır. Aynı kıyafetleri eşleştir, sadece {0} saniyen var.", "Cards flip open briefly, then close. Match the identical items, you only have {0} seconds.",
        "Ne kadar az hamle yaparsan o kadar çok yıldız kazanırsın.", "The fewer moves you make, the more stars you earn.",
        "Kartlar kısa süre açılıp kapanır. Aynı kıyafetleri eşleştir, sadece {0} saniyen var. Ne kadar az hamle yaparsan o kadar çok yıldız kazanırsın.", "Cards flip open briefly, then close. Match the identical items, you only have {0} seconds. The fewer moves you make, the more stars you earn.",
        "{0} · REKLAM", "{0} · AD",
        "ÖDÜLLER", "REWARDS",
        "{0} yıldız ({1} hamle ve altı)", "{0} stars ({1} moves or fewer)",
        "{0} yıldız ({1} - {2} hamle)", "{0} stars ({1} - {2} moves)",
        "{0} yıldız ({1} hamle ve üstü)", "{0} stars ({1} moves or more)",
        "Süre biterse", "If time runs out",
        "ETKİNLİĞE DÖN", "BACK TO EVENT",
        "Reklam (örnek)", "Ad (sample)",
        "Gerçek oyunda burada reklam oynar. Reklam bitince oyun başlar.", "In the real game an ad plays here. The game starts when the ad ends.",
        "VAZGEÇ", "CANCEL",
        "HEPSİ", "ALL",
        "KAZANDIKLARIM", "WINS",
        "KAYBETTİKLERİM", "LOSSES",
        "FAVORİLER", "FAVORITES",
        "SİL", "DELETE",
        "GALERİM", "MY GALLERY",
        "Konsept", "Concept",
        "Konsept Adı", "Concept Name",
        "Kıyafet Adı", "Item Name",
        "Henüz galeriye kaydedilmiş bir kombinin yok.", "You have no outfits saved to the gallery yet.",
        "KAZANDIN", "YOU WON",
        "KAYBETTİN", "YOU LOST",
        "KAZANDIN!", "YOU WON!",
        "Kazanma Oranı: %{0}", "Win Rate: {0}%",
        "Kazanma Oranı %{0}", "Win Rate {0}%",
        "Tarih: {0}.{1}.{2} {3}:{4}", "Date: {0}.{1}.{2} {3}:{4}",
        "RESİM OLARAK KAYDET", "SAVE IMAGE",
        "FAVORİYE EKLE", "FAVORITE",
        "FAVORİDEN ÇIKAR", "UNFAVORITE",
        "EMİN MİSİN? TEKRAR BAS", "SURE? PRESS AGAIN",
        "Silmek için tekrar bas.", "Press again to delete.",
        "Favorilere eklendi.", "Added to favorites.",
        "Favorilerden çıkarıldı.", "Removed from favorites.",
        "Kombin silindi.", "Outfit deleted.",
        "Bu kombinde kaydedilecek resim yok.", "There is no image to save in this outfit.",
        "Resim kaydedildi: Resimler > Sihirli Podyum", "Image saved: Pictures > Sihirli Podyum",
        "Resim kaydedilemedi.", "Could not save the image.",
        "{0} kombin  •  {1} galibiyet  •  Rekor %{2}", "{0} outfits  •  {1} wins  •  Best {2}%",
        "Bu filtreye uyan kombin yok.", "No outfits match this filter.",
        "SONUÇ", "RESULT",
        "GALERİYE KAYDET", "SAVE TO GALLERY",
        "DEVAM ET", "CONTINUE",
        "KAYDEDİLDİ", "SAVED",
        "Önce Tasarım sayfasında bir kombin hazırla.", "First create an outfit on the Design page.",
        "Önce Tasarım'da kombin hazırla", "First create an outfit in Design",
        "Bu konsept tamamlandı", "This concept is complete",
        "Yeni konsepte geçmek için Devam Et'e bas.", "Press Continue to move to the next concept.",
        "Kombin Tamlığı", "Completeness",
        "Boyama Oranı", "Paint Coverage",
        "Konsept Renk Uyumu", "Concept Match",
        "Araç/Renk Çeşitliliği", "Tool/Color Variety",
        "ÜST", "TOPS",
        "ALT", "BOTTOMS",
        "AYAKKABI", "SHOES",
        "AKSESUAR", "ACCESSORY",
        "Üst", "Top",
        "Alt", "Bottom",
        "Ayakkabı", "Shoes",
        "Aksesuar", "Accessory",
        "Fırça Boyutu", "Brush Size",
        "Silgi Boyutu", "Eraser Size",
        "SAHİPSİN", "OWNED",
        "KİLİTLİ", "LOCKED",
        "SATIN AL", "BUY",
        "Bu kategoride henüz kıyafet yok.", "No items in this category yet.",
        "Katalog boş. Önce Sayfa_Design sahnesini Play'de bir kez çalıştır.", "The catalog is empty. Run the Sayfa_Design scene once in Play mode.",
        "Bu kıyafet için Sv. {0} gerekli.", "Level {0} is required for this item.",
        "Yeterli elmasın yok.", "Not enough gems.",
        "Yeterli altının yok.", "Not enough gold.",
        "Bu kıyafet kilitli. Mağazadan satın al.", "This item is locked. Buy it from the shop.",
        "Gece Yarısı Şıklığı", "Midnight Elegance",
        "Pastel Rüya", "Pastel Dream",
        "Altın Saat", "Golden Hour",
        "Neon Sokak", "Neon Street",
        "Gül Bahçesi", "Rose Garden",
        "Okyanus Esintisi", "Ocean Breeze",
        "Orman Masalı", "Forest Tale",
        "Gün Batımı", "Sunset",
        "Lavanta Sabahı", "Lavender Morning",
        "Kış Masalı", "Winter Tale",
        "Gökkuşağı Partisi", "Rainbow Party",
        "Mercan Resifi", "Coral Reef",
        "Sonbahar Yaprakları", "Autumn Leaves",
        "Kiraz Çiçeği", "Cherry Blossom",
        "Kısa Kollu Tişört", "Short Sleeve Tee",
        "V Yaka Tişört", "V-Neck Tee",
        "Düz Tişört", "Plain Tee",
        "Kolsuz Kısa Üst", "Sleeveless Crop Top",
        "Askılı Atlet", "Strappy Tank",
        "Kare Yaka Tişört", "Square Neck Tee",
        "Uzun Kollu Üst", "Long Sleeve Top",
        "Ribana Kare Yaka", "Ribbed Square Neck",
        "Dökümlü Askılı", "Draped Cami",
        "Boğazlı Kolsuz", "Sleeveless Turtleneck",
        "Peplum Üst", "Peplum Top",
        "Halter Bluz", "Halter Blouse",
        "Büzgülü Atlet", "Ruched Tank",
        "Fiyonklu Bluz", "Bow Blouse",
        "Kruvaze Bluz", "Wrap Blouse",
        "Balon Kollu Kısa Üst", "Balloon Sleeve Crop",
        "Kalp Yaka Balon Kısa Üst", "Sweetheart Balloon Crop",
        "Kelebek Kollu Kruvaze", "Butterfly Sleeve Wrap",
        "Korse Üst", "Corset Top",
        "Blazer Ceket", "Blazer Jacket",
        "Motorcu Ceket", "Biker Jacket",
        "Korse Elbise", "Corset Dress",
        "Mini Etek", "Mini Skirt",
        "Kalem Etek", "Pencil Skirt",
        "Şort", "Shorts",
        "Kot Şort", "Denim Shorts",
        "Tayt", "Leggings",
        "A Kesim Midi Etek", "A-Line Midi Skirt",
        "Plise Etek", "Pleated Skirt",
        "Kemerli Şort", "Belted Shorts",
        "Bol Paça Pantolon", "Wide-Leg Pants",
        "Kargo Pantolon", "Cargo Pants",
        "Katlı Etek", "Tiered Skirt",
        "Uzun Etek", "Long Skirt",
        "Palazzo Pantolon", "Palazzo Pants",
        "Babet", "Ballet Flats",
        "Sandalet", "Sandals",
        "Sivri Burun Babet", "Pointed Flats",
        "Kalın Tabanlı Ayakkabı", "Platform Shoes",
        "Bot", "Boots",
        "Bağcıklı Bot", "Lace-Up Boots",
        "Püsküllü Küpe", "Tassel Earrings",
        "Gerdanlık", "Choker",
        "Katlı Kolye", "Layered Necklace",
        "Yıldız Halka Küpe", "Star Hoop Earrings",
        "Manşet Bileklik", "Cuff Bracelet",
        "Taç", "Crown"
    };

    private static readonly Kural[] kurallar =
    {
        new Kural(@"^Hediye: (.+) açıldı$", "Gift: {0} unlocked"),
        new Kural(@"^(.+) satın alındı!$", "{0} purchased!"),
        new Kural(@"^Mağazada açıldı: (.+?) \(\+(\d+) kıyafet daha\)$", "Unlocked in shop: {0} (+{1} more)"),
        new Kural(@"^Mağazada açıldı: (.+)$", "Unlocked in shop: {0}"),
        new Kural(@"^Yeni kıyafet: (.+)$", "New item: {0}"),
        new Kural(@"^Halk Oylaması Sapması: (.+)$", "Crowd swing: {0}"),
        new Kural(@"^(Kombin Tamlığı|Boyama Oranı|Konsept Renk Uyumu|Araç/Renk Çeşitliliği) \(%(\d+)\):  Sen (\d+)  -  Rakip (\d+)$", "{0} ({1}%):  You {2}  -  Rival {3}"),
        new Kural(@"^(KAZANDIN!|KAYBETTİN)  Kazanma Oranı %(\d+)$", "{0}  Win Rate {1}%"),
        new Kural(@"^Podyumda yarışınca .?Galeriye Kaydet.? butonuna bas\.$", "After racing on the runway, press \"Save to Gallery\".")
    };

    private static readonly string[] turkceDuzeltme =
    {
        "Shop'tan", "Mağazadan",
        "Basic Tişört", "Düz Tişört",
        "Balon Kollu Crop", "Balon Kollu Kısa Üst",
        "Kalp Yaka Balon Crop", "Kalp Yaka Balon Kısa Üst",
        "Korse Top", "Korse Üst",
        "Biker Ceket", "Motorcu Ceket"
    };
}