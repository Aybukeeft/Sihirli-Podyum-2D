using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

// Bir Scroll panelinin "Content" objesine eklenir.
// KATALOGDAN YÜKLE işaretliyse (varsayılan): butonlar Assets/Resources/KiyafetKatalogu dosyasındaki kıyafetlerden kurulur.
//   Yani oyuna kıyafet eklemek/çıkarmak için sahneye dokunmana gerek yok, katalog dosyasını düzenlemen yeter.
//   Aynı Content'e iki liste eklenmişse ikincisi kendiliğinden pas geçer.
// İşaretli değilse eskisi gibi: "Kiyafetler" listesine sürüklenen her görsel için hazır butonu kopyalar.
public class KiyafetListesiOlusturucu : MonoBehaviour
{
    [Header("Bu liste hangi kategori?  0:Üst  1:Alt  2:Ayakkabı  3:Aksesuar")]
    [Range(0, 3)] public int kategori = 0;

    [Header("Bağlantılar")]
    public OyunYoneticisi oyunYoneticisi;   // Canvas'taki OyunYoneticisi
    public Button butonSablonu;             // Kopyalanacak hazır kıyafet butonu (bu Content'in içine koy)
    public Transform hedefIcerik;           // Boş bırakılırsa bu obje (Content) kullanılır

    [Header("Katalogdan Yükle (önerilen)")]
    [Tooltip("İşaretliyse kıyafetler KiyafetKatalogu dosyasından gelir, aşağıdaki 'Kiyafetler' listesi kullanılmaz.")]
    public bool katalogdanYukle = true;

    [Header("Kıyafet Görselleri (sadece 'Katalogdan Yükle' kapalıysa kullanılır)")]
    public Sprite[] kiyafetler;

    [Header("Seçenekler")]
    public int idBaslangic = 0;             // Aynı Content'e 2. liste eklersen buraya 10, 3.'ye 20 yaz (ID'ler karışmasın)
    public bool sablonuGizle = true;        // Kopyalar oluşturulunca şablon butonu gizlenir
    public bool kilitleriKullan = false;    // İşaretliyse satın alınmamış kıyafetler kilitli görünür (Katalogdan Yükle açıkken hep açıktır)
    public Color kilitliRenk = new Color(0.45f, 0.45f, 0.45f, 1f);

    private bool olusturuldu = false;

    void Start()
    {
        Olustur();
    }

    private bool KilitAktif()
    {
        return kilitleriKullan || katalogdanYukle;
    }

    public void Olustur()
    {
        if (olusturuldu) return;
        olusturuldu = true;

        if (butonSablonu == null)
        {
            Debug.LogWarning("KiyafetListesiOlusturucu: Buton Sablonu boş! Bir kıyafet butonu kopyalayıp bu kutuya sürükle.", this);
            return;
        }
        if (oyunYoneticisi == null)
        {
            Debug.LogWarning("KiyafetListesiOlusturucu: Oyun Yoneticisi boş! Canvas objesini bu kutuya sürükle.", this);
            return;
        }

        Transform icerik = (hedefIcerik != null) ? hedefIcerik : transform;

        if (katalogdanYukle)
        {
            KatalogdanOlustur(icerik);
            return;
        }

        if (kiyafetler == null || kiyafetler.Length == 0) return;

        for (int i = 0; i < kiyafetler.Length; i++)
        {
            Sprite sprite = kiyafetler[i];
            if (sprite == null) continue;

            int id = (kategori + 1) * 100 + idBaslangic + (i + 1);
            KiyafetKatalogu.Kaydet(kategori, id, sprite); // Shop listesi için kaydeder (sadece editörde)
            ButonOlustur(icerik, sprite, id, "Kiyafet_" + kategori + "_" + (idBaslangic + i + 1));
        }

        if (sablonuGizle) butonSablonu.gameObject.SetActive(false);
    }

    private void KatalogdanOlustur(Transform icerik)
    {
        // Aynı Content'e daha önce başka bir liste bu kategoriyi yüklediyse tekrar yükleme
        string onEk = "Kiyafet_" + kategori + "_";
        for (int i = 0; i < icerik.childCount; i++)
        {
            Transform c = icerik.GetChild(i);
            if (c.name.StartsWith(onEk)) return;
        }

        KiyafetKatalogu katalog = KiyafetKatalogu.Al();
        if (katalog == null || katalog.urunler == null)
        {
            Debug.LogWarning("KiyafetListesiOlusturucu: KiyafetKatalogu bulunamadı (Assets/Resources/KiyafetKatalogu).", this);
            return;
        }

        List<KiyafetKatalogu.Urun> liste = new List<KiyafetKatalogu.Urun>();
        for (int i = 0; i < katalog.urunler.Count; i++)
        {
            KiyafetKatalogu.Urun u = katalog.urunler[i];
            if (u != null && u.kategori == kategori && u.sprite != null) liste.Add(u);
        }
        liste.Sort((a, b) => a.id.CompareTo(b.id));

        for (int i = 0; i < liste.Count; i++)
        {
            ButonOlustur(icerik, liste[i].sprite, liste[i].id, onEk + liste[i].id);
        }

        if (sablonuGizle) butonSablonu.gameObject.SetActive(false);
    }

    private void ButonOlustur(Transform icerik, Sprite sprite, int id, string ad)
    {
        GameObject kopya = Instantiate(butonSablonu.gameObject, icerik, false);
        kopya.name = ad;
        kopya.SetActive(true);

        Button buton = kopya.GetComponent<Button>();
        Image gorsel = (buton.targetGraphic as Image);
        if (gorsel == null) gorsel = kopya.GetComponent<Image>();

        if (gorsel != null)
        {
            gorsel.sprite = sprite;
            gorsel.preserveAspect = true;
        }

        // Şablondan gelen eski On Click satırlarını kapat, kendi bağlantımızı kur
        int eskiSayi = buton.onClick.GetPersistentEventCount();
        for (int k = 0; k < eskiSayi; k++)
            buton.onClick.SetPersistentListenerState(k, UnityEventCallState.Off);
        buton.onClick.RemoveAllListeners();

        Sprite secilecek = sprite;
        int secilecekId = id;
        buton.onClick.AddListener(() => Sec(secilecek, secilecekId));

        if (KilitAktif() && !AcikMi(id))
        {
            if (gorsel != null) gorsel.color = kilitliRenk;
            KilitDamgasi.Ekle(kopya.transform);   // Kilitli kıyafetin üstüne saydam kutulu kilit damgası
        }
    }

    private bool AcikMi(int id)
    {
        return VeriYoneticisi.Instance != null && VeriYoneticisi.Instance.KiyafetAcikMi(id);
    }

    private void Sec(Sprite sprite, int id)
    {
        if (KilitAktif() && !AcikMi(id))
        {
            if (VeriYoneticisi.Instance != null) VeriYoneticisi.Instance.BildirimGonder("Bu kıyafet kilitli. Shop'tan satın al.");
            return;
        }

        switch (kategori)
        {
            case 0: oyunYoneticisi.UstKiyafetSec(sprite); break;
            case 1: oyunYoneticisi.AltKiyafetSec(sprite); break;
            case 2: oyunYoneticisi.AyakkabiSec(sprite); break;
            case 3: oyunYoneticisi.AksesuarSec(sprite); break;
        }
    }
}


// Kilitli kıyafetlerin üstüne konan "kilit damgası": saydam koyu yuvarlak kutu + altın renkli kilit simgesi.
// Simge ve kutu koddan çizilir, ekstra resim dosyası gerekmez.
// Kullanım: KilitDamgasi.Ekle(hedefObje);  /  KilitDamgasi.Ekle(hedefObje, "Lv. 5");  /  KilitDamgasi.Kaldir(hedefObje);
public static class KilitDamgasi
{
    public const string Ad = "KilitDamgasi";

    private static Sprite kilitSprite;
    private static Sprite kutuSprite;

    // etiket boşsa sadece kilit görünür; doluysa kilidin altında küçük yazı çıkar (örn. "Lv. 5")
    public static void Ekle(Transform hedef, string etiket = "")
    {
        if (hedef == null) return;

        Transform eski = hedef.Find(Ad);
        if (eski != null) Object.Destroy(eski.gameObject);

        GameObject kok = new GameObject(Ad, typeof(RectTransform), typeof(Image));
        kok.transform.SetParent(hedef, false);

        RectTransform r = kok.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0.24f, 0.24f);
        r.anchorMax = new Vector2(0.76f, 0.76f);
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;

        Image kutu = kok.GetComponent<Image>();
        kutu.sprite = KutuSprite();
        kutu.type = Image.Type.Sliced;
        kutu.color = new Color(0.10f, 0.04f, 0.07f, 0.62f);
        kutu.raycastTarget = false;

        bool yaziVar = !string.IsNullOrEmpty(etiket);

        GameObject ikonObje = new GameObject("Kilit", typeof(RectTransform), typeof(Image));
        ikonObje.transform.SetParent(kok.transform, false);
        RectTransform ir = ikonObje.GetComponent<RectTransform>();
        ir.anchorMin = yaziVar ? new Vector2(0.15f, 0.34f) : new Vector2(0.15f, 0.12f);
        ir.anchorMax = yaziVar ? new Vector2(0.85f, 0.94f) : new Vector2(0.85f, 0.88f);
        ir.offsetMin = Vector2.zero;
        ir.offsetMax = Vector2.zero;

        Image ikon = ikonObje.GetComponent<Image>();
        ikon.sprite = KilitSprite();
        ikon.preserveAspect = true;
        ikon.color = new Color(1f, 0.86f, 0.5f, 1f);
        ikon.raycastTarget = false;

        if (yaziVar)
        {
            TextMeshProUGUI yazi = ArayuzYapici.Yazi(kok.transform, "Etiket", etiket, 26f, new Color(1f, 0.93f, 0.8f, 1f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            yazi.fontStyle = FontStyles.Bold;
            RectTransform yr = yazi.rectTransform;
            yr.anchorMin = new Vector2(0.04f, 0.03f);
            yr.anchorMax = new Vector2(0.96f, 0.34f);
            yr.offsetMin = Vector2.zero;
            yr.offsetMax = Vector2.zero;
        }
    }

    public static void Kaldir(Transform hedef)
    {
        if (hedef == null) return;
        Transform eski = hedef.Find(Ad);
        if (eski != null) Object.Destroy(eski.gameObject);
    }

    // Yuvarlak köşeli kutu (9 parçalı, her boyda köşeleri bozulmaz)
    private static Sprite KutuSprite()
    {
        if (kutuSprite != null) return kutuSprite;

        const int N = 48;
        const float R = 14f;
        Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color32[] px = new Color32[N * N];
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                int icinde = 0;
                for (int sy = 0; sy < 3; sy++)
                {
                    for (int sx = 0; sx < 3; sx++)
                    {
                        float fx = x + (sx + 0.5f) / 3f;
                        float fy = y + (sy + 0.5f) / 3f;
                        float cx = Mathf.Clamp(fx, R, N - R);
                        float cy = Mathf.Clamp(fy, R, N - R);
                        float dx = fx - cx, dy = fy - cy;
                        if (dx * dx + dy * dy <= R * R) icinde++;
                    }
                }
                px[y * N + x] = new Color32(255, 255, 255, (byte)(255 * icinde / 9));
            }
        }

        tex.SetPixels32(px);
        tex.Apply(false, false);
        kutuSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(R, R, R, R));
        return kutuSprite;
    }

    // Kilit simgesi (gövde + halka + anahtar deliği), beyaz çizilir, kullanılırken renklendirilir
    private static Sprite KilitSprite()
    {
        if (kilitSprite != null) return kilitSprite;

        const int N = 128;
        Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color32[] px = new Color32[N * N];
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                int icinde = 0;
                for (int sy = 0; sy < 3; sy++)
                {
                    for (int sx = 0; sx < 3; sx++)
                    {
                        float fx = x + (sx + 0.5f) / 3f;
                        float fy = y + (sy + 0.5f) / 3f;
                        if ((GovdeIcinde(fx, fy) || HalkaIcinde(fx, fy)) && !DelikIcinde(fx, fy)) icinde++;
                    }
                }
                px[y * N + x] = new Color32(255, 255, 255, (byte)(255 * icinde / 9));
            }
        }

        tex.SetPixels32(px);
        tex.Apply(false, false);
        kilitSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        return kilitSprite;
    }

    private static bool GovdeIcinde(float x, float y)
    {
        const float x0 = 22f, x1 = 106f, y0 = 19f, y1 = 77f, r = 10f;
        if (x < x0 || x > x1 || y < y0 || y > y1) return false;
        float cx = Mathf.Clamp(x, x0 + r, x1 - r);
        float cy = Mathf.Clamp(y, y0 + r, y1 - r);
        float dx = x - cx, dy = y - cy;
        return dx * dx + dy * dy <= r * r;
    }

    private static bool HalkaIcinde(float x, float y)
    {
        if (y < 77f) return y >= 70f && ((x >= 33f && x <= 45f) || (x >= 83f && x <= 95f));
        float dx = x - 64f, dy = y - 77f;
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        return d >= 19f && d <= 31f;
    }

    private static bool DelikIcinde(float x, float y)
    {
        float dx = x - 64f, dy = y - 54f;
        if (dx * dx + dy * dy <= 64f) return true;
        return x >= 60f && x <= 68f && y >= 30f && y <= 54f;
    }
}