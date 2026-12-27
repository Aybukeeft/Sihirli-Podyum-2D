using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

// Deneyim (XP) çubuğu. Oyunun bütün sayfalarında görünür:
//  - Home, Shop, Galeri, Podyum: ortak üst barın profil kartında, "Lv." yazısının altındaki boşlukta.
//    (UstBarBaglayici ve HomeYoneticisi çubuğu oyun açılınca kendisi koyar.)
//  - Tasarım sayfası: üst bar olmadığı için sol üstte küçük bir "Lv. + XP" kartı çıkar.
//
// Çubuğun yerini kendi elinle ayarlamak istersen (kart olan sayfalarda):
//   1) İlgili sahneyi aç (Sayfa_Home, SayfaShop, Sayfa_Gallery, SayfaPodyum).
//   2) Üstteki menüden  Tools > Sihirli Podyum > XP Çubuğunu Sahneye Kur  de.
//   3) Hierarchy'de Panel_Profil > Arka kart > XpCubugu objesi çıkar. Seç, Scene'de sürükle / boyutunu değiştir.
// Sahnede hazır bir XpCubugu varsa oyun onu olduğu gibi kullanır (yerini değiştirmez).
public class XpCubugu : MonoBehaviour
{
    [SerializeField] private RectTransform dolgu;
    [SerializeField] private TextMeshProUGUI yazi;
    [SerializeField] private TextMeshProUGUI seviyeYazisi;   // İsteğe bağlı: doluysa "Lv. 12" yazısını da günceller
    private VeriYoneticisi abone;

    public static XpCubugu Olustur(TextMeshProUGUI seviyeYazisi)
    {
        if (seviyeYazisi == null) return null;

        // Sahnede elle kurulmuş çubuk varsa onu kullan, yenisini yapma
        XpCubugu mevcut = FindFirstObjectByType<XpCubugu>(FindObjectsInactive.Include);
        if (mevcut != null)
        {
            mevcut.Baglan();
            mevcut.Abone();
            mevcut.Guncelle();
            return mevcut;
        }

        GameObject go = new GameObject("XpCubugu", typeof(RectTransform), typeof(Image));
        RectTransform r = go.GetComponent<RectTransform>();

        Transform kart = KartBul(seviyeYazisi);
        if (kart != null)
        {
            // Kartın içinde, Lv. yazısının altındaki boşluğa oturur (kartın oranına göre, rozetin sağında)
            go.transform.SetParent(kart, false);
            r.anchorMin = new Vector2(0.47f, 0.07f);
            r.anchorMax = new Vector2(0.93f, 0.27f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }
        else
        {
            // Kart bulunamazsa eski yöntem: Lv. yazısının alt kenarına yapışır
            go.transform.SetParent(seviyeYazisi.transform, false);
            float yaziGenisligi = seviyeYazisi.rectTransform.rect.width;
            r.anchorMin = new Vector2(0f, 0f);
            r.anchorMax = new Vector2(1f, 0f);
            r.pivot = new Vector2(0.5f, 1f);
            r.anchoredPosition = new Vector2(0f, -4f);
            r.sizeDelta = new Vector2(yaziGenisligi < 170f ? 170f - yaziGenisligi : 0f, 24f);
        }

        return BarKur(go);
    }

    // Boş bir objeyi (Image'lı) XP çubuğuna çevirir: zemin, çerçeve, altın dolgu ve yazı
    private static XpCubugu BarKur(GameObject go)
    {
        Image zemin = go.GetComponent<Image>();
        zemin.color = new Color(0.14f, 0.06f, 0.09f, 0.95f);
        zemin.raycastTarget = false;

        // İnce altın çerçeve (krem kart üstünde çubuk net seçilsin)
        Outline cerceve = go.AddComponent<Outline>();
        cerceve.effectColor = new Color(0.85f, 0.62f, 0.40f, 0.95f);
        cerceve.effectDistance = new Vector2(1.5f, -1.5f);

        Image dolguResmi = ArayuzYapici.Resim(go.transform, "XpDolgu", null, ArayuzYapici.AltinRengi, Vector2.zero, Vector2.zero, 0f);
        dolguResmi.raycastTarget = false;
        ArayuzYapici.Doldur(dolguResmi.rectTransform);

        TextMeshProUGUI yazisi = ArayuzYapici.Yazi(go.transform, "XpYazisi", "", 18f, ArayuzYapici.Krem, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
        ArayuzYapici.Doldur(yazisi.rectTransform);
        yazisi.fontStyle = FontStyles.Bold;
        yazisi.color = Color.white;
        yazisi.outlineWidth = 0.3f;                          // Hem koyu hem altın zemin üstünde okunsun
        yazisi.outlineColor = new Color32(40, 14, 24, 255);

        XpCubugu c = go.AddComponent<XpCubugu>();
        c.dolgu = dolguResmi.rectTransform;
        c.yazi = yazisi;
        c.Abone();
        c.Guncelle();
        return c;
    }

    // Lv. yazısıyla aynı yerde duran "Arka kart" (krem plaka) objesini bulur
    private static Transform KartBul(TextMeshProUGUI seviyeYazisi)
    {
        Transform ust = seviyeYazisi.transform.parent;
        if (ust == null) return null;

        for (int i = 0; i < ust.childCount; i++)
        {
            Transform c = ust.GetChild(i);
            if (c.name.ToLowerInvariant().Contains("arka") && c.GetComponent<RectTransform>() != null)
                return c;
        }
        return null;
    }

    // Not: Tasarım sayfasında seviye çubuğu gösterilmez (boyama alanını kalabalıklaştırıyordu).

    // Sahneye kaydedilmiş çubukta dolgu ve yazı bağlantısı kopmuşsa adından bulur
    private void Baglan()
    {
        if (dolgu == null)
        {
            Transform t = transform.Find("XpDolgu");
            if (t != null) dolgu = t as RectTransform;
        }
        if (yazi == null)
        {
            Transform t = transform.Find("XpYazisi");
            if (t != null) yazi = t.GetComponent<TextMeshProUGUI>();
        }
    }

    void OnEnable()
    {
        Baglan();
        Abone();
        Guncelle();
    }

    void OnDisable()
    {
        if (abone != null) abone.VeriDegisti -= Guncelle;
        abone = null;
    }

    void Update()
    {
        // VeriYoneticisi sonradan hazır olursa bağlan
        if (abone == null && VeriYoneticisi.Instance != null)
        {
            Abone();
            Guncelle();
        }
    }

    private void Abone()
    {
        if (abone != null || VeriYoneticisi.Instance == null) return;
        abone = VeriYoneticisi.Instance;
        abone.VeriDegisti += Guncelle;
    }

    private void Guncelle()
    {
        if (dolgu == null || yazi == null) return;

        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v == null)
        {
            // Oyun çalışmıyorken (sahneye kurarken) çubuğun nasıl göründüğü anlaşılsın diye örnek değer
            if (!Application.isPlaying)
            {
                dolgu.anchorMax = new Vector2(0.6f, 1f);
                yazi.text = "600 / 1000 XP";
            }
            return;
        }

        dolgu.anchorMax = new Vector2(Mathf.Clamp01(v.SeviyeOrani()), 1f);
        yazi.text = v.EnYuksekSeviye ? "MAKSİMUM" : (v.Deneyim + " / " + v.SonrakiSeviyeXp + " XP");
        if (seviyeYazisi != null) seviyeYazisi.text = "Lv. " + v.oyuncuSeviye;
    }

#if UNITY_EDITOR
    // --- EDİTÖR KOMUTLARI (üst menüde: Tools > Sihirli Podyum) ---

    // Açık sahnedeki "Lv." yazısını bulur (Home'da HomeYoneticisi'nden, diğer sayfalarda üst bardan)
    private static TextMeshProUGUI SeviyeYazisiBul()
    {
        HomeYoneticisi h = FindFirstObjectByType<HomeYoneticisi>(FindObjectsInactive.Include);
        if (h != null && h.seviyeText != null) return h.seviyeText;

        TextMeshProUGUI[] hepsi = FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < hepsi.Length; i++)
        {
            if (hepsi[i].gameObject.name == "lvl. txt") return hepsi[i];
        }
        return null;
    }

    [MenuItem("Tools/Sihirli Podyum/XP Çubuğunu Sahneye Kur")]
    private static void SahneyeKur()
    {
        TextMeshProUGUI lv = SeviyeYazisiBul();
        if (lv == null)
        {
            EditorUtility.DisplayDialog("XP Çubuğu", "Bu sahnede profil kartı (Lv. yazısı) bulunamadı. Sayfa_Home, SayfaShop, Sayfa_Gallery veya SayfaPodyum sahnesini açıp tekrar dene. (Tasarım sayfasında çubuk, sol üstteki küçük kartta kendiliğinden çıkar.)", "Tamam");
            return;
        }

        XpCubugu hazir = FindFirstObjectByType<XpCubugu>(FindObjectsInactive.Include);
        if (hazir != null)
        {
            Selection.activeGameObject = hazir.gameObject;
            EditorGUIUtility.PingObject(hazir.gameObject);
            EditorUtility.DisplayDialog("XP Çubuğu", "XP çubuğu sahnede zaten var. Hierarchy'de seçili hale getirdim, yerini Scene'den değiştirebilirsin.", "Tamam");
            return;
        }

        XpCubugu c = Olustur(lv);
        if (c == null) return;

        Undo.RegisterCreatedObjectUndo(c.gameObject, "XP çubuğunu sahneye kur");
        EditorSceneManager.MarkSceneDirty(c.gameObject.scene);
        Selection.activeGameObject = c.gameObject;
        EditorGUIUtility.PingObject(c.gameObject);
        Debug.Log("XP çubuğu sahneye kuruldu. Hierarchy'de Panel_Profil > Arka kart > XpCubugu. Scene'de sürükleyip yerini ayarla, sonra Ctrl+S ile kaydet.");
    }

    [MenuItem("Tools/Sihirli Podyum/XP Çubuğunu Sahneden Sil")]
    private static void SahnedenSil()
    {
        XpCubugu[] hepsi = FindObjectsByType<XpCubugu>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < hepsi.Length; i++)
        {
            Undo.DestroyObjectImmediate(hepsi[i].gameObject);
        }
        if (hepsi.Length > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }
#endif
}