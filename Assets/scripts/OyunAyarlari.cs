using System.IO;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Ses ayarı (oyun kapanıp açılınca da hatırlanır) ve her sayfada kullanılan
// "Nasıl Oynanır?" ile "Ayarlar" pencereleri.
//
// Sahneye eklemen gerekmez. Açılış ekranı ve Profil paneli bunları kendisi kullanır.
public static class OyunAyarlari
{
    private const string SesAnahtari = "ses_acik";

    public static bool SesAcik
    {
        get { return PlayerPrefs.GetInt(SesAnahtari, 1) == 1; }
        set
        {
            PlayerPrefs.SetInt(SesAnahtari, value ? 1 : 0);
            PlayerPrefs.Save();
            Uygula();
        }
    }

    // Kapalıysa oyundaki tüm sesler susar (AudioListener sahne değişince de korunur)
    public static void Uygula()
    {
        AudioListener.volume = SesAcik ? 1f : 0f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Baslat()
    {
        Uygula();
    }

    // Kayıt dosyasını ve galeri resimlerini siler. Sadece açılış ekranında kullanılır
    // (o sırada VeriYoneticisi henüz yüklenmediği için dosyayı geri yazamaz).
    public static void IlerlemeyiSifirla()
    {
        // Oyun açıkken hafızadaki veri de sıfırlanmalı, yoksa çıkarken eski ilerleme geri yazılır
        if (VeriYoneticisi.Instance != null)
        {
            VeriYoneticisi.Instance.TumIlerlemeyiSifirla();
            return;
        }

        try
        {
            string kayit = Path.Combine(Application.persistentDataPath, "kayit.json");
            if (File.Exists(kayit)) File.Delete(kayit);

            string galeri = Path.Combine(Application.persistentDataPath, "galeri");
            if (Directory.Exists(galeri)) Directory.Delete(galeri, true);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("İlerleme sıfırlanamadı: " + e.Message);
        }
    }
}

public static class OyunPencereleri
{
    private static readonly string[] YardimBasliklari =
    {
        "TASARLA", "BOYA", "YARIŞ", "ALIŞVERİŞ", "GÖREV VE HEDİYE"
    };

    private static readonly string[] YardimYazilari =
    {
        "Ana sayfadan Tasarıma Başla'ya dokun, mankene üst, alt, ayakkabı ve aksesuar giydir.",
        "Kıyafetleri palet ve araçlarla boya. Konsepte uygun renkler daha çok oy getirir.",
        "Kombinini podyumda rakibinle yarıştır, oyları kazan ve altın, elmas, XP topla.",
        "Altın ve elmasla yeni kıyafetler al. Seviye atladıkça yeni kıyafetler açılır.",
        "Günlük görevleri tamamla, her gün hediye kıyafetini al, etkinlikte kartları eşleştir."
    };

    // "NASIL OYNANIR?" penceresi. Kapalı (SetActive(false)) olarak gelir; açmak için kok.SetActive(true).
    public static PencereGorunumu YardimYap(Transform ebeveyn)
    {
        PencereGorunumu g = ArayuzYapici.PencereYap(ebeveyn, "YardimPenceresi", "NASIL OYNANIR?", new Vector2(1100f, 780f));
        GameObject kok = g.kok;
        g.kapat.onClick.AddListener(() => kok.SetActive(false));

        for (int i = 0; i < YardimBasliklari.Length; i++)
        {
            float y = 188f - i * 118f;
            Image satir = ArayuzYapici.Resim(g.pencere, "Satir_" + (i + 1), "ui_satir", new Color(0.40f, 0.18f, 0.27f, 1f), new Vector2(0f, y), new Vector2(940f, 104f), 30f);
            satir.raycastTarget = false;

            TextMeshProUGUI baslik = ArayuzYapici.Yazi(satir.transform, "Baslik", (i + 1) + ". " + YardimBasliklari[i], 30f, ArayuzYapici.AltinRengi, new Vector2(0f, 24f), new Vector2(820f, 36f), TextAlignmentOptions.Left);
            baslik.fontStyle = FontStyles.Bold;

            ArayuzYapici.Yazi(satir.transform, "Aciklama", YardimYazilari[i], 25f, ArayuzYapici.Krem, new Vector2(0f, -20f), new Vector2(820f, 56f), TextAlignmentOptions.Left);
        }

        kok.SetActive(false);
        return g;
    }

    // Ayarlar penceresindeki bir "ETİKET  [AÇIK/KAPALI]" satırı
    private static void AcKapaSatiri(Transform pencere, string ad, string etiket, float etiketBoyu, float y, System.Func<bool> oku, System.Action<bool> yaz)
    {
        Image satir = ArayuzYapici.Resim(pencere, ad + "Satiri", "ui_satir", new Color(0.40f, 0.18f, 0.27f, 1f), new Vector2(0f, y), new Vector2(700f, 104f), 30f);
        satir.raycastTarget = false;
        TextMeshProUGUI yazi = ArayuzYapici.Yazi(satir.transform, "Etiket", etiket, etiketBoyu, ArayuzYapici.Krem, new Vector2(-135f, 0f), new Vector2(330f, 60f), TextAlignmentOptions.Left);
        yazi.fontStyle = FontStyles.Bold;

        Button dugme = ArayuzYapici.Buton(satir.transform, "Btn_" + ad, "", false, new Vector2(170f, 0f), new Vector2(280f, 76f), 32f);
        TextMeshProUGUI dugmeYazisi = dugme.GetComponentInChildren<TextMeshProUGUI>(true);
        dugmeYazisi.text = oku() ? "AÇIK" : "KAPALI";
        dugme.onClick.AddListener(() =>
        {
            yaz(!oku());
            dugmeYazisi.text = oku() ? "AÇIK" : "KAPALI";
        });
    }

    // "AYARLAR" penceresi: ses, müzik, tıklama sesi, dil ve istenirse ilerlemeyi sıfırlama. Kapalı olarak gelir.
    public static PencereGorunumu AyarlarYap(Transform ebeveyn, bool sifirlamaDugmesi)
    {
        float yukseklik = sifirlamaDugmesi ? 830f : 680f;
        PencereGorunumu g = ArayuzYapici.PencereYap(ebeveyn, "AyarPenceresi", "AYARLAR", new Vector2(860f, yukseklik));
        GameObject kok = g.kok;

        // Satırlar yukarıdan aşağı: SES, MÜZİK, TIKLAMA SESİ, DİL
        float ilkY = yukseklik / 2f - 180f;
        float adim = 116f;

        AcKapaSatiri(g.pencere, "Ses", "SES", 40f, ilkY, () => OyunAyarlari.SesAcik, (d) => OyunAyarlari.SesAcik = d);
        AcKapaSatiri(g.pencere, "Muzik", "MÜZİK", 40f, ilkY - adim, () => Ses.MuzikAcik, (d) => Ses.MuzikAcik = d);
        AcKapaSatiri(g.pencere, "Tiklama", "TIKLAMA SESİ", 36f, ilkY - 2f * adim, () => Ses.TiklamaAcik, (d) => Ses.TiklamaAcik = d);

        // Dil satırı (Türkçe / English). Seçim kaydedilir, yazılar anında değişir.
        float dilY = ilkY - 3f * adim;
        Image dilSatiri = ArayuzYapici.Resim(g.pencere, "DilSatiri", "ui_satir", new Color(0.40f, 0.18f, 0.27f, 1f), new Vector2(0f, dilY), new Vector2(700f, 104f), 30f);
        dilSatiri.raycastTarget = false;
        TextMeshProUGUI dilEtiketi = ArayuzYapici.Yazi(dilSatiri.transform, "Etiket", "DİL", 40f, ArayuzYapici.Krem, new Vector2(-135f, 0f), new Vector2(330f, 60f), TextAlignmentOptions.Left);
        dilEtiketi.fontStyle = FontStyles.Bold;

        Button dilDugmesi = ArayuzYapici.Buton(dilSatiri.transform, "Btn_Dil", "", false, new Vector2(170f, 0f), new Vector2(280f, 76f), 32f);
        TextMeshProUGUI dilYazisi = dilDugmesi.GetComponentInChildren<TextMeshProUGUI>(true);
        dilYazisi.text = Dil.AktifDilAdi;
        dilDugmesi.onClick.AddListener(() =>
        {
            Dil.Degistir(Dil.Ingilizce ? Dil.TURKCE : Dil.INGILIZCE);
            dilYazisi.text = Dil.AktifDilAdi;
        });

        float sonAlt = dilY - 52f;

        // İlerlemeyi sıfırla (iki kez dokunarak onaylanır)
        TextMeshProUGUI sifirlaYazisi = null;
        bool[] emin = new bool[1];
        float surumY = sonAlt - 50f;
        if (sifirlamaDugmesi)
        {
            float sifirlaY = sonAlt - 68f;
            Button sifirla = ArayuzYapici.Buton(g.pencere, "Btn_Sifirla", "İLERLEMEYİ SIFIRLA", true, new Vector2(0f, sifirlaY), new Vector2(620f, 88f), 32f);
            sifirlaYazisi = sifirla.GetComponentInChildren<TextMeshProUGUI>(true);
            TextMeshProUGUI sifirlaYazisiKopya = sifirlaYazisi;
            sifirla.onClick.AddListener(() =>
            {
                if (!emin[0])
                {
                    emin[0] = true;
                    sifirlaYazisiKopya.text = "EMİN MİSİN? TEKRAR DOKUN";
                }
                else
                {
                    emin[0] = false;
                    OyunAyarlari.IlerlemeyiSifirla();
                    sifirlaYazisiKopya.text = "SIFIRLANDI";
                }
            });

            ArayuzYapici.Yazi(g.pencere, "Not", "Altın, elmas, seviye, kıyafetler ve galeri baştan başlar.", 24f, ArayuzYapici.Krem, new Vector2(0f, sifirlaY - 70f), new Vector2(700f, 36f), TextAlignmentOptions.Center);
            surumY = sifirlaY - 130f;
        }

        ArayuzYapici.Yazi(g.pencere, "Surum", "Sihirli Podyum 2D", 24f, ArayuzYapici.AltinRengi, new Vector2(0f, surumY), new Vector2(500f, 34f), TextAlignmentOptions.Center);

        TextMeshProUGUI sifirlaYazisiSon = sifirlaYazisi;
        g.kapat.onClick.AddListener(() =>
        {
            emin[0] = false;
            if (sifirlaYazisiSon != null) sifirlaYazisiSon.text = "İLERLEMEYİ SIFIRLA";
            kok.SetActive(false);
        });

        kok.SetActive(false);
        return g;
    }
}