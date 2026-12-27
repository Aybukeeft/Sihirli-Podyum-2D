using UnityEngine;
using UnityEngine.UI;

// Mankenin bir kıyafet katmanına (GiyilenUstKiyafet, GiyilenAltKiyafet...) eklenir.
// Katmandaki kıyafet ne olursa olsun, onun için KiyafetYerlesim listesinden
// konum ve boyut ayarını bulup uygular. Ayarı Play modunda değiştirirsen anında görürsün.
//
// İki çalışma şekli var:
//  1) Yeni kıyafetler (Ust_..., Alt_... adlı): yerleri MankenYerlesimTablosu'nda piksel piksel bellidir.
//     KiyafetYerlesim'deki Kaydir X / Kaydir Y mankenin boyunun YÜZDESİDİR, Olcek de 1 = olduğu gibi.
//  2) Eski kıyafetler (kıyafet2_0 gibi): eskisi gibi katmanın kutusuna sığdırılır,
//     Kaydir X / Kaydir Y katman kutusunun yüzdesidir.
[RequireComponent(typeof(Image))]
public class KatmanYerlestirici : MonoBehaviour
{
    [Tooltip("İşaretliyse kıyafet uzatılmaz, oranı korunarak sığdırılır")]
    public bool oranKoru = true;

    private Image gorsel;
    private RectTransform rt;
    private Vector2 temelKonum;
    private Vector3 temelOlcek;
    private Vector2 temelAnchorMin;
    private Vector2 temelAnchorMax;
    private Vector2 temelPivot;
    private Vector2 temelBoyut;
    private bool temelAlindi = false;
    private bool kutuModu = false;

    private Image altlikGorsel;
    private bool altlikDenendi = false;
    private bool elbiseModu = false;

    void Awake()
    {
        TemelAl();
    }

    private void TemelAl()
    {
        if (temelAlindi) return;
        temelAlindi = true;

        gorsel = GetComponent<Image>();
        rt = transform as RectTransform;
        temelKonum = rt.anchoredPosition;
        temelOlcek = rt.localScale;
        temelAnchorMin = rt.anchorMin;
        temelAnchorMax = rt.anchorMax;
        temelPivot = rt.pivot;
        temelBoyut = rt.sizeDelta;

        if (oranKoru) gorsel.preserveAspect = true;
    }

    void OnDisable()
    {
        if (altlikGorsel != null) altlikGorsel.enabled = false;
    }

    void LateUpdate()
    {
        if (!temelAlindi) TemelAl();

        Sprite sprite = gorsel.sprite;
        KiyafetYerlesimVeritabani db = KiyafetYerlesimVeritabani.Al();

        KiyafetYerlesimVeritabani.Kayit kayit = null;
        if (sprite != null && db != null) kayit = db.Bul(sprite.name);

        // --- 1) Yeni kıyafet: mankenin üzerinde piksel piksel bilinen yere konur ---
        RectTransform ebeveyn = rt.parent as RectTransform;
        MankenYerlesimTablosu.Kutu kutu;
        if (sprite != null && ebeveyn != null && MankenYerlesimTablosu.Bul(sprite.name, out kutu))
        {
            kutuModu = true;
            gorsel.preserveAspect = false;

            float kx = (kayit != null) ? kayit.kaydirX : 0f;
            float ky = (kayit != null) ? kayit.kaydirY : 0f;
            float ol = (kayit != null) ? kayit.olcek : 1f;
            MankenYerlesimTablosu.Yerlestir(rt, ebeveyn, kutu, kx, ky, ol);

            AltlikGuncelle(kutu.altlik, ebeveyn);
            ElbiseSirasiGuncelle(UstteGorunmeliMi(sprite.name));
            return;
        }

        // --- 2) Eski kıyafet: katmanın kendi kutusuna sığdırılır ---
        if (kutuModu)
        {
            kutuModu = false;
            rt.anchorMin = temelAnchorMin;
            rt.anchorMax = temelAnchorMax;
            rt.pivot = temelPivot;
            rt.sizeDelta = temelBoyut;
            rt.localRotation = Quaternion.identity;
            gorsel.preserveAspect = oranKoru;
        }
        AltlikGuncelle(false, ebeveyn);
        ElbiseSirasiGuncelle(false);

        if (kayit == null)
        {
            rt.anchoredPosition = temelKonum;
            rt.localScale = temelOlcek;
            return;
        }

        float genislik = rt.rect.width;
        float yukseklik = rt.rect.height;
        float olcek = (kayit.olcek > 0.01f) ? kayit.olcek : 1f;

        rt.anchoredPosition = temelKonum + new Vector2(kayit.kaydirX * genislik / 100f, kayit.kaydirY * yukseklik / 100f);
        rt.localScale = temelOlcek * olcek;
    }

    // Bazı üstlerin altına, mankenin siyah askılarını gizleyen ten rengi yama konur.
    private void AltlikGuncelle(bool gerekli, RectTransform ebeveyn)
    {
        if (!gerekli || ebeveyn == null)
        {
            if (altlikGorsel != null) altlikGorsel.enabled = false;
            return;
        }

        if (altlikGorsel == null)
        {
            if (altlikDenendi) return;
            altlikDenendi = true;

            Sprite yama = Resources.Load<Sprite>("Kiyafetler/Altlik_Ten");
            if (yama == null)
            {
                Debug.LogWarning("Altlik_Ten resmi bulunamadı (Assets/Resources/Kiyafetler/Altlik_Ten.png). Mankenin siyah askıları görünebilir.");
                return;
            }

            string ad = gameObject.name + "_AltlikTen";
            Transform mevcut = ebeveyn.Find(ad);
            GameObject go;
            if (mevcut != null) go = mevcut.gameObject;
            else
            {
                go = new GameObject(ad, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(ebeveyn, false);
            }

            altlikGorsel = go.GetComponent<Image>();
            altlikGorsel.sprite = yama;
            altlikGorsel.color = Color.white;
            altlikGorsel.raycastTarget = false;
            altlikGorsel.preserveAspect = false;
        }

        MankenYerlesimTablosu.Kutu yamaKutusu;
        if (!MankenYerlesimTablosu.Bul("Altlik_Ten", out yamaKutusu)) return;

        altlikGorsel.enabled = true;
        MankenYerlesimTablosu.Yerlestir(altlikGorsel.rectTransform, ebeveyn, yamaKutusu, 0f, 0f, 1f);

        // Yama, bu katmanın hemen altında dursun
        int benim = rt.GetSiblingIndex();
        int onun = altlikGorsel.rectTransform.GetSiblingIndex();
        if (onun != benim - 1) altlikGorsel.rectTransform.SetSiblingIndex(onun < benim ? benim - 1 : benim);
    }

    // Elbise ve ceketler (Blazer, Biker) alt giysinin ÜSTÜNDE görünmeli: elbisenin eteği pantolonun altında kalmasın,
    // ceket pantolonun belini örtsün.
    private bool UstteGorunmeliMi(string ad)
    {
        return ad.Contains("Elbise") || ad.Contains("Blazer") || ad.Contains("Biker");
    }

    // Bu tür parçalar giyilince katman alt giysinin üstüne çıkar. Başka bir üst giyilince eski sırasına (altına) döner.
    private void ElbiseSirasiGuncelle(bool elbise)
    {
        if (elbise == elbiseModu) return;

        Transform ebeveyn = transform.parent;
        if (ebeveyn == null) return;

        Transform alt = null;
        for (int i = 0; i < ebeveyn.childCount; i++)
        {
            Transform c = ebeveyn.GetChild(i);
            if (c == transform) continue;
            if (c.GetComponent<KatmanYerlestirici>() != null) { alt = c; break; }
        }
        if (alt == null) return;

        elbiseModu = elbise;
        int altSira = alt.GetSiblingIndex();
        int benim = transform.GetSiblingIndex();

        if (elbise)
        {
            if (benim < altSira) transform.SetSiblingIndex(altSira);
        }
        else
        {
            if (benim > altSira) transform.SetSiblingIndex(altSira);
        }
    }
}
