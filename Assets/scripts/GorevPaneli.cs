using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

// Home ekranındaki "Günlük Görevler" penceresi.
//
// Sahneye kendin eklemene gerek yok: HomeYoneticisi oyun açılınca bunu kendisi oluşturur
// ve "Günlük Görevler" butonuna basınca pencere açılır.
//
// Pencerenin görünüşünü kendin yapmak istersen:
//   Sayfa_Home sahnesinde HomeYoneticisi bileşeninin ⋮ menüsünden "Görev Panelini Sahneye Ekle"yi seç.
//   Canvas altında GorevSistemi > GorevPaneli (kapalı) çıkar. Seçip Inspector'dan işaretini aç, düzenle,
//   işin bitince tekrar kapat. (Objelerin ADLARINI değiştirme: script onları adlarından bulur.)
//
// Objeler: GorevPaneli > Pencere > Baslik, YenilenmeYazisi, Btn_Kapat, Liste > GorevSatiri
//          GorevSatiri > GorevAdi, IlerlemeZemin > IlerlemeDolgu, IlerlemeYazisi, OdulYazisi, Btn_Al
//
// Görevlerin kendisi (adı, hedefi, ödülü) GorevKatalogu.cs dosyasındadır.
public class GorevPaneli : MonoBehaviour
{
    [Header("Senin tasarımın (boş bırakırsan hazır pencereyi kendisi yapar)")]
    public GameObject panelKok;       // Karartılmış arka plan + pencere (açılıp kapanan kısım)
    public RectTransform liste;       // Görev satırlarının dizildiği yer
    public GameObject satirSablonu;   // Örnek satır (oyunda gizlenir, kopyaları çıkar)

    private TMP_FontAsset font;
    private TextMeshProUGUI yenilenmeYazisi;
    private bool hazir = false;
    private bool abone = false;
    private float sayacZamani = 0f;

    // "Günlük Görevler" butonunun köşesindeki kırmızı sayı (ödül alınmayı bekleyen görev sayısı)
    private GameObject rozet;
    private TextMeshProUGUI rozetYazisi;

    private static Sprite daireSprite;

    private readonly Color altinRengi = new Color(1f, 0.86f, 0.5f, 1f);
    private readonly Color butonRengi = new Color(0.85f, 0.66f, 0.36f, 1f);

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
        if (panelKok == null || !panelKok.activeSelf) return;

        // Saniyede bir: geri sayımı güncelle, gece yarısı geçtiyse görevleri yenile
        sayacZamani += Time.unscaledDeltaTime;
        if (sayacZamani < 1f) return;
        sayacZamani = 0f;

        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v != null && v.GorevleriKontrolEt()) Yenile();
        YenilenmeYazisiniGuncelle();
    }

    // --- DIŞARIDAN KULLANIM ---

    // HomeYoneticisi: Canvas'ın altında GorevSistemi objesini yapıp bunu ekler
    public static GorevPaneli Olustur()
    {
        Canvas kok = KokCanvasBul();
        if (kok == null)
        {
            Debug.LogWarning("Görev paneli için Canvas bulunamadı.");
            return null;
        }

        GameObject go = new GameObject("GorevSistemi", typeof(RectTransform));
        go.transform.SetParent(kok.transform, false);
        Doldur(go.GetComponent<RectTransform>());
        return go.AddComponent<GorevPaneli>();
    }

    // HomeYoneticisi'nin "Görev Panelini Sahneye Ekle" menüsü bunu çağırır
    public static void SahneyeEkle()
    {
        GorevPaneli var = FindFirstObjectByType<GorevPaneli>(FindObjectsInactive.Include);
        if (var != null)
        {
            Debug.Log("Görev paneli zaten sahnede var (Canvas > GorevSistemi).");
            return;
        }

        GorevPaneli gp = Olustur();
        if (gp == null) return;

        gp.font = gp.FontBul();
        gp.panelKok = gp.ArayuzuKur();
        gp.panelKok.SetActive(false); // Düzenlemek için seçip Inspector'dan aç

#if UNITY_EDITOR
        UnityEditor.Undo.RegisterCreatedObjectUndo(gp.gameObject, "Gorev paneli ekle");
        UnityEditor.EditorUtility.SetDirty(gp);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gp.gameObject.scene);
#endif
        Debug.Log("Görev paneli sahneye eklendi: Canvas > GorevSistemi > GorevPaneli (kapalı). Düzenlemek için seçip Inspector'dan işaretini aç.");
    }

    public void Ac()
    {
        Hazirla();
        if (panelKok == null) return;

        transform.SetAsLastSibling();          // Her şeyin önünde görünsün
        panelKok.SetActive(true);
        panelKok.transform.SetAsLastSibling();

        sayacZamani = 0f;
        Yenile();
        YenilenmeYazisiniGuncelle();
    }

    public void Kapat()
    {
        if (panelKok != null) panelKok.SetActive(false);
        RozetiGuncelle();
    }

    // --- HAZIRLIK ---
    private void Hazirla()
    {
        if (hazir) return;
        hazir = true;

        font = FontBul();

        if (panelKok == null)
        {
            Transform t = Bul<Transform>(gameObject, "GorevPaneli");
            if (t != null) panelKok = t.gameObject;
        }
        if (panelKok == null) panelKok = ArayuzuKur();

        if (liste == null)
        {
            Transform t = Bul<Transform>(panelKok, "Liste");
            if (t != null) liste = t as RectTransform;
        }
        if (satirSablonu == null && liste != null)
        {
            Transform t = Bul<Transform>(liste.gameObject, "GorevSatiri");
            if (t != null) satirSablonu = t.gameObject;
        }
        if (satirSablonu != null) satirSablonu.SetActive(false);

        yenilenmeYazisi = Bul<TextMeshProUGUI>(panelKok, "YenilenmeYazisi");
        Baglan(Bul<Button>(panelKok, "Btn_Kapat"), Kapat);

        panelKok.SetActive(false);

        RozetiHazirla();
        if (VeriYoneticisi.Instance != null)
        {
            VeriYoneticisi.Instance.VeriDegisti += RozetiGuncelle;
            abone = true;
        }
        RozetiGuncelle();
    }

    // --- SATIRLAR ---
    private void Yenile()
    {
        if (liste == null || satirSablonu == null) return;

        for (int i = liste.childCount - 1; i >= 0; i--)
        {
            GameObject eski = liste.GetChild(i).gameObject;
            if (eski == satirSablonu) continue;

            eski.SetActive(false);
            Destroy(eski);
        }

        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v == null) return;
        v.GorevleriKontrolEt();

        for (int i = 0; i < GorevKatalogu.Liste.Length; i++)
        {
            GorevTanimi t = GorevKatalogu.Liste[i];
            GorevDurumu d = v.GorevDurumuBul(t.id);
            if (d == null) continue;

            GameObject satir = Instantiate(satirSablonu, liste, false);
            satir.name = "Gorev_" + t.id;
            satir.SetActive(true);
            SatirDoldur(satir, t, d);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(liste);
        RozetiGuncelle();
    }

    private void SatirDoldur(GameObject satir, GorevTanimi t, GorevDurumu d)
    {
        TextMeshProUGUI ad = Bul<TextMeshProUGUI>(satir, "GorevAdi");
        if (ad != null) ad.text = t.ad;

        TextMeshProUGUI ilerlemeYazisi = Bul<TextMeshProUGUI>(satir, "IlerlemeYazisi");
        if (ilerlemeYazisi != null) ilerlemeYazisi.text = d.ilerleme + " / " + t.hedef;

        TextMeshProUGUI odul = Bul<TextMeshProUGUI>(satir, "OdulYazisi");
        if (odul != null) odul.text = OdulMetni(t);

        float oran = Mathf.Clamp01(d.ilerleme / (float)Mathf.Max(1, t.hedef));
        Image dolgu = Bul<Image>(satir, "IlerlemeDolgu");
        if (dolgu != null)
        {
            if (dolgu.type == Image.Type.Filled)
            {
                dolgu.fillAmount = oran;
            }
            else
            {
                // Hazır pencerede dolgu, zeminin içini kaplayan bir kutudur; sağ kenarını oranla çekiyoruz
                RectTransform dr = dolgu.rectTransform;
                bool germe = Mathf.Approximately(dr.anchorMin.x, 0f) && Mathf.Approximately(dr.anchorMin.y, 0f)
                             && Mathf.Approximately(dr.anchorMax.y, 1f);
                if (germe)
                {
                    dr.anchorMax = new Vector2(oran, 1f);
                    dr.offsetMin = Vector2.zero;
                    dr.offsetMax = Vector2.zero;
                    dolgu.enabled = oran > 0f;
                }
            }
        }

        bool bitti = d.ilerleme >= t.hedef;
        Button al = Bul<Button>(satir, "Btn_Al");
        if (al != null)
        {
            al.interactable = bitti && !d.alindi;

            TextMeshProUGUI alYazisi = al.GetComponentInChildren<TextMeshProUGUI>(true);
            if (alYazisi != null) alYazisi.text = d.alindi ? "ALINDI" : "AL";

            string id = t.id;
            Baglan(al, () => OdulAl(id));
        }

        // Ödülü alınmış satır biraz soluk görünsün
        if (d.alindi)
        {
            CanvasGroup grup = satir.GetComponent<CanvasGroup>();
            if (grup == null) grup = satir.AddComponent<CanvasGroup>();
            grup.alpha = 0.6f;
        }
    }

    private string OdulMetni(GorevTanimi t)
    {
        string s = "";
        if (t.odulAltin > 0) s = t.odulAltin + " Altın";
        if (t.odulElmas > 0) s += (s.Length > 0 ? " + " : "") + t.odulElmas + " Elmas";
        return s;
    }

    private void OdulAl(string id)
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;
        GorevTanimi t = GorevKatalogu.Bul(id);
        if (v == null || t == null) return;

        if (v.GorevOdulAl(id))
        {
            v.BildirimGonder("Ödül alındı: " + OdulMetni(t) + ", +" + VeriYoneticisi.GorevOdulXp(t) + " XP");
            Yenile();
        }
    }

    private void YenilenmeYazisiniGuncelle()
    {
        if (yenilenmeYazisi == null) return;

        System.TimeSpan kalan = System.DateTime.Today.AddDays(1) - System.DateTime.Now;
        if (kalan.TotalSeconds < 0) kalan = System.TimeSpan.Zero;

        yenilenmeYazisi.text = "Yenilenmesine: " + string.Format("{0:00}:{1:00}:{2:00}", (int)kalan.TotalHours, kalan.Minutes, kalan.Seconds);
    }

    // --- KIRMIZI SAYI (ROZET) ---
    private void RozetiHazirla()
    {
        Button gorevButonu = null;
        Button[] tum = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < tum.Length; i++)
        {
            if (tum[i].gameObject.name == "Btn_Gorevler") { gorevButonu = tum[i]; break; }
        }
        if (gorevButonu == null) return;

        Transform var = Bul<Transform>(gorevButonu.gameObject, "Rozet_Gorev");
        rozet = (var != null) ? var.gameObject : RozetOlustur(gorevButonu.transform);
        rozetYazisi = Bul<TextMeshProUGUI>(rozet, "Sayi");
    }

    private GameObject RozetOlustur(Transform ebeveyn)
    {
        GameObject go = new GameObject("Rozet_Gorev", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(ebeveyn, false);

        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(1f, 1f);
        r.anchorMax = new Vector2(1f, 1f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(56f, 56f);
        r.anchoredPosition = new Vector2(-45f, -40f);

        Image im = go.GetComponent<Image>();
        im.sprite = DaireSprite();
        im.color = new Color(0.86f, 0.16f, 0.22f, 1f);
        im.raycastTarget = false;

        YaziOlustur(go.transform, "Sayi", "1", 32f, Color.white, Vector2.zero, new Vector2(56f, 56f), TextAlignmentOptions.Center);
        return go;
    }

    private void RozetiGuncelle()
    {
        if (rozet == null) return;

        VeriYoneticisi v = VeriYoneticisi.Instance;
        int sayi = (v != null) ? v.AlinabilirGorevSayisi() : 0;

        rozet.SetActive(sayi > 0);
        if (rozetYazisi != null) rozetYazisi.text = sayi.ToString();
    }

    private static Sprite DaireSprite()
    {
        if (daireSprite != null) return daireSprite;

        const int N = 64;
        Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color32[] pikseller = new Color32[N * N];
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                int icinde = 0;
                for (int sy = 0; sy < 3; sy++)
                {
                    for (int sx = 0; sx < 3; sx++)
                    {
                        Vector2 q = new Vector2(x + (sx + 0.5f) / 3f - N / 2f, y + (sy + 0.5f) / 3f - N / 2f);
                        if (q.sqrMagnitude <= 30f * 30f) icinde++;
                    }
                }
                pikseller[y * N + x] = new Color32(255, 255, 255, (byte)(255 * icinde / 9));
            }
        }

        tex.SetPixels32(pikseller);
        tex.Apply(false, false);
        daireSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        return daireSprite;
    }

    // --- HAZIR PENCERE ---
    // Süslü çerçeve, başlık levhası ve düğmeler Assets/Resources/UI_Hazir klasöründeki görsellerden gelir (ArayuzYapici.cs).
    private GameObject ArayuzuKur()
    {
        PencereGorunumu g = ArayuzYapici.PencereYap(transform, "GorevPaneli", "GÜNLÜK GÖREVLER", new Vector2(1100f, 780f));
        GameObject kok = g.kok;
        Transform pencere = g.pencere;

        yenilenmeYazisi = ArayuzYapici.Yazi(pencere, "YenilenmeYazisi", "", 28f, altinRengi, new Vector2(0f, 250f), new Vector2(700f, 40f), TextAlignmentOptions.Center);

        // Görev satırlarının dizildiği liste
        GameObject l = new GameObject("Liste", typeof(RectTransform), typeof(VerticalLayoutGroup));
        l.transform.SetParent(pencere, false);
        liste = l.GetComponent<RectTransform>();
        liste.anchorMin = new Vector2(0.5f, 1f);
        liste.anchorMax = new Vector2(0.5f, 1f);
        liste.pivot = new Vector2(0.5f, 1f);
        liste.anchoredPosition = new Vector2(0f, -162f);
        liste.sizeDelta = new Vector2(940f, 540f);

        VerticalLayoutGroup dikey = l.GetComponent<VerticalLayoutGroup>();
        dikey.spacing = 8f;
        dikey.childAlignment = TextAnchor.UpperCenter;
        dikey.childControlWidth = false;
        dikey.childControlHeight = false;
        dikey.childForceExpandWidth = false;
        dikey.childForceExpandHeight = false;

        // Örnek satır
        Image satirResmi = ArayuzYapici.Resim(l.transform, "GorevSatiri", "ui_satir", new Color(0.38f, 0.21f, 0.28f, 1f), Vector2.zero, new Vector2(940f, 100f), 24f);
        satirResmi.raycastTarget = false;
        Transform satir = satirResmi.transform;

        ArayuzYapici.Yazi(satir, "GorevAdi", "Görev adı", 30f, Color.white, new Vector2(-230f, 17f), new Vector2(420f, 38f), TextAlignmentOptions.Left);

        Image zemin = ArayuzYapici.Resim(satir, "IlerlemeZemin", null, new Color(0.14f, 0.06f, 0.09f, 1f), new Vector2(-230f, -20f), new Vector2(420f, 20f), 0f);
        zemin.raycastTarget = false;
        Image dolgu = ArayuzYapici.Resim(zemin.transform, "IlerlemeDolgu", null, altinRengi, Vector2.zero, Vector2.zero, 0f);
        dolgu.raycastTarget = false;
        ArayuzYapici.Doldur(dolgu.rectTransform);

        ArayuzYapici.Yazi(satir, "IlerlemeYazisi", "0 / 1", 26f, Color.white, new Vector2(42f, 0f), new Vector2(90f, 36f), TextAlignmentOptions.Center);
        ArayuzYapici.Yazi(satir, "OdulYazisi", "400 Altın", 26f, altinRengi, new Vector2(200f, 0f), new Vector2(220f, 72f), TextAlignmentOptions.Center);
        ArayuzYapici.Buton(satir, "Btn_Al", "AL", false, new Vector2(380f, 0f), new Vector2(130f, 58f), 28f);

        satirSablonu = satir.gameObject;
        return kok;
    }

    // --- YARDIMCILAR ---
    private static void Doldur(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }

    // Oyunun asıl Canvas'ı: OyunYoneticisi olan, yoksa CanvasScaler'ı olan, yoksa ilk ana Canvas
    private static Canvas KokCanvasBul()
    {
        Canvas[] hepsi = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        for (int i = 0; i < hepsi.Length; i++)
        {
            if (hepsi[i].isRootCanvas && hepsi[i].GetComponent<OyunYoneticisi>() != null) return hepsi[i];
        }
        for (int i = 0; i < hepsi.Length; i++)
        {
            if (hepsi[i].isRootCanvas && hepsi[i].GetComponent<CanvasScaler>() != null) return hepsi[i];
        }
        for (int i = 0; i < hepsi.Length; i++)
        {
            if (hepsi[i].isRootCanvas) return hepsi[i];
        }
        return null;
    }

    private T Bul<T>(GameObject kok, string ad) where T : Component
    {
        if (kok == null) return null;
        T[] liste2 = kok.GetComponentsInChildren<T>(true);
        for (int i = 0; i < liste2.Length; i++)
        {
            if (liste2[i].gameObject.name == ad) return liste2[i];
        }
        return null;
    }

    // Butonun Inspector'dan bağlanmış eski çağrılarını kapatır, bizimkini ekler
    private void Baglan(Button b, UnityAction aksiyon)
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

    private TextMeshProUGUI YaziOlustur(Transform ebeveyn, string ad, string metin, float boyut, Color renk, Vector2 konum, Vector2 olcu, TextAlignmentOptions hiza)
    {
        GameObject go = new GameObject(ad, typeof(RectTransform));
        go.transform.SetParent(ebeveyn, false);

        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = konum;
        r.sizeDelta = olcu;

        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = boyut;
        t.enableAutoSizing = true;           // Uzun yazı kutuya sığsın diye küçülür
        t.fontSizeMax = boyut;
        t.fontSizeMin = Mathf.Max(8f, boyut * 0.4f);
        t.alignment = hiza;
        t.color = renk;
        t.raycastTarget = false;
        t.text = metin;
        return t;
    }

    private Button ButonOlustur(Transform ebeveyn, string ad, string yazi, Vector2 konum, Vector2 olcu, float yaziBoyutu)
    {
        GameObject go = new GameObject(ad, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(ebeveyn, false);

        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = konum;
        r.sizeDelta = olcu;

        Image gorsel = go.GetComponent<Image>();
        gorsel.color = butonRengi;

        Button buton = go.GetComponent<Button>();
        buton.targetGraphic = gorsel;

        GameObject yaziObje = new GameObject("Yazi", typeof(RectTransform));
        yaziObje.transform.SetParent(go.transform, false);

        RectTransform yr = yaziObje.GetComponent<RectTransform>();
        yr.anchorMin = Vector2.zero;
        yr.anchorMax = Vector2.one;
        yr.offsetMin = new Vector2(8f, 4f);
        yr.offsetMax = new Vector2(-8f, -4f);

        TextMeshProUGUI etiket = yaziObje.AddComponent<TextMeshProUGUI>();
        if (font != null) etiket.font = font;
        etiket.fontSize = yaziBoyutu;
        etiket.enableAutoSizing = true;
        etiket.fontSizeMax = yaziBoyutu;
        etiket.fontSizeMin = Mathf.Max(8f, yaziBoyutu * 0.4f);
        etiket.alignment = TextAlignmentOptions.Center;
        etiket.color = new Color(0.25f, 0.1f, 0.12f, 1f);
        etiket.raycastTarget = false;
        etiket.text = yazi;

        return buton;
    }

    private TMP_FontAsset FontBul()
    {
        TextMeshProUGUI[] yazilar = FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < yazilar.Length; i++)
        {
            if (yazilar[i] != null && yazilar[i].font != null)
                return yazilar[i].font;
        }
        return TMP_Settings.defaultFontAsset;
    }
}