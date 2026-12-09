using System.Collections;
using UnityEngine;

/// <summary>Reproduz uma sequência curta de sprites e remove o efeito ao terminar.</summary>
public sealed class ArchDemonSpriteSequence : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] frames;

    private Coroutine playback;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Play(float duration)
    {
        if (playback != null) StopCoroutine(playback);
        playback = StartCoroutine(PlaySequence(Mathf.Max(0.01f, duration)));
    }

    private IEnumerator PlaySequence(float duration)
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0)
        {
            Destroy(gameObject);
            yield break;
        }

        float frameDuration = duration / frames.Length;
        for (int i = 0; i < frames.Length; i++)
        {
            spriteRenderer.sprite = frames[i];
            yield return new WaitForSeconds(frameDuration);
        }
        Destroy(gameObject);
    }
}
