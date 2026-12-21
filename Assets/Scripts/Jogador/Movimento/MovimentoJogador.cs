using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    private Rigidbody2D rb;
    private Vector2 entradaMovimento;
    private bool pulo;
    private bool estaNoChao;
    private bool estaCorrendo;
    private bool movimentoBloqueado;
    private float estaminaAtual;
    private float proximoTempoRegen;
    private float direcaoOlhar = 1f;

    AudioManager audioManager;

    [SerializeField] private float velocidadeMovimento = 5f;
    [SerializeField] private float forcaPulo = 7f;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator animator;

    [Header("Corrida e Estamina")]
    [SerializeField] private float velocidadeCorrida = 8.5f;
    [SerializeField] private float estaminaMaxima = 100f;
    [SerializeField] private float gastoEstaminaPorSegundo = 25f;
    [SerializeField] private float regenEstaminaPorSegundo = 18f;
    [SerializeField] private float tempoEsperaRegen = 0.8f;
    [SerializeField] private HUDJogador hudJogador;

    [Header("Ground Check")]
    [SerializeField] private Transform checagemChao;
    [SerializeField] private float raioDeChecagemChao = 0.15f;
    [SerializeField] private LayerMask layerChao;
    
    private static readonly int HashVelocidade = Animator.StringToHash("Velocidade");
    private static readonly int HashEstaCorrendo = Animator.StringToHash("EstaCorrendo");
    private static readonly int HashNoChao = Animator.StringToHash("NoChao");
    private static readonly int HashVelocidadeY = Animator.StringToHash("VelocidadeY");
    private static readonly int HashPulou = Animator.StringToHash("Pulou");

    public float DirecaoOlhar => direcaoOlhar;
    public bool EstaNoChao => estaNoChao;
    public float EntradaHorizontal => entradaMovimento.x;

    private void Awake()
    {
        audioManager = GameObject.FindGameObjectWithTag("Audio")?.GetComponent<AudioManager>();
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        estaminaAtual = estaminaMaxima;

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    void Update()
    {
        checarChao();

        if (movimentoBloqueado)
        {
            estaCorrendo = false;
            atualizarEstamina();
            return;
        }

        movimentoPlayer();

        var tecla = Keyboard.current;
        if (tecla != null && tecla.spaceKey.wasPressedThisFrame && estaNoChao)
        {
            pulo = true;
            if (animator != null)
            {
                animator.SetTrigger(HashPulou);
            }
            audioManager.PlaySFX(audioManager.pulo);
        }

        atualizarCorrida();
        atualizarEstamina();
        atualizarAnimacoes();
    }

    private void FixedUpdate()
    {
        if (rb == null || movimentoBloqueado) return;

        float verticalVelocity = rb.linearVelocity.y;

        if (pulo)
        {
            verticalVelocity = forcaPulo;
            pulo = false;
        }

        float velocidadeAtual = estaCorrendo ? velocidadeCorrida : velocidadeMovimento;
        rb.linearVelocity = new Vector2(entradaMovimento.x * velocidadeAtual, verticalVelocity);
    }

    private void atualizarAnimacoes()
    {
        if (animator == null) return;

        float velocidadeHorizontal = movimentoBloqueado ? 0f : Mathf.Abs(entradaMovimento.x);
        float velocidadeVertical = rb != null ? rb.linearVelocity.y : 0f;

        animator.SetFloat(HashVelocidade, velocidadeHorizontal);
        animator.SetBool(HashEstaCorrendo, estaCorrendo);
        animator.SetBool(HashNoChao, estaNoChao);
        animator.SetFloat(HashVelocidadeY, velocidadeVertical);

    }

    private void checarChao()
    {
        if (checagemChao == null)
        {
            estaNoChao = false;
            return;
        }

        estaNoChao = Physics2D.OverlapCircle(checagemChao.position, raioDeChecagemChao, layerChao);
    }

    private void movimentoPlayer()
    {
        entradaMovimento = Vector2.zero;
        var tecla = Keyboard.current;
        if (tecla == null) return;

        if (tecla.aKey.isPressed || tecla.leftArrowKey.isPressed)
        {
            entradaMovimento.x = -1f;
            direcaoOlhar = -1f;
            FlipXTool(true);
        }

        if (tecla.dKey.isPressed || tecla.rightArrowKey.isPressed)
        {
            entradaMovimento.x = 1f;
            direcaoOlhar = 1f;
            FlipXTool(false);
        }

        entradaMovimento.Normalize();
    }

    private void FlipXTool(bool flip)
    {
        if (spriteRenderer == null) return;
        spriteRenderer.flipX = flip;
    }

    private void atualizarCorrida()
    {
        var tecla = Keyboard.current;
        bool querCorrer = tecla != null && tecla.leftShiftKey.isPressed;

        estaCorrendo = querCorrer && estaNoChao && entradaMovimento.x != 0f && estaminaAtual > 0f;
        hudJogador.AtualizarEstamina(estaminaAtual, estaminaMaxima);
    }

    private void atualizarEstamina()
    {
        if (estaCorrendo || movimentoBloqueado)
        {
            estaminaAtual -= gastoEstaminaPorSegundo * Time.deltaTime;
            estaminaAtual = Mathf.Clamp(estaminaAtual, 0f, estaminaMaxima);
            proximoTempoRegen = Time.time + tempoEsperaRegen;
            return;
        }

        if (Time.time >= proximoTempoRegen && estaminaAtual < estaminaMaxima)
        {
            estaminaAtual += regenEstaminaPorSegundo * Time.deltaTime;
            estaminaAtual = Mathf.Clamp(estaminaAtual, 0f, estaminaMaxima);
        }
        hudJogador.AtualizarEstamina(estaminaAtual, estaminaMaxima);
    }

    public bool TemEstaminaSuficiente(float custo)
    {
        return estaminaAtual >= custo;
    }

    public bool ConsumirEstamina(float custo)
    {
        if (estaminaAtual < custo)
            return false;

        estaminaAtual -= custo;
        estaminaAtual = Mathf.Clamp(estaminaAtual, 0f, estaminaMaxima);
        proximoTempoRegen = Time.time + tempoEsperaRegen;
        hudJogador.AtualizarEstamina(estaminaAtual, estaminaMaxima);
        return true;
    }

    public void DefinirBloqueioMovimento(bool bloqueado)
    {
        movimentoBloqueado = bloqueado;
        if (bloqueado)
        {
            pulo = false;
            entradaMovimento = Vector2.zero;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (checagemChao == null) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(checagemChao.position, raioDeChecagemChao);
    }
}