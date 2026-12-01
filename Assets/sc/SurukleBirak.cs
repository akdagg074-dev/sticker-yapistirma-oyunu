using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SurukleBirak : MonoBehaviour
{
    [Header("Hedef ve Bölüm Bağlantısı")]
    public Transform hedefGolge;
    public BolumYoneticisi bolumYoneticisi;
    public float yerlesmeMesafesi = 1.0f;

    [Header("Döndürme")]
    public KeyCode donusTusu = KeyCode.R;  // Tutulan / son seçilen sticker'ı döndürür
    public float donusAdimi = 90f;         // Her basışta kaç derece dönsün
    public float donusHizi = 720f;         // Derece/saniye (yumuşak dönüş)
    public float aciToleransi = 10f;       // Gölgeyle açı farkı bu kadar olabilir
    [Tooltip("Şeklin kendi simetrisi: daire 0 (her açı olur), kare 90, dikdörtgen 180, yıldız 72, üçgen 120, diğerleri 360")]
    public float simetriAcisi = 360f;

    [Header("Görsel Efektler (Particle System)")]
    public ParticleSystem dogruEfekti;

    [Header("Ses Efektleri")]
    public AudioClip tutmaSesi;   // Kısa 'pop' sesi
    public AudioClip dogruSesi;   // 'Ding' veya alkış sesi
    public AudioClip yanlisSesi;  // Yumuşak 'boing' sesi

    private Vector3 baslangicPozisyonu;
    private Vector3 baslangicBoyutu;
    private bool surukleniyor = false;
    private bool yerlesti = false;
    private Camera anaKamera;
    private AudioSource sesKaynagi;
    private float hedefAci;
    private static SurukleBirak seciliSticker; // Son tutulan sticker

    void Start()
    {
        baslangicPozisyonu = transform.position;
        baslangicBoyutu = transform.localScale;
        anaKamera = Camera.main;
        sesKaynagi = GetComponent<AudioSource>();
        hedefAci = transform.eulerAngles.z;
    }

    void Update()
    {
        if (yerlesti) return;

        // Tuşa basılınca tutulan (ya da son tutulan) sticker saat yönünde döner
        if (seciliSticker == this && Input.GetKeyDown(donusTusu))
        {
            Dondur();
        }

        float aci = Mathf.MoveTowardsAngle(transform.eulerAngles.z, hedefAci, donusHizi * Time.deltaTime);
        transform.rotation = Quaternion.Euler(0f, 0f, aci);
    }

    void Dondur()
    {
        hedefAci -= donusAdimi;
        if (tutmaSesi != null) sesKaynagi.PlayOneShot(tutmaSesi);
    }

    // Ekrandaki "Döndür" butonu için: son tutulan sticker'ı döndürür
    public static void SeciliyiDondur()
    {
        if (seciliSticker != null && !seciliSticker.yerlesti) seciliSticker.Dondur();
    }

    // Sticker'ın açısı gölgenin açısına (şeklin simetrisi dahil) uyuyor mu?
    bool AciUyuyor()
    {
        if (simetriAcisi <= 0f) return true;
        float fark = Mathf.Abs(Mathf.DeltaAngle(hedefAci, hedefGolge.eulerAngles.z)) % simetriAcisi;
        return fark <= aciToleransi || simetriAcisi - fark <= aciToleransi;
    }

    void OnMouseDown()
    {
        if (yerlesti) return;

        seciliSticker = this;
        surukleniyor = true;
        GetComponent<SpriteRenderer>().sortingOrder = 10;

        // Tutma sesi ve hafif büyüme efekti
        if (tutmaSesi != null) sesKaynagi.PlayOneShot(tutmaSesi);
        StopAllCoroutines();
        StartCoroutine(BoyutDegistir(baslangicBoyutu * 1.15f, 0.1f));
    }

    void OnMouseDrag()
    {
        if (!surukleniyor || yerlesti) return;

        Vector3 farePozisyonu = anaKamera.ScreenToWorldPoint(Input.mousePosition);
        farePozisyonu.z = 0f;
        transform.position = farePozisyonu;
    }

    void OnMouseUp()
    {
        if (!surukleniyor || yerlesti) return;

        surukleniyor = false;
        GetComponent<SpriteRenderer>().sortingOrder = 5;

        float mesafe = Vector2.Distance(transform.position, hedefGolge.position);

        if (mesafe <= yerlesmeMesafesi && AciUyuyor())
        {
            // DOĞRU EŞLEŞME (yer ve açı doğru)
            transform.position = hedefGolge.position;
            transform.rotation = hedefGolge.rotation;
            yerlesti = true;

            if (dogruSesi != null) sesKaynagi.PlayOneShot(dogruSesi);
            
            if (dogruEfekti != null)
            {
                // Her yerleşmede ayrı bir konfeti patlat (arka arkaya yerleşmelerde de görünsün)
                ParticleSystem efekt = Instantiate(dogruEfekti, hedefGolge.position, Quaternion.identity);
                efekt.Play();
                Destroy(efekt.gameObject, efekt.main.duration + efekt.main.startLifetime.constantMax);
            }

            // Bölüm yöneticisine haber ver
            if (bolumYoneticisi != null)
            {
                bolumYoneticisi.NesneYerlesti();
            }

            StopAllCoroutines();
            StartCoroutine(YerlesmeEfekti());
        }
        else
        {
            // YANLIŞ EŞLEŞME
            if (yanlisSesi != null) sesKaynagi.PlayOneShot(yanlisSesi);
            StopAllCoroutines();
            StartCoroutine(YanlisVeGeriDon());
        }
    }

    // Yumuşak boyut değişimi
    IEnumerator BoyutDegistir(Vector3 hedefBoyut, float sure)
    {
        Vector3 mevcutBoyut = transform.localScale;
        float gecenSure = 0f;
        while (gecenSure < sure)
        {
            transform.localScale = Vector3.Lerp(mevcutBoyut, hedefBoyut, gecenSure / sure);
            gecenSure += Time.deltaTime;
            yield return null;
        }
        transform.localScale = hedefBoyut;
    }

    // Doğru yerleşince zıplama efekti
    IEnumerator YerlesmeEfekti()
    {
        yield return StartCoroutine(BoyutDegistir(baslangicBoyutu * 1.25f, 0.1f));
        yield return StartCoroutine(BoyutDegistir(baslangicBoyutu, 0.12f));
    }

    // Yanlış bırakılınca titreme ve başlangıca yumuşak dönüş
    IEnumerator YanlisVeGeriDon()
    {
        StartCoroutine(BoyutDegistir(baslangicBoyutu, 0.15f));
        
        // Kısa sağ-sol titreme
        Vector3 hataNoktasi = transform.position;
        for (int i = 0; i < 3; i++)
        {
            transform.position = hataNoktasi + Vector3.right * 0.15f;
            yield return new WaitForSeconds(0.04f);
            transform.position = hataNoktasi - Vector3.right * 0.15f;
            yield return new WaitForSeconds(0.04f);
        }

        // Başlangıç noktasına yumuşak kayma
        Vector3 anlikPozisyon = transform.position;
        float gecenSure = 0f;
        float donusSuresi = 0.25f;

        while (gecenSure < donusSuresi)
        {
            transform.position = Vector3.Lerp(anlikPozisyon, baslangicPozisyonu, gecenSure / donusSuresi);
            gecenSure += Time.deltaTime;
            yield return null;
        }
        transform.position = baslangicPozisyonu;
    }
}
