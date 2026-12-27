using UnityEngine;
using UnityEngine.SceneManagement;

public class AltBarYoneticisi : MonoBehaviour
{
    public void SahneyeGit(string sahneAdi)
    {
        if (VeriYoneticisi.Instance != null)
            VeriYoneticisi.Instance.SahneYukle(sahneAdi);
        else
            SceneManager.LoadScene(sahneAdi);
    }
}