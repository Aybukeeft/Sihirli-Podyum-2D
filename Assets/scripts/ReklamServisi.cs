using System;

// Etkinlikteki 3. oyun hakkı için "reklam izle" bağlantı noktası.
//
// Şimdilik gerçek bir reklam SDK'sı bağlı değil. Bu yüzden etkinlik penceresi 3 saniyelik
// ÖRNEK bir reklam ekranı gösterir ("Reklam (örnek)"), bitince oyun başlar. Ödevde/sunumda bunu
// "reklam sistemi hazır, gerçek SDK sonra bağlanacak" diye anlatabilirsin.
//
// Gerçek reklam eklenirse (Unity LevelPlay, AdMob vb.) tek yapman gereken, oyun açılırken şunu yazmak:
//
//   ReklamServisi.GercekReklamGoster = (tamamlandi, iptal) =>
//   {
//       // Reklamı göster. İzlenip bitince tamamlandi(); kapatılırsa ya da yüklenemezse iptal();
//   };
//
// Bu alan doluysa etkinlik penceresi örnek ekranı göstermez, senin reklamını çağırır.
public static class ReklamServisi
{
    public static Action<Action, Action> GercekReklamGoster;

    public static bool GercekReklamVar
    {
        get { return GercekReklamGoster != null; }
    }
}