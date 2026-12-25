using UnityEngine;

public class AudioManager : MonoBehaviour
{
    [Header("Audio Sources")]
    [SerializeField] AudioSource SFXSource;

    [Header("Audio Clips")]
    public AudioClip gameOver;
    public AudioClip golpeEspada;
    public AudioClip iniciarFase;
    public AudioClip Inimigo;
    public AudioClip Morte;
    public AudioClip pulo;
    public AudioClip parry;

    private void Start()
    {
        SFXSource.clip = iniciarFase;
        SFXSource.Play();
    }

    public void PlaySFX(AudioClip clip)
    {
        SFXSource.PlayOneShot(clip);
    }
}
