using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class OyunYoneticisi : MonoBehaviour
{
    // --- 1. KIYAFET VE MANKEN ALANLARI ---
    [Header("1. Kıyafet ve Manken Alanları")]
    public Image boyanacakKiyafetImage; // Üzerinde boyama yaptığımız tuval
    public Image mankenUstKiyafetImage; // Mankenin üst giysi katmanı
    public Image mankenAltKiyafetImage; // Mankenin alt giysi katmanı
    public Image mankenAyakkabiImage;   // Mankenin ayakkabı katmanı
    public Image mankenAksesuarImage;   // Mankenin aksesuar (takı) katmanı

    // --- 2. RENK PANELİ ELEMANLARI ---
    [Header("2. Renk Paneli (Sliderlar ve Önizleme)")]
    public Image renkOnizlemeKaresi;    // Seçilen rengi gösterir
    public Slider hueSlider;            // Renk tonu (H)
    public Slider satSlider;            // Renk doygunluğu/canlılığı (S)
    public Slider valSlider;            // Renk parlaklığı/açıklığı (V)

    // --- 3. BOYUT AYARLARI VE DAMGA ARACI ---
    [Header("3. Boyut Sliderları ve Damga")]
    public Slider fircaBoyutuSlider;    // Fırça kalınlık ayarı
    public Slider silgiBoyutuSlider;    // Silgi kalınlık ayarı
    public Sprite yildizDamgaSprite;    // Damga olarak basılacak şekil
    public RectTransform secimYuvarlagi;// Seçili aracın arkasına geçen halka

    // --- 3.5 BOYAMA KUTUSUNDA PARÇA BOYUTU ---
    [Header("3.5 Boyama Kutusu (parçanın oranı hiç bozulmaz, kutuya sığacak kadar büyür)")]
    [Tooltip("Parçanın boyama kutusunda alabileceği en büyük alan. (0,0) bırakırsan kutunun içine kendiliğinden sığar.")]
    public Vector2 enBuyukBoyamaAlani = Vector2.zero;
    [Tooltip("Otomatik sığdırmada kutunun sağ ve soluna bırakılan toplam boşluk")]
    public float yatayBosluk = 90f;
    [Tooltip("Otomatik sığdırmada kutunun üst ve altına bırakılan toplam boşluk")]
    public float dikeyBosluk = 40f;
    [Tooltip("Küçük parçalar (bileklik gibi) en fazla kaç kat büyütülsün")]
    public float enFazlaBuyutme = 3f;
    [Tooltip("Parça boyama kutusunda ne kadar büyük görünsün? 1 = kutuyu tam doldurur, 0.8 = %80. Küçültmek için bu sayıyı azalt.")]
    [Range(0.4f, 1f)]
    public float boyamaKutusuOlcegi = 0.8f;

    // --- 4. SAHNE İSİMLERİ ---
    [Header("4. Sahne İsimleri (Assets/Scenes ile birebir aynı olmalı)")]
    public string homeSahneAdi = "Sayfa_Home";
    public string designSahneAdi = "Sayfa_Design";
    public string shopSahneAdi = "SayfaShop";
    public string gallerySahneAdi = "Sayfa_Gallery";
    public string podyumSahneAdi = "SayfaPodyum";

    // --- ARKA PLAN ÇALIŞMA DEĞİŞKENLERİ ---
    private Sprite secilenOrijinalKiyafet;   // Seçilen orijinal temiz görsel
    private int secilenKategori = 0;        // Seçilen parça: 0:Üst, 1:Alt, 2:Ayakkabı, 3:Aksesuar
    private int kutudakiKategori = 0;        // Kutuda şu an duran parçanın kategorisi

    private Texture2D cizimDokusu;      // Orijinali bozmamak için RAM'de açılan dinamik çizim kopyası
    private Color[] orijinalPikseller;  // Kalıp hafızası (kontür koruma ve silgi için)
    private Color seciliRenk = Color.red;

    private int aktifArac = 0;          // 0: Kalem, 1: Sprey, 2: Damga, 3: Silgi
    private Vector2Int? oncekiPikselKonumu = null; // Lerp ile kesintisiz çizgi çekmek için önceki kare

    // --- GERİ / İLERİ AL (UNDO / REDO) HAFIZASI ---
    private List<Color[]> gecmisAdimlar = new List<Color[]>(); // Geçmiş piksel adımları listesi
    private int gecmisIndeks = -1;                             // Bulunulan adım
    private const int MAKSIMUM_ADIM = 15;                      // RAM şişmesini önleyen 15 adım sınırı
    private bool cizimYapildiMi = false;                       // Çizim yapıldığında adım kaydetme bayrağı

    void Start()
    {
        MankenKatmanlariniHazirla();
        SecimOnayButonunuGizle();

        if (fircaBoyutuSlider != null)
        {
            fircaBoyutuSlider.minValue = 1f;
            if (fircaBoyutuSlider.value > 5f) fircaBoyutuSlider.value = 3f;
        }
        if (silgiBoyutuSlider != null)
        {
            silgiBoyutuSlider.minValue = 1f;
            if (silgiBoyutuSlider.value > 10f) silgiBoyutuSlider.value = 5f;
        }

        RenkGuncelle();
    }

    void Update()
    {
        if (boyanacakKiyafetImage != null && boyanacakKiyafetImage.gameObject.activeSelf && cizimDokusu != null)
        {
            if (aktifArac != 2)
            {
                if (Input.GetMouseButton(0))
                {
                    FareIleCizimYap();
                }
                else
                {
                    oncekiPikselKonumu = null;

                    if (cizimYapildiMi)
                    {
                        AdimKaydet();
                        cizimYapildiMi = false;
                    }
                }
            }
            else if (aktifArac == 2 && Input.GetMouseButtonDown(0))
            {
                oncekiPikselKonumu = null;
                FareIleCizimYap();
                AdimKaydet();
            }
        }
    }

    // --- ADIM KAYDETME ---
    private void AdimKaydet()
    {
        if (cizimDokusu == null) return;

        if (gecmisIndeks < gecmisAdimlar.Count - 1)
        {
            gecmisAdimlar.RemoveRange(gecmisIndeks + 1, gecmisAdimlar.Count - (gecmisIndeks + 1));
        }

        Color[] anlikPikseller = (Color[])cizimDokusu.GetPixels().Clone();
        gecmisAdimlar.Add(anlikPikseller);

        if (gecmisAdimlar.Count > MAKSIMUM_ADIM)
        {
            gecmisAdimlar.RemoveAt(0);
        }

        gecmisIndeks = gecmisAdimlar.Count - 1;
        Debug.Log("Adım kaydedildi. Toplam Adım: " + gecmisAdimlar.Count + " - Güncel İndeks: " + gecmisIndeks);
    }

    public void GeriAl()
    {
        if (cizimDokusu != null && gecmisIndeks > 0)
        {
            gecmisIndeks--;
            cizimDokusu.SetPixels(gecmisAdimlar[gecmisIndeks]);
            cizimDokusu.Apply();
            Debug.Log("Geri alındı. Kalan İndeks: " + gecmisIndeks);
        }
        else
        {
            Debug.LogWarning("Daha fazla geri alınamaz!");
        }
    }

    public void IleriAl()
    {
        if (cizimDokusu != null && gecmisIndeks < gecmisAdimlar.Count - 1)
        {
            gecmisIndeks++;
            cizimDokusu.SetPixels(gecmisAdimlar[gecmisIndeks]);
            cizimDokusu.Apply();
            Debug.Log("İleri alındı. Yeni İndeks: " + gecmisIndeks);
        }
        else
        {
            Debug.LogWarning("Daha fazla ileri alınamaz!");
        }
    }

    public void RenkPaneliniAcKapat(GameObject renkPaneliObjesi)
    {
        renkPaneliObjesi.SetActive(!renkPaneliObjesi.activeSelf);
    }

    public void YuvarlagiTasi(RectTransform tiklananButon)
    {
        if (secimYuvarlagi != null)
        {
            secimYuvarlagi.position = tiklananButon.position;
        }
    }

    public void RenkGuncelle()
    {
        if (hueSlider != null && satSlider != null && valSlider != null)
        {
            float s = satSlider.value == 0 ? 1f : satSlider.value;
            float v = valSlider.value == 0 ? 1f : valSlider.value;

            seciliRenk = Color.HSVToRGB(hueSlider.value, s, v);
            if (renkOnizlemeKaresi != null)
                renkOnizlemeKaresi.color = seciliRenk;
        }
    }

    public void AracSec(int aracNo)
    {
        aktifArac = aracNo;
        if (VeriYoneticisi.Instance != null) VeriYoneticisi.Instance.AracKullanildi(aracNo);
        oncekiPikselKonumu = null;
    }

    public void UstKiyafetSec(Sprite kiyafet)
    {
        secilenOrijinalKiyafet = kiyafet;
        secilenKategori = 0;
        KiyafetiBoyamaKutusunaGonder();   // "Kıyafet Seç" butonuna gerek kalmadı: seçince direkt boyama kutusuna iner
    }

    public void AltKiyafetSec(Sprite kiyafet)
    {
        secilenOrijinalKiyafet = kiyafet;
        secilenKategori = 1;
        KiyafetiBoyamaKutusunaGonder();   // "Kıyafet Seç" butonuna gerek kalmadı: seçince direkt boyama kutusuna iner
    }

    public void AyakkabiSec(Sprite kiyafet)
    {
        secilenOrijinalKiyafet = kiyafet;
        secilenKategori = 2;
        KiyafetiBoyamaKutusunaGonder();   // "Kıyafet Seç" butonuna gerek kalmadı: seçince direkt boyama kutusuna iner
    }

    public void AksesuarSec(Sprite kiyafet)
    {
        secilenOrijinalKiyafet = kiyafet;
        secilenKategori = 3;
        KiyafetiBoyamaKutusunaGonder();   // "Kıyafet Seç" butonuna gerek kalmadı: seçince direkt boyama kutusuna iner
    }

    // Eski "Kıyafet Seç" onay butonunu çalışma anında gizler (sahneden silmek istersen silebilirsin, bu kod yine sorun çıkarmaz)
    private void SecimOnayButonunuGizle()
    {
        Button[] butonlar = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < butonlar.Length; i++)
        {
            if (butonlar[i].gameObject.name == "SecimOnayButonu")
                butonlar[i].gameObject.SetActive(false);
        }
    }

    public void KiyafetiBoyamaKutusunaGonder()
    {
        if (secilenOrijinalKiyafet == null) return;

        Texture2D kaynakTex = secilenOrijinalKiyafet.texture;

        // Görselin Read/Write ayarı kapalıysa yarım yamalak başlamak yerine net uyarı ver ve dur
        if (!kaynakTex.isReadable)
        {
            Debug.LogWarning("'" + kaynakTex.name + "' görselinin Read/Write ayarı kapalı! Project'te bu görseli seç, Advanced > Read/Write kutusunu işaretle ve Apply bas.");
            return;
        }

        boyanacakKiyafetImage.gameObject.SetActive(true);
        kutudakiKategori = secilenKategori;

        // Sprite sheet (Multiple) desteği: sadece seçilen sprite'ın bölgesi alınır.
        // Tek parça (Single) görsellerde bu bölge görselin tamamıdır, yani eski davranış aynen kalır.
        Rect bolge = secilenOrijinalKiyafet.rect;
        int bx = Mathf.RoundToInt(bolge.x);
        int by = Mathf.RoundToInt(bolge.y);
        int bw = Mathf.RoundToInt(bolge.width);
        int bh = Mathf.RoundToInt(bolge.height);

        cizimDokusu = new Texture2D(bw, bh, TextureFormat.RGBA32, false);

        orijinalPikseller = kaynakTex.GetPixels(bx, by, bw, bh);
        cizimDokusu.SetPixels(orijinalPikseller);
        cizimDokusu.Apply();

        boyanacakKiyafetImage.sprite = Sprite.Create(cizimDokusu, new Rect(0, 0, cizimDokusu.width, cizimDokusu.height), new Vector2(0.5f, 0.5f));
        boyanacakKiyafetImage.sprite.name = secilenOrijinalKiyafet.name; // Mankendeki yerleşim ayarı bu isimle bulunur
        boyanacakKiyafetImage.color = Color.white;
        BoyamaKutusunaSigdir(bw, bh);
        oncekiPikselKonumu = null;

        gecmisAdimlar.Clear();
        gecmisAdimlar.Add((Color[])cizimDokusu.GetPixels().Clone());
        gecmisIndeks = 0;
    }

    // Ayakkabı ve aksesuar katmanları sahnede yoksa mankenin altına kendisi ekler
    private void MankenKatmanlariniHazirla()
    {
        Image manken = MankenParcaYerlestirici.MankenBul(mankenUstKiyafetImage, mankenAltKiyafetImage, mankenAyakkabiImage, mankenAksesuarImage);
        if (manken == null)
        {
           // Debug.LogWarning("Manken bulunamadı: ayakkabı ve aksesuar katmanı kurulamadı.");
            return;
        }

        mankenAyakkabiImage = MankenParcaYerlestirici.KatmanHazirla(mankenAyakkabiImage, manken, 2);
        mankenAksesuarImage = MankenParcaYerlestirici.KatmanHazirla(mankenAksesuarImage, manken, 3);
    }

    // Parçayı kendi oranını koruyarak boyama kutusuna sığdırır (uzamaz, ezilmez).
    // Kutunun oranı parçayla aynı olduğu için fırça çizimi de tam doğru yere düşer.
    private void BoyamaKutusunaSigdir(int genislik, int yukseklik)
    {
        if (boyanacakKiyafetImage == null || genislik < 1 || yukseklik < 1) return;

        RectTransform r = boyanacakKiyafetImage.rectTransform;

        Vector2 alan = enBuyukBoyamaAlani;
        if (alan.x < 1f || alan.y < 1f)
        {
            RectTransform kutu = r.parent as RectTransform;
            if (kutu != null && kutu.rect.width > 50f && kutu.rect.height > 50f)
                alan = new Vector2(kutu.rect.width - yatayBosluk, kutu.rect.height - dikeyBosluk);
            else
                alan = new Vector2(300f, 300f);
        }

        float olcek = Mathf.Min(alan.x / genislik, alan.y / yukseklik);
        olcek = Mathf.Min(olcek, Mathf.Max(1f, enFazlaBuyutme));
        olcek *= Mathf.Clamp(boyamaKutusuOlcegi, 0.4f, 1f);   // panele göre biraz küçült

        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = Vector2.zero;
        r.localScale = Vector3.one;
        r.sizeDelta = new Vector2(genislik * olcek, yukseklik * olcek);

        boyanacakKiyafetImage.type = Image.Type.Simple;
        boyanacakKiyafetImage.preserveAspect = false;
    }

    public void MankeneGiydir()
    {
        if (boyanacakKiyafetImage != null && boyanacakKiyafetImage.gameObject.activeSelf)
        {
            Image hedefKatman = MankenKatmaniGetir(kutudakiKategori);

            if (hedefKatman == null)
            {
                Debug.LogWarning("Bu kategori için manken katmanı Inspector'da atanmamış! Kategori no: " + kutudakiKategori);
                return;
            }

            hedefKatman.gameObject.SetActive(true);
            hedefKatman.sprite = boyanacakKiyafetImage.sprite;
            hedefKatman.color = Color.white;

            BoyamaVerisiniKaydet(kutudakiKategori);
        }
    }

    // Podyum puanlaması için: parçanın ne kadarının boyandığını ve baskın renk tonunu hesaplar.
    // Sadece okuma yapar, çizim dokusuna veya geçmiş adımlarına dokunmaz.
    private void BoyamaVerisiniKaydet(int kategori)
    {
        if (VeriYoneticisi.Instance == null || cizimDokusu == null || orijinalPikseller == null) return;

        Color[] guncel = cizimDokusu.GetPixels();
        int boyanabilir = 0;
        int boyanan = 0;
        float cosToplam = 0f;
        float sinToplam = 0f;

        for (int i = 0; i < guncel.Length && i < orijinalPikseller.Length; i++)
        {
            Color o = orijinalPikseller[i];
            if (!PikselBoyanabilirMi(o)) continue;

            boyanabilir++;
            Color g = guncel[i];
            float fark = Mathf.Abs(o.r - g.r) + Mathf.Abs(o.g - g.g) + Mathf.Abs(o.b - g.b);

            if (fark > 0.05f)
            {
                boyanan++;

                float h, s, v;
                Color.RGBToHSV(g, out h, out s, out v);
                if (s > 0.1f)
                {
                    cosToplam += Mathf.Cos(h * 2f * Mathf.PI);
                    sinToplam += Mathf.Sin(h * 2f * Mathf.PI);
                }
            }
        }

        float oran = (boyanabilir > 0) ? (float)boyanan / boyanabilir : 0f;
        float baskinTon = -1f;

        if (Mathf.Abs(cosToplam) > 0.001f || Mathf.Abs(sinToplam) > 0.001f)
        {
            float aci = Mathf.Atan2(sinToplam, cosToplam) / (2f * Mathf.PI);
            if (aci < 0f) aci += 1f;
            baskinTon = aci * 360f;
        }

        VeriYoneticisi.Instance.ParcaBoyamaVerisiYaz(kategori, oran, baskinTon);
    }

    // Kategori numarasına göre mankenin doğru katman Image'ını döndürür
    private Image MankenKatmaniGetir(int kategori)
    {
        switch (kategori)
        {
            case 0: return mankenUstKiyafetImage;
            case 1: return mankenAltKiyafetImage;
            case 2: return mankenAyakkabiImage;
            case 3: return mankenAksesuarImage;
            default: return null;
        }
    }

    // --- FARE KOORDİNATINI PİKSELE ÇEVİRME ---
    private void FareIleCizimYap()
    {
        RectTransform rt = boyanacakKiyafetImage.rectTransform;
        Vector2 localPoint;

        Canvas anaCanvas = boyanacakKiyafetImage.canvas;
        Camera cam = (anaCanvas.renderMode == RenderMode.ScreenSpaceOverlay) ? null : anaCanvas.worldCamera;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, Input.mousePosition, cam, out localPoint))
        {
            oncekiPikselKonumu = null;
            return;
        }

        Rect rect = rt.rect;
        if (!rect.Contains(localPoint))
        {
            oncekiPikselKonumu = null;
            return;
        }

        float uvX = (localPoint.x - rect.x) / rect.width;
        float uvY = (localPoint.y - rect.y) / rect.height;

        int px = Mathf.RoundToInt(uvX * cizimDokusu.width);
        int py = Mathf.RoundToInt(uvY * cizimDokusu.height);
        Vector2Int suankiKonum = new Vector2Int(px, py);

        int fircaBoyutu = (fircaBoyutuSlider != null) ? Mathf.Max(1, Mathf.RoundToInt(fircaBoyutuSlider.value)) : 5;
        int silgiBoyutu = (silgiBoyutuSlider != null) ? Mathf.Max(1, Mathf.RoundToInt(silgiBoyutuSlider.value)) : 10;

        if (aktifArac == 0)
        {
            if (oncekiPikselKonumu.HasValue)
                CizgiBoya(oncekiPikselKonumu.Value, suankiKonum, fircaBoyutu, seciliRenk, false);
            else
                YuvarlakBoya(px, py, fircaBoyutu, seciliRenk, false);

            oncekiPikselKonumu = suankiKonum;
            cizimYapildiMi = true;
        }
        else if (aktifArac == 1)
        {
            SpreyBoya(px, py, fircaBoyutu, seciliRenk);
            oncekiPikselKonumu = suankiKonum;
            cizimYapildiMi = true;
        }
        else if (aktifArac == 2)
        {
            DamgaBas(px, py, fircaBoyutu * 2, seciliRenk);
        }
        else if (aktifArac == 3)
        {
            if (oncekiPikselKonumu.HasValue)
                CizgiBoya(oncekiPikselKonumu.Value, suankiKonum, silgiBoyutu, Color.white, true);
            else
                YuvarlakBoya(px, py, silgiBoyutu, Color.white, true);

            oncekiPikselKonumu = suankiKonum;
            cizimYapildiMi = true;
        }

        cizimDokusu.Apply();
    }

    private void CizgiBoya(Vector2Int baslangic, Vector2Int bitis, int yaricap, Color renk, bool silgiMi)
    {
        float mesafe = Vector2Int.Distance(baslangic, bitis);
        int adimSayisi = Mathf.CeilToInt(mesafe);

        if (adimSayisi == 0)
        {
            YuvarlakBoya(bitis.x, bitis.y, yaricap, renk, silgiMi);
            return;
        }

        for (int i = 0; i <= adimSayisi; i++)
        {
            float t = (float)i / adimSayisi;
            int x = Mathf.RoundToInt(Mathf.Lerp(baslangic.x, bitis.x, t));
            int y = Mathf.RoundToInt(Mathf.Lerp(baslangic.y, bitis.y, t));
            YuvarlakBoya(x, y, yaricap, renk, silgiMi);
        }
    }

    private bool PikselBoyanabilirMi(Color orijinalPiksel)
    {
        if (orijinalPiksel.a <= 0.1f) return false;
        if (orijinalPiksel.grayscale < 0.35f) return false;
        return true;
    }

    private void YuvarlakBoya(int cx, int cy, int yaricap, Color renk, bool silgiMi)
    {
        for (int x = -yaricap; x <= yaricap; x++)
        {
            for (int y = -yaricap; y <= yaricap; y++)
            {
                if (x * x + y * y <= yaricap * yaricap)
                {
                    int nx = cx + x;
                    int ny = cy + y;
                    if (nx >= 0 && nx < cizimDokusu.width && ny >= 0 && ny < cizimDokusu.height)
                    {
                        int index = ny * cizimDokusu.width + nx;
                        Color orijinal = orijinalPikseller[index];

                        if (PikselBoyanabilirMi(orijinal))
                        {
                            if (silgiMi)
                                cizimDokusu.SetPixel(nx, ny, orijinal);
                            else
                                cizimDokusu.SetPixel(nx, ny, new Color(renk.r, renk.g, renk.b, orijinal.a));
                        }
                    }
                }
            }
        }
    }

    private void SpreyBoya(int cx, int cy, int yaricap, Color renk)
    {
        int noktaSayisi = yaricap * 3;
        for (int i = 0; i < noktaSayisi; i++)
        {
            Vector2 rastgeleNokta = Random.insideUnitCircle * yaricap;
            int nx = cx + Mathf.RoundToInt(rastgeleNokta.x);
            int ny = cy + Mathf.RoundToInt(rastgeleNokta.y);

            if (nx >= 0 && nx < cizimDokusu.width && ny >= 0 && ny < cizimDokusu.height)
            {
                int index = ny * cizimDokusu.width + nx;
                Color orijinal = orijinalPikseller[index];

                if (PikselBoyanabilirMi(orijinal))
                {
                    cizimDokusu.SetPixel(nx, ny, new Color(renk.r, renk.g, renk.b, orijinal.a));
                }
            }
        }
    }

    private void DamgaBas(int cx, int cy, int boyut, Color renk)
    {
        if (yildizDamgaSprite == null)
        {
            YuvarlakBoya(cx, cy, boyut / 2, renk, false);
            return;
        }

        Texture2D damgaTex = yildizDamgaSprite.texture;
        for (int x = 0; x < boyut; x++)
        {
            for (int y = 0; y < boyut; y++)
            {
                int nx = cx - (boyut / 2) + x;
                int ny = cy - (boyut / 2) + y;

                if (nx >= 0 && nx < cizimDokusu.width && ny >= 0 && ny < cizimDokusu.height)
                {
                    int index = ny * cizimDokusu.width + nx;
                    Color orijinal = orijinalPikseller[index];

                    if (PikselBoyanabilirMi(orijinal))
                    {
                        float u = (float)x / boyut;
                        float v = (float)y / boyut;
                        Color damgaPiksel = damgaTex.GetPixelBilinear(u, v);

                        if (damgaPiksel.a > 0.1f)
                        {
                            cizimDokusu.SetPixel(nx, ny, new Color(renk.r, renk.g, renk.b, orijinal.a));
                        }
                    }
                }
            }
        }
    }

    // --- 5. ÇOKLU SAHNE GEÇİŞLERİ ---
    public void PodyumaGonder()
    {
        bool ustVar = mankenUstKiyafetImage != null && mankenUstKiyafetImage.gameObject.activeSelf && mankenUstKiyafetImage.sprite != null;
        bool altVar = mankenAltKiyafetImage != null && mankenAltKiyafetImage.gameObject.activeSelf && mankenAltKiyafetImage.sprite != null;
        bool ayakkabiVar = mankenAyakkabiImage != null && mankenAyakkabiImage.gameObject.activeSelf && mankenAyakkabiImage.sprite != null;
        bool aksesuarVar = mankenAksesuarImage != null && mankenAksesuarImage.gameObject.activeSelf && mankenAksesuarImage.sprite != null;

        if (!ustVar && !altVar && !ayakkabiVar && !aksesuarVar)
        {
            Debug.Log("Podyuma çıkmak için en az bir kıyafet giydirmelisin!");
            return;
        }

        if (VeriYoneticisi.Instance != null)
        {
            VeriYoneticisi.Instance.sonBoyananUstKiyafet = ustVar ? mankenUstKiyafetImage.sprite : null;
            VeriYoneticisi.Instance.sonBoyananAltKiyafet = altVar ? mankenAltKiyafetImage.sprite : null;
            VeriYoneticisi.Instance.sonBoyananAyakkabi = ayakkabiVar ? mankenAyakkabiImage.sprite : null;
            VeriYoneticisi.Instance.sonBoyananAksesuar = aksesuarVar ? mankenAksesuarImage.sprite : null;
        }

        SahneyeGec(podyumSahneAdi);
    }

    public void HomeDon()
    {
        SahneyeGec(homeSahneAdi);
    }

    // HomeYoneticisi.cs içindeki eski çağrıların hata vermemesi için çoklu sahne köprüsü
    public void SayfaDegistir(int sayfaNo)
    {
        switch (sayfaNo)
        {
            case 0: SahneyeGec(homeSahneAdi); break;
            case 1: SahneyeGec(designSahneAdi); break;
            case 2: SahneyeGec(shopSahneAdi); break;
            case 3: SahneyeGec(gallerySahneAdi); break;
            case 4: SahneyeGec(podyumSahneAdi); break;
        }
    }

    private void SahneyeGec(string sahneAdi)
    {
        if (VeriYoneticisi.Instance != null)
            VeriYoneticisi.Instance.SahneYukle(sahneAdi);
        else
            SceneManager.LoadScene(sahneAdi);
    }
}