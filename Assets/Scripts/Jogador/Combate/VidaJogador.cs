using System.Collections;
using Game.Combate;
using UnityEngine;

public class VidaJogador : MonoBehaviour, IDamageable
{
    [Header("Configurações de Vida")]
    [SerializeField] private int vidaMaxima = 100;
    [SerializeField] private float tempoInvencivel = 0.8f;

    [Header("Animação e Integração")]
    [SerializeField] private Animator animator;
    [SerializeField] private bool bloquearMovimentoAoTomarDano = false;
    [SerializeField] private ParryJogador parryJogador;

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
        playerMovement = GetComponent<PlayerMovement>();
        reiniciarFase = GetComponent<ReiniciarFase>();

        if (parryJogador == null)
        {
            parryJogador = GetComponent<ParryJogador>();
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        AtualizarHUDVida();
    }

    public void TakeDamage(float quantidadeDano)
    {
        ReceberDano(Mathf.RoundToInt(quantidadeDano));
    }

    public void ReceberDano(int quantidadeDano)
    {
        if (estaInvencivel || vidaAtual <= 0 || quantidadeDano <= 0) return;

        if (parryJogador != null && parryJogador.TentarApararDano())
        {
            Debug.Log("Parry bem-sucedido! Dano cancelado.");
            return;
        }

        vidaAtual = Mathf.Max(0, vidaAtual - quantidadeDano);
        Debug.Log($"Jogador recebeu {quantidadeDano} de dano. Vida restante: {vidaAtual}");
        AtualizarHUDVida();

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

    private void AtualizarHUDVida()
    {
        if (hudJogador != null)
        {
            hudJogador.AtualizarVida(vidaAtual, vidaMaxima);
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
        AtualizarHUDVida();

        if (animator != null)
        {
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