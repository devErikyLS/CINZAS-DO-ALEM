using UnityEngine;

public class HurtboxJogador : MonoBehaviour, IDamageable
{
    private const int DanoContato = 10;
    private VidaJogador vidaJogador;

    private void Awake()
    {
        // Busca o script de vida no objeto pai (Jogador)
        vidaJogador = GetComponentInParent<VidaJogador>();
    }

    // Chamado por Minotauro, Esqueleto e projéteis que usam IDamageable
    public void TakeDamage(float amount)
    {
        if (vidaJogador == null || amount <= 0f) return;
        int danoInt = Mathf.Max(1, Mathf.RoundToInt(amount));
        vidaJogador.ReceberDano(danoInt);
    }

    private void OnTriggerEnter2D(Collider2D outro)
    {
        if (vidaJogador != null && outro.CompareTag("AtaqueInimigo"))
            vidaJogador.ReceberDano(DanoContato);
    }

    private void OnCollisionEnter2D(Collision2D colisao)
    {
        if (vidaJogador != null && (colisao.collider.CompareTag("Spikes") || colisao.otherCollider.CompareTag("Spikes")))
            vidaJogador.ReceberDano(DanoContato);
    }

    private void OnCollisionStay2D(Collision2D colisao)
    {
        if (vidaJogador != null && (colisao.collider.CompareTag("Spikes") || colisao.otherCollider.CompareTag("Spikes")))
            vidaJogador.ReceberDano(DanoContato);
    }
}
