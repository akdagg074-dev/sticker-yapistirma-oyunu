using UnityEngine;

// Arka plan müziği: sahneler arasında kesilmeden çalar.
// Her sahnede bir tane bulunabilir; ilk yüklenen kalır, sonrakiler kendini siler.
[RequireComponent(typeof(AudioSource))]
public class MuzikYoneticisi : MonoBehaviour
{
    private static MuzikYoneticisi ornek;

    void Awake()
    {
        if (ornek != null)
        {
            Destroy(gameObject);
            return;
        }

        ornek = this;
        DontDestroyOnLoad(gameObject);

        AudioSource kaynak = GetComponent<AudioSource>();
        kaynak.loop = true;
        if (!kaynak.isPlaying) kaynak.Play();
    }
}
