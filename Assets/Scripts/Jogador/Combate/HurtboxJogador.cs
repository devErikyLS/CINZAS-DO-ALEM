using UnityEngine;

public class HurtboxJogador : MonoBehaviour
{
    private VidaJogador vidaJogador;

    private void Awake()
    {
        // Busca o script de vida no objeto pai (Jogador)
        vidaJogador = GetComponentInParent<VidaJogador>();
    }

    // Use OnTriggerEnter(Collider outro) se o jogo for 3D
    private void OnTriggerEnter2D(Collider2D outro)
    {
        // Verifica se o objeto que encostou é um ataque de inimigo
        if (outro.CompareTag("AtaqueInimigo"))
        {
            // Exemplo: se o ataque do inimigo tiver um script com o valor do dano
            if (outro.TryGetComponent<AtaqueInimigoTeste>(out var ataque))
            {
                vidaJogador.ReceberDano(ataque.dano);
            }
            else
            {
                // Dano padrão caso o objeto seja apenas um espinho ou armadilha sem script
                vidaJogador.ReceberDano(10);
            }
        }
    }
}