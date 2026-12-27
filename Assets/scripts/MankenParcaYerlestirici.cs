using UnityEngine;
using UnityEngine.UI;

// Mankenin AYAKKABI ve AKSESUAR katmanlarını yönetir.
// - Katmanı kendisi oluşturur (sahnede elle bir şey eklemene gerek yok): MankenParcaYerlestirici.KatmanKur(...)
// - Katmanın Image'ına bir sprite verilince onu mankenin üzerinde tam yerine koyar
//   (yerleri MankenYerlesimTablosu'nda piksel piksel yazılı: ayakkabı çiftleri ve küpeler TEK parça, iki yanı da içinde).
// - Katman sırası: ayakkabı en altta (mankenin hemen üstünde, kıyafetlerin ALTINDA), aksesuar en üstte.
// - İnce ayar: Assets/Resources/KiyafetYerlesim dosyasından parçanın adını bul,
//   Kaydir X / Kaydir Y (mankenin boyunun yüzdesi) ve Olcek değerlerini değiştir. Play modunda anında görürsün.
[RequireComponent(typeof(Image))]
public class MankenParcaYerlestirici : MonoBehaviour
{
    [Tooltip("2: Ayakkabı, 3: Aksesuar")]
    public int kategori = 3;

    private Image gorsel;
    private RectTransform rt;
    private RectTransform mankenRt;
    private bool hazir = false;

    // Sahnede senin elle yaptığın bir katman varsa ona yerleştiriciyi ekler, yoksa yeni katman kurar.
    public static Image KatmanHazirla(Image mevcut, Image manken, int kategori)
    {
        if (mevcut == null) return KatmanKur(manken, kategori);

        mevcut.raycastTarget = false;
        mevcut.preserveAspect = false;

        MankenParcaYerlestirici y = mevcut.GetComponent<MankenParcaYerlestirici>();
        if (y == null) y = mevcut.gameObject.AddComponent<MankenParcaYerlestirici>();
        y.kategori = kategori;
        return mevcut;
    }

    // Mankenin Image'ının altına ayakkabı (2) ya da aksesuar (3) katmanını ekler. Zaten varsa onu döndürür.
    public static Image KatmanKur(Image manken, int kategori)
    {
        if (manken == null) return null;

        string ad = (kategori == 2) ? "GiyilenAyakkabi" : "GiyilenAksesuar";
        Transform varOlan = manken.transform.Find(ad);
        Image im;

        if (varOlan != null)
        {
            im = varOlan.GetComponent<Image>();
            if (im == null) im = varOlan.gameObject.AddComponent<Image>();
        }
        else
        {
            GameObject go = new GameObject(ad, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(manken.transform, false);

            RectTransform r = go.GetComponent<RectTransform>();
            r.anchorMin = new Vector2(0.5f, 0.5f);
            r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(100f, 100f);
            r.anchoredPosition = Vector2.zero;

            im = go.GetComponent<Image>();
            go.SetActive(false); // Bir parça giydirilince açılır
        }

        im.raycastTarget = false;
        im.preserveAspect = false;

        MankenParcaYerlestirici y = im.GetComponent<MankenParcaYerlestirici>();
        if (y == null) y = im.gameObject.AddComponent<MankenParcaYerlestirici>();
        y.kategori = kategori;

        // Aksesuar her zaman en üstte. Ayakkabı en altta: mankenin hemen üstünde, üst ve alt kıyafetin ALTINDA kalır
        if (kategori == 3) im.transform.SetAsLastSibling();
        else im.transform.SetAsFirstSibling();

        return im;
    }

    // Mankenin Image'ını bulur: verilen katmanların (örn. Üst, Alt) ebeveyni
    public static Image MankenBul(params Image[] komsuKatmanlar)
    {
        if (komsuKatmanlar == null) return null;

        for (int i = 0; i < komsuKatmanlar.Length; i++)
        {
            if (komsuKatmanlar[i] == null) continue;
            Transform e = komsuKatmanlar[i].transform.parent;
            if (e == null) continue;

            Image im = e.GetComponent<Image>();
            if (im != null) return im;
        }
        return null;
    }

    private void Hazirla()
    {
        if (hazir) return;
        hazir = true;

        gorsel = GetComponent<Image>();
        rt = transform as RectTransform;
        mankenRt = transform.parent as RectTransform;
    }

    void LateUpdate()
    {
        if (!hazir) Hazirla();
        if (rt == null || mankenRt == null) return;

        // Ayakkabı hep en altta kalsın (pantolon ve etek ayakkabının üstünü örter). Başka bir şey sırayı bozarsa düzeltir.
        if (kategori == 2 && rt.GetSiblingIndex() != 0) rt.SetSiblingIndex(0);

        Sprite s = gorsel.sprite;
        if (s == null)
        {
            gorsel.enabled = false;
            return;
        }
        gorsel.enabled = true;

        MankenYerlesimTablosu.Kutu kutu;
        bool tabloda = MankenYerlesimTablosu.Bul(s.name, out kutu);

        if (!tabloda)
        {
            // Tabloda olmayan (sonradan eklediğin) parça: mankenin tamamını kaplayan alana oranı korunarak sığar
            kutu = new MankenYerlesimTablosu.Kutu();
            kutu.x0 = 0f;
            kutu.y0 = 0f;
            kutu.x1 = MankenYerlesimTablosu.REF_W;
            kutu.y1 = MankenYerlesimTablosu.REF_H;
            kutu.altlik = false;
            gorsel.preserveAspect = true;
        }
        else
        {
            gorsel.preserveAspect = false;
        }

        float kx = 0f, ky = 0f, ol = 1f;
        KiyafetYerlesimVeritabani db = KiyafetYerlesimVeritabani.Al();
        if (db != null)
        {
            KiyafetYerlesimVeritabani.Kayit kayit = db.Bul(s.name);
            if (kayit != null)
            {
                kx = kayit.kaydirX;
                ky = kayit.kaydirY;
                ol = kayit.olcek;
            }
        }

        MankenYerlesimTablosu.Yerlestir(rt, mankenRt, kutu, kx, ky, ol);
    }
}