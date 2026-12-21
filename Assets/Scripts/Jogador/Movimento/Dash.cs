using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(PlayerMovement))]
public class Dash : MonoBehaviour
{
    [Header("Configurações do Dash")]
    [SerializeField] private float velocidadeDash = 18f;
    [SerializeField] private float duracaoDash = 0.16f;
    [SerializeField] private float cooldownDash = 0.5f;
    [SerializeField] private float custoEstamina = 25f;
    [SerializeField] private Key teclaDash = Key.K;

    [Header("Física e Ar")]
    [SerializeField] private bool desativarGravidadeNoDash = true;
    [SerializeField] private bool permitirDashNoAr = true;
    [SerializeField] private float fatorVelocidadeAoTerminar = 0.4f;

    [Header("Animação")]
    [SerializeField] private Animator animator;

    private Rigidbody2D rb;
    private PlayerMovement playerMovement;

    private float gravidadeOriginal;
    private float tempoRestanteDash;
    private float proximoDashDisponivel;
    private float direcaoDash = 1f;
    private bool estaDandoDash;
    [SerializeField] private HUDJogador hudJogador;

    private static readonly int HashEstaDandoDash = Animator.StringToHash("EstaDandoDash");

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerMovement = GetComponent<PlayerMovement>();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (rb != null)
        {
            gravidadeOriginal = rb.gravityScale;
        }
    }

    private void Update()
    {
        var tecla = Keyboard.current;
        if (tecla == null) return;

        bool apertouDash = tecla[teclaDash].wasPressedThisFrame;
        if (apertouDash && PodeDarDash())
        {
            IniciarDash();
        }
    }

    private void FixedUpdate()
    {
        if (!estaDandoDash || rb == null)
            return;

        tempoRestanteDash -= Time.fixedDeltaTime;
        float velocidadeY = desativarGravidadeNoDash ? 0f : rb.linearVelocity.y;
        rb.linearVelocity = new Vector2(direcaoDash * velocidadeDash, velocidadeY);

        if (tempoRestanteDash <= 0f)
        {
            FinalizarDash();
        }
    }

    private bool PodeDarDash()
    {
        if (estaDandoDash || Time.time < proximoDashDisponivel)
            return false;

        if (!permitirDashNoAr && !playerMovement.EstaNoChao)
            return false;

        return playerMovement.TemEstaminaSuficiente(custoEstamina);
    }

    private void IniciarDash()
    {
        if (!playerMovement.ConsumirEstamina(custoEstamina))
            return;

        direcaoDash = playerMovement.EntradaHorizontal != 0f
            ? Mathf.Sign(playerMovement.EntradaHorizontal)
            : playerMovement.DirecaoOlhar;

        estaDandoDash = true;
        tempoRestanteDash = duracaoDash;
        proximoDashDisponivel = Time.time + cooldownDash;

        playerMovement.DefinirBloqueioMovimento(true);

        if (animator != null)
        {
            animator.SetBool(HashEstaDandoDash, true);
    
        }

        if (desativarGravidadeNoDash && rb != null)
        {
            rb.gravityScale = 0f;
        }

        if (rb != null)
        {
            rb.linearVelocity = new Vector2(direcaoDash * velocidadeDash, 0f);
        }
    }

    private void FinalizarDash()
    {
        estaDandoDash = false;
        playerMovement.DefinirBloqueioMovimento(false);

        if (animator != null)
        {
            animator.SetBool(HashEstaDandoDash, false);
        }

        if (rb != null)
        {
            rb.gravityScale = gravidadeOriginal;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x * fatorVelocidadeAoTerminar, rb.linearVelocity.y);
        }
    }
}