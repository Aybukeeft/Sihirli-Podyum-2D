using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Her kıyafetin mankenin üzerindeki konumunu ve boyutunu tutan liste.
// Dosya Assets/Resources/KiyafetYerlesim.asset olarak OTOMATİK oluşur (elle bir şey yapmana gerek yok).
// Bir kıyafeti ilk kez giydirdiğinde listeye kendiliğinden eklenir, sen sadece sayıları değiştirirsin.
public class KiyafetYerlesimVeritabani : ScriptableObject
{
    [Serializable]
    public class Kayit
    {
        public string kiyafetAdi;   // Otomatik yazılır, DEĞİŞTİRME
        [Tooltip("Yüzde olarak. Artı: sağa, eksi: sola")]
        public float kaydirX = 0f;
        [Tooltip("Yüzde olarak. Artı: yukarı, eksi: aşağı")]
        public float kaydirY = 0f;
        [Tooltip("1 = normal boy. 1.2 = %20 büyük, 0.8 = %20 küçük")]
        public float olcek = 1f;
    }

    public List<Kayit> kayitlar = new List<Kayit>();

    private static KiyafetYerlesimVeritabani ornek;

    public static KiyafetYerlesimVeritabani Al()
    {
        if (ornek != null) return ornek;

        ornek = Resources.Load<KiyafetYerlesimVeritabani>("KiyafetYerlesim");

#if UNITY_EDITOR
        if (ornek == null)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");

            KiyafetYerlesimVeritabani yeni = CreateInstance<KiyafetYerlesimVeritabani>();
            AssetDatabase.CreateAsset(yeni, "Assets/Resources/KiyafetYerlesim.asset");
            AssetDatabase.SaveAssets();
            ornek = yeni;
            Debug.Log("KiyafetYerlesim dosyası oluşturuldu: Assets/Resources/KiyafetYerlesim");
        }
#endif
        return ornek;
    }

    // Kıyafetin kaydını döndürür. Editörde kayıt yoksa otomatik ekler.
    public Kayit Bul(string ad)
    {
        if (string.IsNullOrEmpty(ad)) return null;

        for (int i = 0; i < kayitlar.Count; i++)
        {
            if (kayitlar[i].kiyafetAdi == ad) return kayitlar[i];
        }

#if UNITY_EDITOR
        Kayit yeni = new Kayit();
        yeni.kiyafetAdi = ad;
        kayitlar.Add(yeni);
        EditorUtility.SetDirty(this);
        AssetDatabase.SaveAssets();
        return yeni;
#else
        return null;
#endif
    }
}