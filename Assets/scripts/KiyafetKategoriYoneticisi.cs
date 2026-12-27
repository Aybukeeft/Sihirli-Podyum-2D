using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// KiyafetSecimPaneli objesinde durur.
// Sekme butonlarını (Üst, Alt, Ayakkabı, Aksesuar) ve Scroll_* panellerini adından bulup kendisi bağlar.
public class KiyafetKategoriYoneticisi : MonoBehaviour
{
    [Header("Sırayla: 0:Üst, 1:Alt, 2:Ayakkabı, 3:Takı (boş bırakılırsa adından otomatik bulunur)")]
    public GameObject[] kategoriPanelleri;

    [Header("Seçili Sekmeyi Vurgulamak İçin Buton Image'ları (otomatik bulunur)")]
    public Image[] sekmeButonlari;
    public Color aktifRenk = Color.white;
    public Color pasifRenk = new Color(0.8f, 0.8f, 0.8f, 0.7f);

    [Header("Otomatik Düzeltmeler")]
    public bool otomatikBagla = true;
    public bool panelleriAyniBoyutaGetir = true;   // Scroll_Ust'un boyutunu diğer 3 panele de uygular
    public string secimOnayButonuAdi = "SecimOnayButonu";

    void Start()
    {
        if (otomatikBagla) OtomatikBagla();
        KategoriSec(0); // Oyun açılınca ilk olarak ÜST sekmesi açık gelsin
    }

    public void KategoriSec(int indeks)
    {
        Debug.Log("Kategori seçildi: " + indeks);

        if (kategoriPanelleri == null) return;

        for (int i = 0; i < kategoriPanelleri.Length; i++)
        {
            if (kategoriPanelleri[i] != null)
                kategoriPanelleri[i].SetActive(i == indeks);

            if (sekmeButonlari != null && i < sekmeButonlari.Length && sekmeButonlari[i] != null)
                sekmeButonlari[i].color = (i == indeks) ? aktifRenk : pasifRenk;
        }
    }

    // --- OTOMATİK BAĞLAMA ---
    private void OtomatikBagla()
    {
        // 1) Paneller (Scroll_Ust, Scroll_Alt, Scroll_Ayakkabı, Scroll_Aksesuar)
        GameObject[] paneller = new GameObject[4];
        if (kategoriPanelleri != null)
        {
            for (int i = 0; i < 4 && i < kategoriPanelleri.Length; i++) paneller[i] = kategoriPanelleri[i];
        }

        ScrollRect[] scrollar = GetComponentsInChildren<ScrollRect>(true);
        for (int i = 0; i < scrollar.Length; i++)
        {
            int no = KategoriNo(scrollar[i].gameObject.name);
            if (no < 0) continue;

            paneller[no] = scrollar[i].gameObject;
            YanlisKategoriCagrilariniKapat(scrollar[i]);
        }
        kategoriPanelleri = paneller;

        for (int i = 0; i < 4; i++)
        {
            if (paneller[i] == null)
                Debug.LogWarning("KiyafetKategoriYoneticisi: " + i + ". kategorinin paneli bulunamadı (Scroll_Ust, Scroll_Alt, Scroll_Ayakkabı, Scroll_Aksesuar adlarını kontrol et).", this);
        }

        // 2) Panelleri aynı konum ve boyuta getir
        if (panelleriAyniBoyutaGetir && paneller[0] != null)
        {
            RectTransform kaynak = paneller[0].GetComponent<RectTransform>();
            for (int i = 1; i < 4; i++)
            {
                if (paneller[i] == null || kaynak == null) continue;

                RectTransform r = paneller[i].GetComponent<RectTransform>();
                if (r == null) continue;

                r.anchorMin = kaynak.anchorMin;
                r.anchorMax = kaynak.anchorMax;
                r.pivot = kaynak.pivot;
                r.anchoredPosition = kaynak.anchoredPosition;
                r.sizeDelta = kaynak.sizeDelta;
            }
        }

        // 3) Sekme butonları: bu objenin altında değil, TÜM SAHNEDE aranır
        Image[] sekmeler = new Image[4];
        int bulunanSekme = 0;

        Button[] butonlar = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < butonlar.Length; i++)
        {
            Button b = butonlar[i];
            int no = KategoriNo(b.gameObject.name);
            if (no < 0) continue;

            Transform ebeveyn = b.transform.parent;
            bool barinIcinde = ebeveyn != null && ebeveyn.name.ToLowerInvariant().Contains("kategori");
            if (!barinIcinde && !TamKategoriAdiMi(b.gameObject.name)) continue;
            if (sekmeler[no] != null) continue; // aynı kategoriden ikinci buton varsa atla

            ButonuBagla(b, no);
            sekmeler[no] = b.GetComponent<Image>();
            bulunanSekme++;

            // 4) Tıklama sırası: sekmeler panellerin ÜSTÜNDE olsun
            if (ebeveyn != null && ebeveyn != transform) ebeveyn.SetAsLastSibling();
            else b.transform.SetAsLastSibling();
        }

        if (bulunanSekme > 0) sekmeButonlari = sekmeler;

        if (bulunanSekme == 0)
        {
            string liste = "";
            for (int i = 0; i < butonlar.Length; i++)
            {
                string ustAd = (butonlar[i].transform.parent != null) ? butonlar[i].transform.parent.name : "-";
                liste += butonlar[i].gameObject.name + " (üst obje: " + ustAd + "), ";
            }
            Debug.LogWarning("KiyafetKategoriYoneticisi: Sekme butonu bulunamadı. Sahnedeki butonlar: " + liste, this);
        }
        else if (bulunanSekme < 4)
        {
            Debug.LogWarning("KiyafetKategoriYoneticisi: Sadece " + bulunanSekme + " sekme butonu bulundu (4 olmalı).", this);
        }
        else
        {
            Debug.Log("KiyafetKategoriYoneticisi: 4 sekme butonu ve " + paneller.Length + " panel bağlandı.");
        }

        // 5) Onay butonu da panellerin üstünde kalsın
        Transform[] hepsi = GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < hepsi.Length; i++)
        {
            if (hepsi[i].name == secimOnayButonuAdi && hepsi[i].parent == transform)
                hepsi[i].SetAsLastSibling();
        }
    }

    private void ButonuBagla(Button buton, int no)
    {
        // Sahnede kalmış eski/yanlış On Click satırlarını çalışma anında kapat
        int eskiSayi = buton.onClick.GetPersistentEventCount();
        for (int i = 0; i < eskiSayi; i++)
            buton.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);

        buton.onClick.AddListener(() => KategoriSec(no));
    }

    // Scroll panellerinin "On Value Changed" olayında yanlışlıkla bağlı kalan KategoriSec çağrılarını kapatır
    private void YanlisKategoriCagrilariniKapat(ScrollRect scroll)
    {
        int sayi = scroll.onValueChanged.GetPersistentEventCount();
        for (int i = 0; i < sayi; i++)
        {
            if (scroll.onValueChanged.GetPersistentMethodName(i) == "KategoriSec")
                scroll.onValueChanged.SetPersistentListenerState(i, UnityEventCallState.Off);
        }
    }

    // Obje adından kategori numarası bulur: 0 Üst, 1 Alt, 2 Ayakkabı, 3 Aksesuar
    private int KategoriNo(string ad)
    {
        string s = ad.ToLowerInvariant();

        if (s.Contains("ayakkab")) return 2;
        if (s.Contains("aksesuar") || s.Contains("taki") || s.Contains("takı")) return 3;
        if (s.Contains("üst") || s.Contains("ust")) return 0;
        if (s.Contains("alt")) return 1;
        return -1;
    }

    // Sekme butonu adı sadece kategori adından ibaret mi? (Üst, Alt, ayakkabı, aksesuar)
    private bool TamKategoriAdiMi(string ad)
    {
        string s = ad.Trim().ToLowerInvariant();
        return s == "üst" || s == "ust" || s == "alt"
            || s == "ayakkabı" || s == "ayakkabi"
            || s == "aksesuar" || s == "takı" || s == "taki";
    }
}