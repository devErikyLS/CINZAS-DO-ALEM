using UnityEngine;
using UnityEngine.InputSystem;

public class AtaqueJogador : MonoBehaviour{

    [Header("Configurações do Ataque")]
    [SerializeField] private Transform pontoAtaque;
    [SerializeField] private float distanciaAtaque = 0.8f;
    [SerializeField] private int dano = 25;
    [SerializeField] private float ataqueCooldown = 0.4f;
    [SerializeField] private LayerMask enemyLayers;

    [Header("Direção do Ataque")]
    [SerializeField] private float offsetX = 0.7f;
    private int direcaoOlhar = 1;

    [Header("Animação e Referências")]
    [SerializeField] private Animator animator;
    [SerializeField] private string attackTriggerName = "Attack";

    private float proximoAtaque = 0f;

    void Start()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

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
        if (Keyboard.current == null) return;

        float movimentoX = 0f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
            movimentoX -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
            movimentoX += 1f;

        if (movimentoX > 0f && direcaoOlhar != 1)
        {
            direcaoOlhar = 1;
            AtualizarPosicaoPontoAtaque();
        }
        else if (movimentoX < 0f && direcaoOlhar != -1)
        {
            direcaoOlhar = -1;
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
            animator.SetTrigger(attackTriggerName);
        }

        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(pontoAtaque.position, distanciaAtaque, enemyLayers);

        foreach (Collider2D enemy in hitEnemies)
        {
            Debug.Log($"Acertou {enemy.name} causando {dano} de dano!");
            enemy.GetComponent<Teste>()?.TakeDamage(dano);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (pontoAtaque == null) return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(pontoAtaque.position, distanciaAtaque);
    }
}
