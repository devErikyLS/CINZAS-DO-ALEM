using System.Collections;
using UnityEngine;

public class VidaJogador : MonoBehaviour, IDamageable
{
    [Header("Configurações de Vida")]
    [SerializeField] private int vidaMaxima = 100;
    [SerializeField] private float tempoInvencivel = 0.8f;

    [Header("Animação e Integração")]
    [SerializeField] private Animator animator;
    [SerializeField] private bool bloquearMovimentoAoTomarDano = false;

    private int vidaAtual;
    private bool estaInvencivel = false;
    private PlayerMovement playerMovement;
    private ReiniciarFase reiniciarFase;
    [SerializeField] private HUDJogador hudJogador;

    private static readonly int HashDano = Animator.StringToHash("Dano");
    private static readonly int HashMorreu = Animator.StringToHash("Morreu");

    private void Awake()
    {
        vidaAtual = vidaMaxima;
        hudJogador.AtualizarVida(vidaAtual, vidaMaxima);
        playerMovement = GetComponent<PlayerMovement>();
        reiniciarFase = GetComponent<ReiniciarFase>();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    public void TakeDamage(float quantidadeDano)
    {
        ReceberDano(Mathf.RoundToInt(quantidadeDano));
        hudJogador.AtualizarVida(vidaAtual, vidaMaxima);
    }

    public void ReceberDano(int quantidadeDano)
    {
        if (estaInvencivel || vidaAtual <= 0) return;

        vidaAtual -= quantidadeDano;
        Debug.Log($"Jogador recebeu {quantidadeDano} de dano. Vida restante: {vidaAtual}");
        hudJogador.AtualizarVida(vidaAtual, vidaMaxima);

        if (vidaAtual <= 0)
        {
            Morrer();
        }
        else
        {
            if (animator != null)
            {
                animator.SetTrigger(HashDano);
            }

            StartCoroutine(AtivarInvencibilidade());
        }
    }

    private IEnumerator AtivarInvencibilidade()
    {
        estaInvencivel = true;

        if (bloquearMovimentoAoTomarDano && playerMovement != null)
        {
            playerMovement.DefinirBloqueioMovimento(true);
        }

        yield return new WaitForSeconds(tempoInvencivel);

        if (bloquearMovimentoAoTomarDano && playerMovement != null && vidaAtual > 0)
        {
            playerMovement.DefinirBloqueioMovimento(false);
        }

        estaInvencivel = false;
    }

    private void Morrer()
    {
        estaInvencivel = false;

        if (animator != null)
        {
            hudJogador.AtualizarVida(vidaAtual, vidaMaxima);
            animator.SetBool(HashMorreu, true);
        }

        if (playerMovement != null)
        {
            playerMovement.DefinirBloqueioMovimento(true);
        }

        var dash = GetComponent<Dash>();
        if (dash != null)
        {
            dash.enabled = false;
        }

        if (reiniciarFase != null)
        {
            reiniciarFase.AtivarEstadoMorte();
        }

    }
}