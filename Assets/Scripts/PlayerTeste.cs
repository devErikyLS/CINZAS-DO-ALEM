using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerTeste : MonoBehaviour
{
    [Header("Movimento")]
    public float velocidade = 6f;
    public float forcaPulo = 12f;

    [Header("Gravidade do Pulo")]
    public float multiplicadorQueda = 2.5f;     
    public float multiplicadorPuloCurto = 2f;    
    public float velocidadeMaxQueda = -20f;      

    [Header("Deteção de Chão")]
    public Transform checarChao;
    public float raioChao = 0.2f;
    public LayerMask camadaChao;

    private Rigidbody2D rb;
    private float inputHorizontal;
    private bool noChao;
    private bool pediuPulo;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        inputHorizontal = Input.GetAxisRaw("Horizontal");

        if (checarChao != null)
            noChao = Physics2D.OverlapCircle(checarChao.position, raioChao, camadaChao);

        if (Input.GetButtonDown("Jump") && noChao)
            pediuPulo = true;
    }

    void FixedUpdate()
    {
        rb.linearVelocity = new Vector2(inputHorizontal * velocidade, rb.linearVelocity.y);

        if (pediuPulo)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, forcaPulo);
            pediuPulo = false;
        }

        if (rb.linearVelocity.y < 0)
        {
            rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (multiplicadorQueda - 1) * Time.fixedDeltaTime;
        }
        else if (rb.linearVelocity.y > 0 && !Input.GetButton("Jump"))
        {
            rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (multiplicadorPuloCurto - 1) * Time.fixedDeltaTime;
        }

        if (rb.linearVelocity.y < velocidadeMaxQueda)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, velocidadeMaxQueda);
    }

    void OnDrawGizmosSelected()
    {
        if (checarChao == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(checarChao.position, raioChao);
    }
}