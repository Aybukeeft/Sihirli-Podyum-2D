using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Yeni kıyafetlerin mankenin üzerindeki TAM yeri.
// Her parça, mankenle aynı oranlı bir resimden kırpıldığı için yeri piksel olarak bellidir:
//   Ekle("parça adı", x0, y0, x1, y1, altlık)
//   x0,y0 = parçanın sol-üst köşesi, x1,y1 = sağ-alt köşesi (1350 x 2400 piksellik manken resmine göre, y yukarıdan sayılır)
//   altlık = true ise parçanın altına, mankenin siyah askılarını gizleyen ten rengi bir yama konur.
// İnce ayarı bu dosyada değil, Assets/Resources/KiyafetYerlesim dosyasında yaparsın (Kaydir X / Kaydir Y / Olcek).
public static class MankenYerlesimTablosu
{
    public const float REF_W = 1350f;
    public const float REF_H = 2400f;

    public struct Kutu
    {
        public float x0, y0, x1, y1;
        public bool altlik;
    }

    private static Dictionary<string, Kutu> tablo;

    private static void Ekle(string ad, float x0, float y0, float x1, float y1, bool altlik)
    {
        Kutu k = new Kutu();
        k.x0 = x0; k.y0 = y0; k.x1 = x1; k.y1 = y1; k.altlik = altlik;
        tablo[ad] = k;
    }

    private static void TabloyuKur()
    {
        tablo = new Dictionary<string, Kutu>();
        Ekle("Aksesuar_Gerdanlik", 616, 424, 735, 500, false);
        Ekle("Aksesuar_KatliKolye", 562, 439, 788, 663, false);
        Ekle("Aksesuar_Kupe", 573, 324, 778, 419, false);
        Ekle("Aksesuar_Manset", 365, 1088, 985, 1180, false);
        Ekle("Aksesuar_Tac", 587, 102, 762, 199, false);
        Ekle("Aksesuar_YildizKupe", 553, 323, 797, 445, false);
        Ekle("Alt_GenisPaca", 438, 833, 912, 2140, false);
        Ekle("Alt_KatliEtek", 380, 831, 969, 1414, false);
        Ekle("Alt_KusakliSort", 449, 820, 901, 1301, false);
        Ekle("Alt_PliseEtek", 405, 831, 945, 1370, false);
        Ekle("Alt_Sort", 449, 842, 901, 1301, false);
        Ekle("Alt_Tayt", 471, 840, 880, 2105, false);
        Ekle("Altlik_Ten", 458, 466, 886, 806, false);
        Ekle("Ayakkabi_Babet", 555, 2253, 794, 2355, false);
        Ekle("Ayakkabi_BagcikliBot", 544, 1945, 806, 2358, false);
        Ekle("Ayakkabi_Bot", 556, 2015, 794, 2358, false);
        Ekle("Ayakkabi_KalinTaban", 554, 2120, 796, 2358, false);
        Ekle("Ayakkabi_Sandalet", 556, 2111, 794, 2358, false);
        Ekle("Ayakkabi_SivriBabet", 555, 2254, 794, 2365, false);
        Ekle("Ust_BalonCrop", 381, 491, 968, 886, true);
        Ekle("Ust_Biker", 358, 445, 992, 1148, true);
        Ekle("Ust_Blazer", 376, 423, 974, 1156, false);
        Ekle("Ust_BogazliKolsuz", 497, 411, 853, 1044, true);
        Ekle("Ust_HalterBluz", 503, 442, 847, 1014, true);
        Ekle("Ust_KareYaka", 513, 469, 837, 894, true);
        Ekle("Ust_KorseElbise", 357, 491, 994, 1462, true);
        Ekle("Ust_KorseTop", 517, 591, 834, 971, true);
        Ekle("Ust_KruvazeBluz", 390, 456, 959, 1141, true);
        Ekle("Ust_Tisort", 418, 451, 932, 1103, false);
        Ekle("Ust_UzunKollu", 382, 451, 968, 1154, false);
    }

    public static bool Bul(string ad, out Kutu kutu)
    {
        if (tablo == null) TabloyuKur();
        if (string.IsNullOrEmpty(ad)) { kutu = new Kutu(); return false; }
        return tablo.TryGetValue(ad, out kutu);
    }

    // Mankenin ekranda çizildiği alan (ebeveynin yerel koordinatlarında)
    public static Rect MankenAlani(RectTransform ebeveyn)
    {
        Rect r = ebeveyn.rect;
        Image im = ebeveyn.GetComponent<Image>();

        if (im != null && im.sprite != null && im.preserveAspect && r.height > 0.01f)
        {
            float sa = im.sprite.rect.width / im.sprite.rect.height;
            float ra = r.width / r.height;

            if (sa > ra)
            {
                float h = r.width / sa;
                r = new Rect(r.xMin, r.center.y - h * 0.5f, r.width, h);
            }
            else
            {
                float w = r.height * sa;
                r = new Rect(r.center.x - w * 0.5f, r.yMin, w, r.height);
            }
        }
        return r;
    }

    // Parçayı mankenin üzerinde kutusunun olduğu yere koyar.
    // kaydirX / kaydirY: mankenin genişlik/yüksekliğinin yüzdesi (artı: sağa / yukarı). olcek: 1 = olduğu gibi.
    public static void Yerlestir(RectTransform r, RectTransform ebeveyn, Kutu k, float kaydirX, float kaydirY, float olcek)
    {
        Rect alan = MankenAlani(ebeveyn);
        if (alan.width < 1f || alan.height < 1f) return;
        if (olcek <= 0.01f) olcek = 1f;

        float genislik = (k.x1 - k.x0) / REF_W * alan.width * olcek;
        float yukseklik = (k.y1 - k.y0) / REF_H * alan.height * olcek;

        float cx = alan.xMin + ((k.x0 + k.x1) * 0.5f / REF_W) * alan.width + kaydirX / 100f * alan.width;
        float cy = alan.yMax - ((k.y0 + k.y1) * 0.5f / REF_H) * alan.height + kaydirY / 100f * alan.height;

        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.localRotation = Quaternion.identity;
        r.localScale = Vector3.one;
        r.sizeDelta = new Vector2(genislik, yukseklik);

        Vector2 merkez = ebeveyn.rect.center;
        r.anchoredPosition = new Vector2(cx - merkez.x, cy - merkez.y);
    }
}
