using UnityEngine;

public class HurtboxJogador : MonoBehaviour, IDamageable
{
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
        if (vidaJogador == null) return;

        // Verifica se o objeto que encostou é um ataque de inimigo
        if (outro.CompareTag("AtaqueInimigo"))
        {
            // IDamageable não expõe o valor do dano como uma propriedade.
            // Dano padrão para espinhos, armadilhas e colisões sem configuração específica.
            vidaJogador.ReceberDano(10);
        }
    }
}