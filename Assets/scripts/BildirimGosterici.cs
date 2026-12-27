using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Oyundaki kısa mesajları (VeriYoneticisi.BildirimGonder) ekranın altında gösterir.
// Sahneye eklemen gerekmez, oyun başlayınca kendi kendine çalışır.
public class BildirimGosterici : MonoBehaviour
{
    private VeriYoneticisi abone;
    private GameObject panel;
    private TextMeshProUGUI yazi;
    private CanvasGroup grup;
    private float kalanSure = 0f;

    private const float GOSTERIM_SURESI = 2.2f;
    private const float SOLMA_SURESI = 0.5f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Baslat()
    {
        GameObject go = new GameObject("BildirimGosterici");
        DontDestroyOnLoad(go);
        go.AddComponent<BildirimGosterici>();
    }

    void Update()
    {
        if (abone == null && VeriYoneticisi.Instance != null)
        {
            abone = VeriYoneticisi.Instance;
            abone.BildirimIstendi += Goster;
        }

        if (panel != null && panel.activeSelf)
        {
            kalanSure -= Time.unscaledDeltaTime;
            if (kalanSure <= 0f)
            {
                panel.SetActive(false);
            }
            else if (kalanSure < SOLMA_SURESI)
            {
                grup.alpha = kalanSure / SOLMA_SURESI;
            }
        }
    }

    void OnDestroy()
    {
        if (abone != null) abone.BildirimIstendi -= Goster;
    }

    private void Goster(string mesaj)
    {
        if (panel == null) Kur();
        if (panel == null) return;

        yazi.text = mesaj;
        grup.alpha = 1f;
        kalanSure = GOSTERIM_SURESI;
        panel.SetActive(true);
    }

    private void Kur()
    {
        GameObject tuvalObje = new GameObject("BildirimTuvali", typeof(Canvas), typeof(CanvasScaler));
        tuvalObje.transform.SetParent(transform, false);

        Canvas tuval = tuvalObje.GetComponent<Canvas>();
        tuval.renderMode = RenderMode.ScreenSpaceOverlay;
        tuval.sortingOrder = 5000;

        CanvasScaler olcekleyici = tuvalObje.GetComponent<CanvasScaler>();
        olcekleyici.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        olcekleyici.referenceResolution = new Vector2(1920f, 1080f);
        olcekleyici.matchWidthOrHeight = 0.5f;

        panel = new GameObject("Bildirim", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        panel.transform.SetParent(tuvalObje.transform, false);

        RectTransform pr = panel.GetComponent<RectTransform>();
        pr.anchorMin = new Vector2(0.5f, 0f);
        pr.anchorMax = new Vector2(0.5f, 0f);
        pr.pivot = new Vector2(0.5f, 0.5f);
        pr.anchoredPosition = new Vector2(0f, 190f);
        pr.sizeDelta = new Vector2(900f, 90f);

        Image arka = panel.GetComponent<Image>();
        arka.color = new Color(0.12f, 0.05f, 0.08f, 0.92f);
        arka.raycastTarget = false;

        grup = panel.GetComponent<CanvasGroup>();
        grup.blocksRaycasts = false;
        grup.interactable = false;

        GameObject yaziObje = new GameObject("Yazi", typeof(RectTransform));
        yaziObje.transform.SetParent(panel.transform, false);

        RectTransform yr = yaziObje.GetComponent<RectTransform>();
        yr.anchorMin = Vector2.zero;
        yr.anchorMax = Vector2.one;
        yr.offsetMin = new Vector2(20f, 5f);
        yr.offsetMax = new Vector2(-20f, -5f);

        yazi = yaziObje.AddComponent<TextMeshProUGUI>();
        yazi.font = FontBul();
        yazi.fontSize = 36f;
        yazi.alignment = TextAlignmentOptions.Center;
        yazi.color = new Color(1f, 0.9f, 0.65f, 1f);
        yazi.raycastTarget = false;

        panel.SetActive(false);
    }

    // Sahnedeki başka bir yazının fontunu kullan (Türkçe harfler düzgün çıksın)
    private TMP_FontAsset FontBul()
    {
        TextMeshProUGUI[] yazilar = FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < yazilar.Length; i++)
        {
            if (yazilar[i] != null && yazilar[i].font != null && !yazilar[i].transform.IsChildOf(transform))
                return yazilar[i].font;
        }
        return TMP_Settings.defaultFontAsset;
    }
}