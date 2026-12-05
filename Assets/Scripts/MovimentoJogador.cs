using UnityEngine;
using UnityEngine.InputSystem;

public class MovimentoJogador : MonoBehaviour{

private Rigidbody2D rb;
private Vector2 entradaMovimento;
private bool pulo;
private bool estaNoChao;
private bool estaCorrendo;
private float estaminaAtual;
private float proximoTempoRegen;

[SerializeField] private float velocidadeMovimento = 5f;
[SerializeField] private float forcaPulo = 7f;

[Header("Corrida e Estamina")]
    [SerializeField] private float velocidadeCorrida = 8.5f;
    [SerializeField] private float estaminaMaxima = 100f;
    [SerializeField] private float gastoEstaminaPorSegundo = 25f;
    [SerializeField] private float regenEstaminaPorSegundo = 18f;
    [SerializeField] private float tempoEsperaRegen = 0.8f;

[Header("Ground Check")]
    [SerializeField] private Transform checagemChao;
    [SerializeField] private float raioDeChecagemChao = 0.15f;
    [SerializeField] private LayerMask layerChao;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        estaminaAtual = estaminaMaxima;
    }

    void Update()
    {
        movimentoPlayer();
        checarChao();
        var tecla = Keyboard.current;
        if (tecla != null && tecla.spaceKey.wasPressedThisFrame && estaNoChao)
        {
            pulo = true;
        }

        atualizarCorrida();
        atualizarEstamina();
    }

    private void FixedUpdate()
    {
        if (rb == null) return;

        float verticalVelocity = rb.linearVelocity.y;

        if (pulo)
        {
            verticalVelocity = forcaPulo;
            pulo = false;
        }

        rb.linearVelocity = new Vector2(entradaMovimento.x * velocidadeMovimento, verticalVelocity);
        
        float velocidadeAtual = estaCorrendo ? velocidadeCorrida : velocidadeMovimento;
        rb.linearVelocity = new Vector2(entradaMovimento.x * velocidadeAtual, verticalVelocity);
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

        if(tecla.aKey.isPressed || tecla.leftArrowKey.isPressed)
        {
            entradaMovimento.x = -1;
        }

        if(tecla.dKey.isPressed || tecla.rightArrowKey.isPressed)
        {
            entradaMovimento.x = 1;
        }

        entradaMovimento.Normalize();
    }

    private void atualizarCorrida()
    {
        var tecla = Keyboard.current;
        bool querCorrer = tecla != null && tecla.leftShiftKey.isPressed;

        estaCorrendo = querCorrer && estaNoChao && entradaMovimento.x != 0f && estaminaAtual > 0f;
    }

    private void atualizarEstamina()
    {
        if (estaCorrendo)
        {
            estaminaAtual -= gastoEstaminaPorSegundo * Time.deltaTime;
            estaminaAtual = Mathf.Clamp(estaminaAtual, 0f, estaminaMaxima);
            proximoTempoRegen = Time.time + tempoEsperaRegen;
        }
        else if (Time.time >= proximoTempoRegen && estaminaAtual < estaminaMaxima)
        {
            estaminaAtual += regenEstaminaPorSegundo * Time.deltaTime;
            estaminaAtual = Mathf.Clamp(estaminaAtual, 0f, estaminaMaxima);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (checagemChao == null) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(checagemChao.position, raioDeChecagemChao);
    }
}
