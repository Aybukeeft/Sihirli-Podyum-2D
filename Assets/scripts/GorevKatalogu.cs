// Günlük görevlerin listesi. Görev eklemek, çıkarmak ya da ödülleri değiştirmek için
// sadece aşağıdaki "Liste" bölümünü düzenlemen yeterli.
//
// Alanlar: id (benzersiz kısa ad), ad (ekranda görünen yazı), tur (neye bakılacak),
//          hedef (kaç kez yapılmalı), odulAltin, odulElmas

public enum GorevTuru
{
    PodyumaCik,        // Yarış bitince sayılır (kazan ya da kaybet fark etmez)
    PodyumuKazan,      // Yarışı kazanınca sayılır
    GaleriyeKaydet,    // Podyumda "Galeriye Kaydet"e basınca sayılır
    KiyafetSatinAl,    // Mağazadan kıyafet alınca sayılır
    HepsiniTamamla     // Diğer görevlerin hepsi bitince kendiliğinden sayılır (bonus)
}

public class GorevTanimi
{
    public string id;
    public string ad;
    public GorevTuru tur;
    public int hedef;
    public int odulAltin;
    public int odulElmas;

    public GorevTanimi(string id, string ad, GorevTuru tur, int hedef, int odulAltin, int odulElmas)
    {
        this.id = id;
        this.ad = ad;
        this.tur = tur;
        this.hedef = hedef;
        this.odulAltin = odulAltin;
        this.odulElmas = odulElmas;
    }
}

public static class GorevKatalogu
{
    // BONUS görevin hedefi, bonus hariç görev sayısıyla aynı olmalı (şu an 4)
    public static readonly GorevTanimi[] Liste = new GorevTanimi[]
    {
        new GorevTanimi("yarisa_katil",  "2 yarışa katıl",              GorevTuru.PodyumaCik,     2, 60, 0),
        new GorevTanimi("yarisi_kazan",  "1 yarış kazan",               GorevTuru.PodyumuKazan,   1, 80, 1),
        new GorevTanimi("galeriye_kaydet", "Bir kombini galeriye kaydet", GorevTuru.GaleriyeKaydet, 1, 40, 0),
        new GorevTanimi("kiyafet_al",    "Mağazadan kıyafet satın al",  GorevTuru.KiyafetSatinAl, 1, 40, 0),
        new GorevTanimi("hepsini_bitir", "Tüm görevleri tamamla",       GorevTuru.HepsiniTamamla, 4, 0, 3)
    };

    public static GorevTanimi Bul(string id)
    {
        for (int i = 0; i < Liste.Length; i++)
        {
            if (Liste[i].id == id) return Liste[i];
        }
        return null;
    }

    // Bonus hariç görev sayısı
    public static int NormalGorevSayisi()
    {
        int sayi = 0;
        for (int i = 0; i < Liste.Length; i++)
        {
            if (Liste[i].tur != GorevTuru.HepsiniTamamla) sayi++;
        }
        return sayi;
    }
}