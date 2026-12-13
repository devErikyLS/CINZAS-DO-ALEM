using UnityEngine;

/// <summary>IA terrestre de longo alcance para o inimigo Arch Demon.</summary>
[RequireComponent(typeof(Rigidbody2D))]
public class ArchDemonController : MonoBehaviour
{
    private enum State { Patrol, Approach, Retreat, Prepare, Recover }

    [Header("Percepção do jogador")]
    [SerializeField] private Transform player;
    [SerializeField] private string playerTag = "Player";
    [Tooltip("Raio em unidades do jogo para a maga notar o jogador.")]
    [SerializeField, Min(0.1f)] private float detectionRange = 9f;
    [Tooltip("Distância além da qual ela perde o jogador; deixe maior que o alcance de percepção.")]
    [SerializeField, Min(0.1f)] private float loseTargetRange = 13f;

    [Header("Movimentação terrestre")]
    [SerializeField, Min(0f)] private float moveSpeed = 2f;
    [SerializeField, Min(0f)] private float patrolRadius = 2f;
    [SerializeField, Min(0f)] private float preferredDistance = 5f;
    [SerializeField, Min(0f)] private float distanceTolerance = 0.6f;
    [SerializeField] private bool startsFacingRight = true;

    [Header("Ataque mágico")]
    [SerializeField] private ArchDemonProjectile projectilePrefab;
    [SerializeField] private Transform projectileSpawnPoint;
    [SerializeField] private ArchDemonSpriteSequence preparationEffectPrefab;
    [SerializeField, Min(0.1f)] private float projectileSpeed = 7f;
    [SerializeField, Min(0f)] private float projectileDamage = 10f;
    [SerializeField, Min(0.1f)] private float projectileMaxDistance = 12f;
    [SerializeField, Min(0f)] private float preparationTime = 0.8f;
    [SerializeField, Min(0f)] private float recoveryTime = 1.2f;

    private Rigidbody2D body;
    private State state;
    private Vector2 homePosition;
    private float stateTimer;
    private bool facingRight;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.freezeRotation = true;
        body.gravityScale = Mathf.Max(body.gravityScale, 1f);
        homePosition = body.position;
        facingRight = startsFacingRight;
        SetFacing(facingRight);
    }

    private void Start()
    {
        if (player == null) FindPlayer();
    }

    private void Update()
    {
        if (player == null) FindPlayer();
        if (player == null)
        {
            if (state != State.Patrol) state = State.Patrol;
            return;
        }

        float perceptionDistance = Vector2.Distance(player.position, transform.position);
        float horizontalDistance = Mathf.Abs(player.position.x - transform.position.x);
        if (state == State.Patrol && perceptionDistance <= detectionRange) state = State.Approach;
        else if (state != State.Patrol && perceptionDistance > loseTargetRange) state = State.Patrol;

        if (state == State.Approach || state == State.Retreat)
        {
            if (horizontalDistance < preferredDistance - distanceTolerance) state = State.Retreat;
            else if (horizontalDistance <= preferredDistance + distanceTolerance && horizontalDistance >= preferredDistance - distanceTolerance)
                BeginPreparation();
            else if (state == State.Retreat)
                state = perceptionDistance > loseTargetRange ? State.Patrol : State.Approach;
        }

        if (state == State.Prepare)
        {
            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f) ReleaseAttackProjectile();
        }
        else if (state == State.Recover)
        {
            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
            {
                state = State.Approach;
            }
        }
    }

    private void FixedUpdate()
    {
        float horizontal = 0f;
        if (player == null || state == State.Patrol)
        {
            float patrolOffset = body.position.x - homePosition.x;
            if (patrolRadius > 0f && Mathf.Abs(patrolOffset) >= patrolRadius)
                facingRight = patrolOffset < 0f;
            horizontal = patrolRadius > 0f ? (facingRight ? 1f : -1f) : 0f;
        }
        else if (state == State.Approach || state == State.Retreat)
        {
            float delta = player.position.x - transform.position.x;
            float distance = Mathf.Abs(delta);
            facingRight = delta >= 0f;
            if (state == State.Approach && distance > preferredDistance + distanceTolerance)
                horizontal = facingRight ? 1f : -1f;
            else if (state == State.Retreat && distance < preferredDistance)
                horizontal = facingRight ? -1f : 1f;
        }

        SetFacing(facingRight);
        body.linearVelocity = new Vector2(horizontal * moveSpeed, body.linearVelocity.y);
    }

    private void BeginPreparation()
    {
        state = State.Prepare;
        stateTimer = preparationTime;
        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);

        if (preparationEffectPrefab != null)
        {
            ArchDemonSpriteSequence effect = Instantiate(preparationEffectPrefab, transform);
            effect.transform.localPosition = new Vector3(0.34f, 0.16f, -0.05f);
            effect.transform.localRotation = Quaternion.identity;
            effect.Play(preparationTime);
        }
    }

    private void ReleaseAttackProjectile()
    {
        if (player == null) { state = State.Patrol; return; }
        Vector2 origin = projectileSpawnPoint != null ? projectileSpawnPoint.position : transform.position;
        Vector2 direction = ((Vector2)player.position - origin).normalized;
        ArchDemonProjectile projectile = projectilePrefab != null
            ? Instantiate(projectilePrefab, origin, Quaternion.identity)
            : CreateRuntimeProjectile(origin);
        projectile.Launch(direction, projectileSpeed, projectileDamage, projectileMaxDistance, playerTag);
        state = State.Recover;
        stateTimer = recoveryTime;
    }

    private ArchDemonProjectile CreateRuntimeProjectile(Vector2 position)
    {
        GameObject shot = new GameObject("Arch Demon Magic Projectile");
        shot.transform.position = position;
        shot.AddComponent<CircleCollider2D>().radius = 0.22f;
        shot.AddComponent<Rigidbody2D>();
        return shot.AddComponent<ArchDemonProjectile>();
    }

    private void FindPlayer()
    {
        if (string.IsNullOrWhiteSpace(playerTag)) return;
        try
        {
            GameObject found = GameObject.FindGameObjectWithTag(playerTag);
            if (found != null) player = found.transform;
        }
        catch (UnityException) { /* Tag ainda não cadastrada: atribua o alvo pelo Inspector. */ }
    }

    private void SetFacing(bool right)
    {
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (right ? 1f : -1f);
        transform.localScale = scale;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.15f, 0.9f);
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = new Color(1f, 0.35f, 0.25f, 0.45f);
        Gizmos.DrawWireSphere(transform.position, loseTargetRange);
    }

}
