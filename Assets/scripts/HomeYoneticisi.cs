using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HomeYoneticisi : MonoBehaviour
{
    [Header("UI Metin Alanları")]
    public TextMeshProUGUI altinText;      // "12,500"
    public TextMeshProUGUI elmasText;      // "350"
    public TextMeshProUGUI konseptAdiText; // "Gece Yarısı Şıklığı"
    public TextMeshProUGUI seviyeText;     // "Lv. 12"

    [Header("XP çubuğu (Lv. yazısının altında kendiliğinden çıkar)")]
    public bool xpCubuguGoster = true;

    [Header("Konsept renk yuvarlakları (konsept yazısının altında)")]
    public bool konseptRenkleriniGoster = true;
    public float yuvarlakBoyutu = 44f;
    public float yuvarlakAraligi = 14f;
    [Tooltip("Yazı ile yuvarlaklar arasındaki boşluk")]
    public float yuvarlakDikeyBosluk = 8f;
    [Tooltip("Yuvarlakları elle kaydırmak için: X sağa, Y yukarı (eksi sayı = aşağı / sola)")]
    public Vector2 yuvarlakKaydirma = Vector2.zero;

    [Header("Bağlantılar")]
    public OyunYoneticisi oyunYoneticisi;   // Sayfa geçişleri için ana yöneticiye referans

    private bool abone = false;
    private GorevPaneli gorevPaneli;
    private HediyePaneli hediyePaneli;
    private EtkinlikPaneli etkinlikPaneli;
    private RectTransform renkSirasi;
    private Konsept gosterilenKonsept;

    void Start()
    {
        // Altın, elmas, seviye ve konsept artık VeriYoneticisi'nden okunur
        if (VeriYoneticisi.Instance != null)
        {
            VeriYoneticisi.Instance.VeriDegisti += HomeArayuzunuGuncelle;
            abone = true;
        }

        HomeArayuzunuGuncelle();
        if (xpCubuguGoster && seviyeText != null) XpCubugu.Olustur(seviyeText);
        GorevPaneliniHazirla();
        HediyePaneliniHazirla();
        EtkinlikPaneliniHazirla();
    }

    // Günlük görev penceresi: sahnede yoksa kendisi yapılır
    private void GorevPaneliniHazirla()
    {
        gorevPaneli = FindFirstObjectByType<GorevPaneli>(FindObjectsInactive.Include);
        if (gorevPaneli == null) gorevPaneli = GorevPaneli.Olustur();
    }

    // Hediyeler penceresi: sahnede yoksa kendisi yapılır
    private void HediyePaneliniHazirla()
    {
        hediyePaneli = FindFirstObjectByType<HediyePaneli>(FindObjectsInactive.Include);
        if (hediyePaneli == null) hediyePaneli = HediyePaneli.Olustur();
    }

    // Etkinlikler penceresi (kıyafet eşleştirme mini oyunu): sahnede yoksa kendisi yapılır
    private void EtkinlikPaneliniHazirla()
    {
        etkinlikPaneli = FindFirstObjectByType<EtkinlikPaneli>(FindObjectsInactive.Include);
        if (etkinlikPaneli == null) etkinlikPaneli = EtkinlikPaneli.Olustur();
    }

    // Kendi tasarımını yapmak için görev penceresini sahneye gerçek obje olarak ekler
    [ContextMenu("Görev Panelini Sahneye Ekle")]
    public void GorevPaneliniSahneyeEkle()
    {
        GorevPaneli.SahneyeEkle();
    }

    void OnDestroy()
    {
        if (abone && VeriYoneticisi.Instance != null)
            VeriYoneticisi.Instance.VeriDegisti -= HomeArayuzunuGuncelle;
    }

    // Arayüzdeki metinleri günceller
    public void HomeArayuzunuGuncelle()
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v == null) return;

        if (altinText != null) altinText.text = v.toplamAltin.ToString("N0");
        if (elmasText != null) elmasText.text = v.toplamElmas.ToString("N0");
        if (seviyeText != null) seviyeText.text = "Lv. " + v.oyuncuSeviye;

        Konsept k = v.AktifKonsept;
        if (konseptAdiText != null && k != null) konseptAdiText.text = k.ad;
        KonseptRenkleriniGoster(k);
    }

    // --- KONSEPT RENK YUVARLAKLARI ---
    // Konsept yazısının hemen altında, konseptin 3 rengini küçük yuvarlaklar olarak gösterir.
    private void KonseptRenkleriniGoster(Konsept k)
    {
        if (!konseptRenkleriniGoster || konseptAdiText == null || k == null || k.tonlar == null) return;

        Transform ust = konseptAdiText.rectTransform.parent;
        if (ust == null) return;

        if (renkSirasi == null)
        {
            Transform eski = ust.Find("KonseptRenkleri");
            if (eski != null) renkSirasi = eski as RectTransform;
        }
        if (renkSirasi == null)
        {
            GameObject go = new GameObject("KonseptRenkleri", typeof(RectTransform));
            go.transform.SetParent(ust, false);
            renkSirasi = go.GetComponent<RectTransform>();
            renkSirasi.anchorMin = new Vector2(0.5f, 0.5f);
            renkSirasi.anchorMax = new Vector2(0.5f, 0.5f);
            renkSirasi.pivot = new Vector2(0.5f, 1f);
            renkSirasi.SetSiblingIndex(konseptAdiText.rectTransform.GetSiblingIndex() + 1);   // Yazının üstünde çizilsin
        }

        // Aynı konsept zaten gösteriliyorsa yeniden çizme, sadece yerini düzelt
        if (gosterilenKonsept == k && renkSirasi.childCount > 0)
        {
            RenkSirasiniKonumla();
            return;
        }
        gosterilenKonsept = k;

        for (int i = renkSirasi.childCount - 1; i >= 0; i--)
            Destroy(renkSirasi.GetChild(i).gameObject);

        int sayi = k.tonlar.Length;
        float b = yuvarlakBoyutu;
        float toplam = sayi * b + Mathf.Max(0, sayi - 1) * yuvarlakAraligi;
        renkSirasi.sizeDelta = new Vector2(toplam, b);

        Sprite daire = ArayuzYapici.DaireSprite();
        for (int i = 0; i < sayi; i++)
        {
            float x = -toplam / 2f + b / 2f + i * (b + yuvarlakAraligi);
            YuvarlakYap(renkSirasi, "Halka" + i, daire, new Color(1f, 0.96f, 0.90f, 1f), new Vector2(x, 0f), b);

            // Podyum sayfasındaki palet kareleriyle aynı renk
            Color renk = Color.HSVToRGB(Mathf.Repeat(k.tonlar[i], 360f) / 360f, 0.62f, 0.85f);
            YuvarlakYap(renkSirasi, "Renk" + i, daire, renk, new Vector2(x, 0f), b - 8f);
        }

        RenkSirasiniKonumla();
        StartCoroutine(RenkSirasiniGeciktirilmisKonumla());
    }

    private static void YuvarlakYap(Transform ebeveyn, string ad, Sprite sprite, Color renk, Vector2 konum, float boyut)
    {
        GameObject go = new GameObject(ad, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(ebeveyn, false);

        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(boyut, boyut);
        r.anchoredPosition = konum;

        Image im = go.GetComponent<Image>();
        im.sprite = sprite;
        im.color = renk;
        im.raycastTarget = false;
    }

    // Yuvarlakları yazının GERÇEK alt kenarının altına koyar (yazı kutusu büyük olsa bile yazıya yapışık durur)
    private void RenkSirasiniKonumla()
    {
        if (renkSirasi == null || konseptAdiText == null) return;

        konseptAdiText.ForceMeshUpdate();
        Bounds sinir = konseptAdiText.textBounds;
        Vector3 altOrta = konseptAdiText.transform.TransformPoint(new Vector3(sinir.center.x, sinir.min.y, 0f));
        Vector3 yerel = renkSirasi.parent.InverseTransformPoint(altOrta);

        yerel.x += yuvarlakKaydirma.x;
        yerel.y += yuvarlakKaydirma.y - yuvarlakDikeyBosluk;
        yerel.z = 0f;
        renkSirasi.localPosition = yerel;
    }

    // Sayfa ilk çizildikten sonra yazı kutusu oturur; yuvarlakların yerini bir kez daha düzelt
    private IEnumerator RenkSirasiniGeciktirilmisKonumla()
    {
        yield return null;
        RenkSirasiniKonumla();
        yield return null;
        RenkSirasiniKonumla();
    }

    // --- BUTON İŞLEVLERİ ---

    // "TASARIMA BAŞLA" butonu
    public void ButonTasarimaBasla()
    {
        if (oyunYoneticisi != null)
        {
            oyunYoneticisi.SayfaDegistir(1); // 1 = Design sayfası
        }
    }

    // Sol menü: Günlük Görevler
    public void ButonGunlukGorevler()
    {
        if (gorevPaneli == null) GorevPaneliniHazirla();
        if (gorevPaneli != null) gorevPaneli.Ac();
    }

    // Sol menü: Etkinlikler
    public void ButonEtkinlikler()
    {
        if (etkinlikPaneli == null) EtkinlikPaneliniHazirla();
        if (etkinlikPaneli != null) etkinlikPaneli.Ac();
    }

    // Sol menü: Hediyeler (artık para vermez)
    public void ButonHediyeler()
    {
        if (hediyePaneli == null) HediyePaneliniHazirla();
        if (hediyePaneli != null) hediyePaneli.Ac();
    }

    // Altın/Elmas yanındaki (+) butonları
    public void ButonParaSatinAl()
    {
        if (oyunYoneticisi != null)
        {
            oyunYoneticisi.SayfaDegistir(2); // 2 = Shop sayfası
        }
    }

    // Profil kartına basıldığında çalışır
    public void ButonProfilDetayi()
    {
        Debug.Log("Profil detay penceresi açıldı (Moda İkonu / Lv. 12)");
        // İleride oyuncu rozetleri ve unvan popup'ı buraya eklenebilir
    }
}