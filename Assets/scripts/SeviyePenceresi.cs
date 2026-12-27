using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// "SEVİYE ATLADIN!" penceresi.
//
// XP çubuğu dolup seviye atlayınca (VeriYoneticisi.SeviyeAtladi) kendiliğinden açılır: yeni seviye,
// kazanılan altın (varsa elmas) ve mağazada satın alınabilir hale gelen TEK kıyafet (resmi ve adı) görünür. Hangi sayfada olursan ol çalışır.
// Sahneye eklemen gerekmez, oyun başlayınca kendi kendine kurulur (BildirimGosterici gibi).
//
// Arka arkaya birden fazla seviye atlanırsa (örneğin Lv.3 -> Lv.5) tek pencerede toplanır.
public class SeviyePenceresi : MonoBehaviour
{
    private const float ACILMA_SURESI = 0.25f;

    private VeriYoneticisi abone;
    private GameObject tuvalObje;
    private GameObject panelKok;
    private RectTransform pencere;
    private TextMeshProUGUI seviyeYazisi;
    private TextMeshProUGUI odulYazisi;
    private TextMeshProUGUI altinYazisi;
    private TextMeshProUGUI kiyafetYazisi;
    private Image odulKarti;
    private Image odulResmi;

    private int ilkSeviye;
    private int sonSeviye;
    private List<int> kazanilanKiyafetler = new List<int>();
    private int toplamAltin;
    private int toplamElmas;
    private float acilmaZamani = ACILMA_SURESI;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Baslat()
    {
        GameObject go = new GameObject("SeviyePenceresi");
        DontDestroyOnLoad(go);
        go.AddComponent<SeviyePenceresi>();
    }

    void Update()
    {
        if (abone == null && VeriYoneticisi.Instance != null)
        {
            abone = VeriYoneticisi.Instance;
            abone.SeviyeAtladi += Goster;
        }

        // Pencere açılırken küçükten büyüğe büyür
        if (panelKok != null && panelKok.activeSelf && acilmaZamani < ACILMA_SURESI)
        {
            acilmaZamani += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(acilmaZamani / ACILMA_SURESI);
            float olcek = 0.8f + 0.2f * (1f - (1f - t) * (1f - t));
            pencere.localScale = new Vector3(olcek, olcek, 1f);
        }
    }

    void OnDestroy()
    {
        if (abone != null) abone.SeviyeAtladi -= Goster;
    }

    private void Goster(int eskiSeviye, int yeniSeviye, List<int> kiyafetler, int altin, int elmas)
    {
        if (panelKok == null) Kur();
        if (panelKok == null) return;

        if (panelKok.activeSelf)
        {
            // Pencere zaten açık: yeni seviyeyi ve ödülü üstüne ekle
            sonSeviye = yeniSeviye;
            toplamAltin += altin;
            toplamElmas += elmas;
        }
        else
        {
            ilkSeviye = eskiSeviye;
            sonSeviye = yeniSeviye;
            kazanilanKiyafetler.Clear();
            toplamAltin = altin;
            toplamElmas = elmas;
            acilmaZamani = 0f;
            pencere.localScale = new Vector3(0.8f, 0.8f, 1f);
        }
        if (kiyafetler != null) kazanilanKiyafetler.AddRange(kiyafetler);

        YazilariGuncelle();
        panelKok.SetActive(true);
        panelKok.transform.SetAsLastSibling();
    }

    private void YazilariGuncelle()
    {
        seviyeYazisi.text = "Lv. " + sonSeviye;

        KiyafetKatalogu katalog = KiyafetKatalogu.Al();
        Sprite resim = null;
        string odul = "";

        if (kazanilanKiyafetler.Count > 0)
        {
            KiyafetKatalogu.Urun u = (katalog != null) ? katalog.IdIleBul(kazanilanKiyafetler[0]) : null;
            if (u != null) resim = u.sprite;

            odul = "Mağazada açıldı: " + ((u != null) ? KiyafetKatalogu.GorunenAd(u) : "Kıyafet");
            if (kazanilanKiyafetler.Count > 1) odul += " (+" + (kazanilanKiyafetler.Count - 1) + " kıyafet daha)";
        }
        odulYazisi.text = odul;

        string altin = "Ödül: " + toplamAltin + " Altın";
        if (toplamElmas > 0) altin += " + " + toplamElmas + " Elmas";
        altinYazisi.text = altin;

        odulKarti.gameObject.SetActive(resim != null);
        odulResmi.sprite = resim;

        int acilan = (katalog != null) ? katalog.SeviyedeAcilanSayisi(ilkSeviye, sonSeviye) : 0;
        if (acilan > 0) kiyafetYazisi.text = "Altınla satın alabilirsin!";
        else kiyafetYazisi.text = "";
    }

    private void Kapat()
    {
        if (panelKok != null) panelKok.SetActive(false);
    }

    private void Kur()
    {
        tuvalObje = new GameObject("SeviyeTuvali", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        tuvalObje.transform.SetParent(transform, false);

        Canvas tuval = tuvalObje.GetComponent<Canvas>();
        tuval.renderMode = RenderMode.ScreenSpaceOverlay;
        tuval.sortingOrder = 4000; // Bildirim yazılarının (5000) altında, oyunun üstünde

        CanvasScaler olcekleyici = tuvalObje.GetComponent<CanvasScaler>();
        olcekleyici.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        olcekleyici.referenceResolution = new Vector2(1920f, 1080f);
        olcekleyici.matchWidthOrHeight = 0.5f;

        PencereGorunumu g = ArayuzYapici.PencereYap(tuvalObje.transform, "SeviyePenceresi", "SEVİYE ATLADIN!", new Vector2(800f, 760f));
        panelKok = g.kok;
        pencere = g.pencere;
        g.kapat.onClick.AddListener(Kapat);

        ArayuzYapici.YildizSirasiYap(pencere, "Yildizlar", 3, new Vector2(0f, 225f), 52f);

        seviyeYazisi = ArayuzYapici.Yazi(pencere, "SeviyeYazisi", "Lv. 2", 100f, ArayuzYapici.AltinRengi, new Vector2(0f, 140f), new Vector2(600f, 110f), TextAlignmentOptions.Center);
        seviyeYazisi.fontStyle = FontStyles.Bold;

        // Ödül kıyafetinin çerçeveli kartı
        odulKarti = ArayuzYapici.Resim(pencere, "OdulKarti", "ui_kart_acik", new Color(0.62f, 0.35f, 0.45f, 1f), new Vector2(0f, -30f), new Vector2(190f, 190f), 22f);
        odulKarti.raycastTarget = false;
        odulResmi = ArayuzYapici.Resim(odulKarti.transform, "OdulKiyafeti", null, Color.white, Vector2.zero, new Vector2(140f, 140f), 0f);
        odulResmi.type = Image.Type.Simple;
        odulResmi.preserveAspect = true;
        odulResmi.raycastTarget = false;

        odulYazisi = ArayuzYapici.Yazi(pencere, "OdulYazisi", "", 32f, ArayuzYapici.Krem, new Vector2(0f, -155f), new Vector2(680f, 40f), TextAlignmentOptions.Center);
        altinYazisi = ArayuzYapici.Yazi(pencere, "AltinYazisi", "", 36f, ArayuzYapici.AltinRengi, new Vector2(0f, -197f), new Vector2(680f, 44f), TextAlignmentOptions.Center);
        altinYazisi.fontStyle = FontStyles.Bold;
        kiyafetYazisi = ArayuzYapici.Yazi(pencere, "KiyafetYazisi", "", 26f, ArayuzYapici.Krem, new Vector2(0f, -240f), new Vector2(680f, 36f), TextAlignmentOptions.Center);

        Button tamam = ArayuzYapici.Buton(pencere, "Btn_Tamam", "HARİKA!", false, new Vector2(0f, -305f), new Vector2(360f, 76f), 36f);
        tamam.onClick.AddListener(Kapat);

        panelKok.SetActive(false);
    }
}