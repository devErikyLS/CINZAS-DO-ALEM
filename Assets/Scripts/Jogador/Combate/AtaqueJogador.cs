using UnityEngine;
using UnityEngine.InputSystem;

public class AtaqueJogador : MonoBehaviour
{
    [Header("Configurações do Ataque")]
    [SerializeField] private Transform pontoAtaque;
    [SerializeField] private float distanciaAtaque = 0.8f;
    [SerializeField] private int dano = 25;
    [SerializeField] private float ataqueCooldown = 0.4f;
    [SerializeField] private LayerMask enemyLayers;
    [SerializeField] private bool bloquearMovimentoDuranteAtaque = false;
    [SerializeField] private float duracaoBloqueioAtaque = 0.25f;

    [Header("Direção do Ataque")]
    [SerializeField] private float offsetX = 0.7f;
    private float direcaoOlhar = 1f;

    [Header("Animação e Referências")]
    [SerializeField] private Animator animator;
    [SerializeField] private string attackTriggerName = "Atacar";

    private PlayerMovement playerMovement;
    private float proximoAtaque = 0f;
    private int hashAtaque;

    private void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        hashAtaque = Animator.StringToHash(attackTriggerName);
    }

    private void Start()
    {
        if (pontoAtaque != null)
        {
            offsetX = Mathf.Abs(pontoAtaque.localPosition.x);
            AtualizarPosicaoPontoAtaque();
        }
    }

    private void Update()
    {
        AtualizarDirecao();

        if (Time.time >= proximoAtaque)
        {
            bool mouseEsquerdo = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            bool apertouJ = Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame;

            if (mouseEsquerdo || apertouJ)
            {
                Ataque();
                proximoAtaque = Time.time + ataqueCooldown;
            }
        }
    }

    private void AtualizarDirecao()
    {
        float novaDirecao = direcaoOlhar;

        if (playerMovement != null)
        {
            novaDirecao = Mathf.Sign(playerMovement.DirecaoOlhar);
        }
        else if (Keyboard.current != null)
        {
            float movimentoX = 0f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
                movimentoX -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
                movimentoX += 1f;

            if (movimentoX > 0f) novaDirecao = 1f;
            else if (movimentoX < 0f) novaDirecao = -1f;
        }

        if (!Mathf.Approximately(novaDirecao, direcaoOlhar))
        {
            direcaoOlhar = novaDirecao;
            AtualizarPosicaoPontoAtaque();
        }
    }

    private void AtualizarPosicaoPontoAtaque()
    {
        if (pontoAtaque == null) return;

        Vector3 posLocal = pontoAtaque.localPosition;
        posLocal.x = Mathf.Abs(offsetX) * direcaoOlhar;
        pontoAtaque.localPosition = posLocal;
    }

    private void Ataque()
    {
        if (animator != null)
        {
            animator.SetTrigger(hashAtaque);
        }

        if (bloquearMovimentoDuranteAtaque && playerMovement != null)
        {
            playerMovement.DefinirBloqueioMovimento(true);
            Invoke(nameof(LiberarMovimentoAtaque), duracaoBloqueioAtaque);
        }
        AplicarDanoArea();
    }

    public void AplicarDanoArea()
    {
        if (pontoAtaque == null) return;

        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(pontoAtaque.position, distanciaAtaque, enemyLayers);

        foreach (Collider2D enemy in hitEnemies)
        {
            Debug.Log($"Acertou {enemy.name} causando {dano} de dano!");

            enemy.GetComponentInParent<Game.Combate.Vida>()?.ReceberDano(dano);
        }
    }

    private void LiberarMovimentoAtaque()
    {
        if (playerMovement != null)
        {
            playerMovement.DefinirBloqueioMovimento(false);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (pontoAtaque == null) return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(pontoAtaque.position, distanciaAtaque);
    }
}