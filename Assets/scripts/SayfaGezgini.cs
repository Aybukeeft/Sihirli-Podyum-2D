using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

// Galeri ve Shop'ta kullanılan "◀  1 / 3  ▶" sayfa çubuğunun ortak yardımcısı.
// Bunu sahneye EKLEMEN GEREKMEZ: GaleriYoneticisi ve ShopYoneticisi kendisi kullanır.
// Sadece Assets/scripts klasöründe durması yeterli.
//
// Çubuğun objeleri (adlarını değiştirme): SayfaBari > OkSol, SayfaYazisi, OkSag
public class SayfaGezgini
{
    public const string BarAdi = "SayfaBari";
    public const string SolAdi = "OkSol";
    public const string SagAdi = "OkSag";
    public const string YaziAdi = "SayfaYazisi";

    public int sayfa = 0;       // Şu an açık sayfa (0'dan başlar)
    public int sayfaBoyu = 1;   // Bir sayfaya kaç kart sığıyor

    public GameObject kok;
    private Button sol;
    private Button sag;
    private TextMeshProUGUI yazi;

    private static Sprite[] okSprite = new Sprite[2];

    // --- ÇUBUĞU BAĞLA ---

    // Sahnede SayfaBari varsa oklara tıklamayı bağlar. Yoksa false döner.
    public bool Hazirla(GameObject ara, UnityAction solAksiyon, UnityAction sagAksiyon)
    {
        kok = null;
        sol = null;
        sag = null;
        yazi = null;

        Transform t = BulAd<Transform>(ara, BarAdi);
        if (t == null) return false;

        kok = t.gameObject;
        sol = BulAd<Button>(kok, SolAdi);
        sag = BulAd<Button>(kok, SagAdi);
        yazi = BulAd<TextMeshProUGUI>(kok, YaziAdi);

        Baglan(sol, solAksiyon);
        Baglan(sag, sagAksiyon);
        return true;
    }

    // Sahnede SayfaBari zaten var mı?
    public static bool BarVarMi(GameObject ara)
    {
        return BulAd<Transform>(ara, BarAdi) != null;
    }

    // yon: -1 önceki sayfa, +1 sonraki sayfa (sınırlar Guncelle'de düzeltilir)
    public void Degistir(int yon)
    {
        sayfa = Mathf.Max(0, sayfa + yon);
    }

    // Sayfa yazısını ve okların açık/kapalı durumunu ayarlar.
    // Dönen sayı: bu sayfada gösterilecek ilk kartın sırası.
    public int Guncelle(int kartSayisi)
    {
        int boy = Mathf.Max(1, sayfaBoyu);
        int toplam = Mathf.Max(1, Mathf.CeilToInt(kartSayisi / (float)boy));
        sayfa = Mathf.Clamp(sayfa, 0, toplam - 1);

        if (yazi != null) yazi.text = (sayfa + 1) + " / " + toplam;
        if (sol != null) sol.interactable = sayfa > 0;
        if (sag != null) sag.interactable = sayfa < toplam - 1;

        return sayfa * boy;
    }

    // --- KAÇ KART SIĞIYOR ---

    // Kaydırma alanına (viewport) kaç satır tam sığıyorsa o kadar satır * sütun sayısı
    public static int SayfaBoyuHesapla(RectTransform gorunum, GridLayoutGroup izgara)
    {
        if (izgara == null || gorunum == null) return 1000;
        if (izgara.constraint != GridLayoutGroup.Constraint.FixedColumnCount) return 1000;

        int kolon = Mathf.Max(1, izgara.constraintCount);
        float satirYuksekligi = izgara.cellSize.y + izgara.spacing.y;
        float alan = gorunum.rect.height;
        if (satirYuksekligi < 1f || alan < 50f) return kolon;

        int satir = Mathf.FloorToInt((alan - izgara.padding.top - izgara.padding.bottom + izgara.spacing.y + 2f) / satirYuksekligi);
        return kolon * Mathf.Max(1, satir);
    }

    // --- ÇUBUĞU OLUŞTUR ---

    // Kartların hemen altına, ortaya koyar. Sonra sahnede istediğin yere sürükleyebilirsin.
    public static GameObject BarOlustur(Transform ebeveyn, RectTransform gorunum, GridLayoutGroup izgara, TMP_FontAsset font, float okBoyu)
    {
        GameObject kok = new GameObject(BarAdi, typeof(RectTransform));
        kok.transform.SetParent(ebeveyn, false);

        RectTransform r = kok.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(okBoyu * 4.2f, okBoyu + 10f);
        r.anchoredPosition = (gorunum != null) ? BarKonumu(ebeveyn, gorunum, izgara, okBoyu) : new Vector2(0f, -330f);

        float arasi = okBoyu * 1.7f;
        OkOlustur(kok.transform, SolAdi, false, new Vector2(-arasi, 0f), okBoyu);
        YaziOlustur(kok.transform, YaziAdi, "1 / 1", okBoyu * 0.42f, font, new Vector2(okBoyu * 2.0f, okBoyu * 0.7f));
        OkOlustur(kok.transform, SagAdi, true, new Vector2(arasi, 0f), okBoyu);

        return kok;
    }

    // Kaydırma alanının alt-ortasında, kartların bittiği yerin biraz altı
    private static Vector2 BarKonumu(Transform ebeveyn, RectTransform gorunum, GridLayoutGroup izgara, float okBoyu)
    {
        float altSinir = gorunum.rect.yMin + okBoyu * 0.55f;
        float yerelY = altSinir;

        if (izgara != null && izgara.constraint == GridLayoutGroup.Constraint.FixedColumnCount)
        {
            int kolon = Mathf.Max(1, izgara.constraintCount);
            int satir = SayfaBoyuHesapla(gorunum, izgara) / kolon;
            float kartAlti = gorunum.rect.yMax - izgara.padding.top - satir * izgara.cellSize.y - (satir - 1) * izgara.spacing.y;
            yerelY = Mathf.Max(kartAlti - okBoyu * 0.6f, altSinir);
        }

        Vector3 dunya = gorunum.TransformPoint(new Vector3(gorunum.rect.center.x, yerelY, 0f));
        Vector3 yerel = ebeveyn.InverseTransformPoint(dunya);
        return new Vector2(yerel.x, yerel.y);
    }

    private static void OkOlustur(Transform ebeveyn, string ad, bool sagOk, Vector2 konum, float boy)
    {
        GameObject go = new GameObject(ad, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(ebeveyn, false);

        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = konum;
        r.sizeDelta = new Vector2(boy, boy);

        Image gorsel = go.GetComponent<Image>();
        gorsel.sprite = OkSprite(sagOk);
        gorsel.preserveAspect = true;
        gorsel.color = Color.white;

        go.GetComponent<Button>().targetGraphic = gorsel;
    }

    private static void YaziOlustur(Transform ebeveyn, string ad, string metin, float boyut, TMP_FontAsset font, Vector2 olcu)
    {
        GameObject go = new GameObject(ad, typeof(RectTransform));
        go.transform.SetParent(ebeveyn, false);

        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = Vector2.zero;
        r.sizeDelta = olcu;

        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = boyut;
        t.enableAutoSizing = true;
        t.fontSizeMax = boyut;
        t.fontSizeMin = Mathf.Max(8f, boyut * 0.4f);
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color(1f, 0.86f, 0.5f, 1f);
        t.raycastTarget = false;
        t.text = metin;
    }

    // --- OK RESİMLERİ ---

    // Önce senin hazırladığın ok resimlerini arar ("Gemini_Generated_Image (10)" dosyasının 2. ve 3. dilimi).
    // Bulamazsa kodla basit bir ok çizer.
    public static Sprite OkSprite(bool sagOk)
    {
#if UNITY_EDITOR
        Sprite senin = EditordenOkBul(sagOk);
        if (senin != null) return senin;
#endif
        return OkSpriteUret(sagOk);
    }

#if UNITY_EDITOR
    private static Sprite EditordenOkBul(bool sagOk)
    {
        string aranan = "Gemini_Generated_Image (10)_" + (sagOk ? "3" : "2");
        string[] kimlikler = UnityEditor.AssetDatabase.FindAssets("Gemini_Generated_Image t:Texture2D");
        for (int i = 0; i < kimlikler.Length; i++)
        {
            string yol = UnityEditor.AssetDatabase.GUIDToAssetPath(kimlikler[i]);
            if (!yol.EndsWith("(10).png")) continue;

            Object[] hepsi = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(yol);
            for (int j = 0; j < hepsi.Length; j++)
            {
                Sprite sp = hepsi[j] as Sprite;
                if (sp != null && sp.name == aranan) return sp;
            }
        }
        return null;
    }
#endif

    private static Sprite OkSpriteUret(bool sagOk)
    {
        int ix = sagOk ? 1 : 0;
        if (okSprite[ix] != null) return okSprite[ix];

        const int N = 96;
        Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        // Üçgenin (ok işaretinin) köşeleri. Sağ ok için aynalanır.
        Vector2[] ucgen = new Vector2[3];
        ucgen[0] = new Vector2(36f, 26f);
        ucgen[1] = new Vector2(36f, 70f);
        ucgen[2] = new Vector2(64f, 48f);
        if (!sagOk)
        {
            for (int i = 0; i < 3; i++) ucgen[i].x = N - ucgen[i].x;
        }

        Color32 altin = new Color32(217, 168, 92, 255);
        Color32 koyu = new Color32(64, 26, 33, 255);

        Color32[] pikseller = new Color32[N * N];
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                int daireIci = 0;
                int ucgenIci = 0;
                for (int sy = 0; sy < 3; sy++)
                {
                    for (int sx = 0; sx < 3; sx++)
                    {
                        Vector2 q = new Vector2(x + (sx + 0.5f) / 3f, y + (sy + 0.5f) / 3f);
                        if ((q - new Vector2(N / 2f, N / 2f)).sqrMagnitude <= 44f * 44f)
                        {
                            daireIci++;
                            if (NoktaIcinde(ucgen, q)) ucgenIci++;
                        }
                    }
                }

                if (daireIci == 0)
                {
                    pikseller[y * N + x] = new Color32(255, 255, 255, 0);
                    continue;
                }

                float k = ucgenIci / (float)daireIci;
                byte r = (byte)(altin.r + (koyu.r - altin.r) * k);
                byte g = (byte)(altin.g + (koyu.g - altin.g) * k);
                byte b = (byte)(altin.b + (koyu.b - altin.b) * k);
                byte a = (byte)(255 * daireIci / 9);
                pikseller[y * N + x] = new Color32(r, g, b, a);
            }
        }

        tex.SetPixels32(pikseller);
        tex.Apply(false, false);

        okSprite[ix] = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        return okSprite[ix];
    }

    private static bool NoktaIcinde(Vector2[] cokgen, Vector2 q)
    {
        bool icinde = false;
        for (int i = 0, j = cokgen.Length - 1; i < cokgen.Length; j = i++)
        {
            bool aralikta = (cokgen[i].y > q.y) != (cokgen[j].y > q.y);
            if (aralikta)
            {
                float kesisimX = (cokgen[j].x - cokgen[i].x) * (q.y - cokgen[i].y) / (cokgen[j].y - cokgen[i].y) + cokgen[i].x;
                if (q.x < kesisimX) icinde = !icinde;
            }
        }
        return icinde;
    }

    // --- YARDIMCILAR ---
    private static T BulAd<T>(GameObject kok, string ad) where T : Component
    {
        if (kok == null) return null;
        T[] liste = kok.GetComponentsInChildren<T>(true);
        for (int i = 0; i < liste.Length; i++)
        {
            if (liste[i].gameObject.name == ad) return liste[i];
        }
        return null;
    }

    // Butonun Inspector'dan bağlanmış eski çağrılarını kapatır, bizimkini ekler
    private static void Baglan(Button b, UnityAction aksiyon)
    {
        if (b == null) return;

        int adet = b.onClick.GetPersistentEventCount();
        for (int i = 0; i < adet; i++)
        {
            b.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
        }
        b.onClick.RemoveAllListeners();
        b.onClick.AddListener(aksiyon);
    }
}