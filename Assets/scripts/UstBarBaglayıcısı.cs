using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Her sahnedeki üst bara (UstBar prefab'ı) eklenir.
// 1) Altın / elmas / seviye yazılarını VeriYoneticisi'nden okuyup sahne değişince otomatik günceller.
// 2) Altın ve elmas (+) butonlarını kendisi Shop sahnesine bağlar.
// 3) Profil kartına basınca PROFİL penceresini açar ve kartın üstündeki "MODA İKONU" yazısını oyunun adı yapar.
// Inspector'daki kutular boş kalırsa, alt objeler arasında adından kendisi bulur.
public class UstBarBaglayici : MonoBehaviour
{
    [Header("Üst Bar Metinleri (boş bırakılırsa adından otomatik bulunur)")]
    public TextMeshProUGUI altinText;
    public TextMeshProUGUI elmasText;
    public TextMeshProUGUI seviyeText;

    [Header("Otomatik Bulma İçin Yazı Obje Adları")]
    public string altinObjeAdi = "para";
    public string elmasObjeAdi = "elmas";
    public string seviyeObjeAdi = "lvl. txt";

    [Header("XP çubuğu (profil kartında, Lv. yazısının altında)")]
    public bool xpCubuguGoster = true;

    [Header("Altın/Elmas (+) Butonları (boş bırakılırsa adından otomatik bulunur)")]
    public Button altinEkleButonu;
    public Button elmasEkleButonu;
    public string altinButonAdi = "Btn_AltinEkle";
    public string elmasButonAdi = "Btn_ElmasEkle";
    public string shopSahneAdi = "SayfaShop";

    [Header("Profil Kartı (boş bırakılırsa adından otomatik bulunur)")]
    public Button profilButonu;
    public string profilButonAdi = "Panel_Profil";
    public string profilYaziAdi = "moda ikonu txt";
    public string rozetObjeAdi = "Rozet ikonu";
    public string profilBaslik = "SİHİRLİ PODYUM";

    private bool abone = false;

    void Start()
    {
        OtomatikBul();
        ButonlariBagla();
        ProfilKartiniBagla();

        // XP çubuğu üst barın olduğu her sayfada görünsün (Home, Shop, Galeri, Podyum)
        if (xpCubuguGoster && seviyeText != null) XpCubugu.Olustur(seviyeText);

        // Abonelik Start'ta yapılır: tüm Awake'ler bitmiş olur, VeriYoneticisi.Instance hazırdır
        if (VeriYoneticisi.Instance != null)
        {
            VeriYoneticisi.Instance.VeriDegisti += Guncelle;
            abone = true;
        }
        else
        {
            Debug.LogWarning("UstBarBaglayici: VeriYoneticisi.Instance bulunamadı! Bu sahnede aktif bir VeriYoneticisi objesi olmalı.", this);
        }

        Guncelle();
    }

    void OnDestroy()
    {
        if (abone && VeriYoneticisi.Instance != null)
            VeriYoneticisi.Instance.VeriDegisti -= Guncelle;

        if (altinEkleButonu != null) altinEkleButonu.onClick.RemoveListener(ShopaGit);
        if (elmasEkleButonu != null) elmasEkleButonu.onClick.RemoveListener(ShopaGit);
        if (profilButonu != null) profilButonu.onClick.RemoveListener(ProfilAc);
    }

    private void OtomatikBul()
    {
        TextMeshProUGUI[] hepsi = GetComponentsInChildren<TextMeshProUGUI>(true);

        for (int i = 0; i < hepsi.Length; i++)
        {
            string ad = hepsi[i].gameObject.name;
            if (altinText == null && ad == altinObjeAdi) altinText = hepsi[i];
            else if (elmasText == null && ad == elmasObjeAdi) elmasText = hepsi[i];
            else if (seviyeText == null && ad == seviyeObjeAdi) seviyeText = hepsi[i];
        }

        if (altinText == null) Debug.LogWarning("UstBarBaglayici: Altın yazısı bulunamadı. Altin Text kutusunu doldur.", this);
        if (elmasText == null) Debug.LogWarning("UstBarBaglayici: Elmas yazısı bulunamadı. Elmas Text kutusunu doldur.", this);
        if (seviyeText == null) Debug.LogWarning("UstBarBaglayici: Seviye yazısı bulunamadı. Seviye Text kutusunu doldur.", this);
    }

    private void ButonlariBagla()
    {
        Button[] butonlar = GetComponentsInChildren<Button>(true);

        for (int i = 0; i < butonlar.Length; i++)
        {
            string ad = butonlar[i].gameObject.name;
            if (altinEkleButonu == null && ad == altinButonAdi) altinEkleButonu = butonlar[i];
            else if (elmasEkleButonu == null && ad == elmasButonAdi) elmasEkleButonu = butonlar[i];
        }

        ButonuBagla(altinEkleButonu, "Altın");
        ButonuBagla(elmasEkleButonu, "Elmas");
    }

    private void ButonuBagla(Button buton, string etiket)
    {
        if (buton == null)
        {
            Debug.LogWarning("UstBarBaglayici: " + etiket + " (+) butonu bulunamadı. Buton kutusunu doldur.", this);
            return;
        }

        // Sahnede ya da prefab'ta kalmış eski/bozuk On Click satırlarını çalışma anında kapat
        int eskiSayi = buton.onClick.GetPersistentEventCount();
        for (int i = 0; i < eskiSayi; i++)
            buton.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);

        buton.onClick.RemoveListener(ShopaGit);
        buton.onClick.AddListener(ShopaGit);
    }

    public void Guncelle()
    {
        VeriYoneticisi v = VeriYoneticisi.Instance;
        if (v == null) return;

        if (altinText != null) altinText.text = v.toplamAltin.ToString("N0");
        if (elmasText != null) elmasText.text = v.toplamElmas.ToString("N0");
        if (seviyeText != null) seviyeText.text = "Lv. " + v.oyuncuSeviye;
    }

    // --- PROFİL KARTI ---
    private void ProfilKartiniBagla()
    {
        if (profilButonu == null)
        {
            Button[] butonlar = GetComponentsInChildren<Button>(true);
            for (int i = 0; i < butonlar.Length; i++)
            {
                if (butonlar[i].gameObject.name == profilButonAdi)
                {
                    profilButonu = butonlar[i];
                    break;
                }
            }
        }

        if (profilButonu != null)
        {
            // Sahnede kalmış eski On Click satırlarını (konsola yazı basan) çalışma anında kapat
            int eskiSayi = profilButonu.onClick.GetPersistentEventCount();
            for (int i = 0; i < eskiSayi; i++)
                profilButonu.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);

            profilButonu.onClick.RemoveListener(ProfilAc);
            profilButonu.onClick.AddListener(ProfilAc);
        }
        else
        {
            Debug.LogWarning("UstBarBaglayici: Profil kartı butonu bulunamadı (adı '" + profilButonAdi + "' olmalı).", this);
        }

        // Kartın üstündeki "MODA İKONU" yazısı yerine oyunun adı
        TextMeshProUGUI[] yazilar = GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < yazilar.Length; i++)
        {
            if (yazilar[i].gameObject.name == profilYaziAdi)
            {
                ProfilBasliginiYaz(yazilar[i]);
                break;
            }
        }
    }

    private void ProfilBasliginiYaz(TextMeshProUGUI t)
    {
        // Eski yazıdaki alt satır boşlukları (yazıyı yukarı iten satırlar) aynen korunur
        string eski = t.text;
        int ilkSatir = eski.IndexOf('\n');
        string kuyruk = (ilkSatir >= 0) ? eski.Substring(ilkSatir) : "";

        t.enableAutoSizing = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;

        // Yeni yazı eskisinden uzun: kutuya sığacak kadar küçült
        float izinli = Mathf.Min(t.rectTransform.rect.width, 300f);
        Vector2 tercih = t.GetPreferredValues(profilBaslik);
        if (tercih.x > izinli && tercih.x > 1f)
            t.fontSize = t.fontSize * (izinli / tercih.x);

        t.text = profilBaslik + kuyruk;
    }

    // Profil kartına basılınca
    public void ProfilAc()
    {
        Sprite rozet = null;
        Image[] resimler = GetComponentsInChildren<Image>(true);
        for (int i = 0; i < resimler.Length; i++)
        {
            if (resimler[i].gameObject.name == rozetObjeAdi)
            {
                rozet = resimler[i].sprite;
                break;
            }
        }

        ProfilPaneli.Ac(rozet);
    }

    // Altın ve elmas (+) butonlarına kodla bağlanır
    public void ShopaGit()
    {
        // Zaten Shop'taysan sahneyi baştan yükleme
        if (SceneManager.GetActiveScene().name == shopSahneAdi) return;

        if (VeriYoneticisi.Instance != null) VeriYoneticisi.Instance.SahneYukle(shopSahneAdi);
        else SceneManager.LoadScene(shopSahneAdi);
    }
}