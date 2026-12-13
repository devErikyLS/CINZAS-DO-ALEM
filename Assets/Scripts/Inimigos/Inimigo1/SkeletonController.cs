using UnityEngine;

/// <summary>IA terrestre do Esqueleto: patrulha, persegue e golpeia com o machado.</summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public sealed class SkeletonController : MonoBehaviour
{
    private enum State { Patrol, Chase, Attack, Recover }

    [Header("Alvo e percepção")]
    [SerializeField] private Transform player;
    [SerializeField] private string playerTag = "Player";
    [SerializeField, Min(0f)] private float detectionRange = 7f;
    [SerializeField, Min(0f)] private float loseTargetRange = 10f;

    [Header("Movimento no chão")]
    [SerializeField, Min(0f)] private float moveSpeed = 2.2f;
    [SerializeField, Min(0f)] private float patrolRadius = 1.5f;
    [SerializeField, Min(0f)] private float attackRange = 1.15f;
    [SerializeField, Min(0f)] private float stopBuffer = 0.12f;
    [SerializeField] private bool startsFacingRight = false;

    [Header("Golpe de machado")]
    [SerializeField, Min(0f)] private float damage = 15f;
    [SerializeField, Min(0f)] private float attackWindup = 0.65f;
    [SerializeField, Min(0f)] private float attackFollowThrough = 0.85f;
    [SerializeField, Min(0f)] private float recoveryTime = 0.75f;
    [SerializeField] private Vector2 hitboxOffset = new Vector2(0.48f, 0.32f);
    [SerializeField] private Vector2 hitboxSize = new Vector2(0.8f, 0.65f);
    [SerializeField] private LayerMask hitLayers = ~0;

    [Header("Componentes")]
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer spriteRenderer;

    private static readonly int MovingHash = Animator.StringToHash("Moving");
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private Rigidbody2D body;
    private State state;
    private Vector2 homePosition;
    private float stateTimer;
    private bool facingRight;
    private bool hitApplied;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.freezeRotation = true;
        homePosition = body.position;
        facingRight = startsFacingRight;
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        SetFacing(facingRight);
    }

    private void Start()
    {
        FindPlayer();
    }

    private void Update()
    {
        if (player == null) FindPlayer();
        if (player == null)
        {
            if (state != State.Attack && state != State.Recover) state = State.Patrol;
            return;
        }

        float distance = Mathf.Abs(player.position.x - transform.position.x);
        if (state == State.Patrol && distance <= detectionRange) state = State.Chase;
        else if (state != State.Patrol && distance > loseTargetRange && state != State.Attack && state != State.Recover)
        {
            state = State.Patrol;
        }

        if (state == State.Chase && distance <= attackRange + stopBuffer)
            BeginAttack();

        if (state == State.Attack)
        {
            stateTimer -= Time.deltaTime;
            if (!hitApplied && stateTimer <= attackFollowThrough)
                AnimationEvent_DealMeleeDamage();
            if (stateTimer <= 0f)
            {
                state = State.Recover;
                stateTimer = recoveryTime;
            }
        }
        else if (state == State.Recover)
        {
            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
                state = distance > loseTargetRange ? State.Patrol : State.Chase;
        }
    }

    private void FixedUpdate()
    {
        float horizontal = 0f;
        if (state == State.Patrol && patrolRadius > 0f)
        {
            float offset = body.position.x - homePosition.x;
            if (offset >= patrolRadius) facingRight = false;
            else if (offset <= -patrolRadius) facingRight = true;
            horizontal = facingRight ? 1f : -1f;
        }
        else if (state == State.Chase && player != null)
        {
            float delta = player.position.x - transform.position.x;
            facingRight = delta >= 0f;
            if (Mathf.Abs(delta) > attackRange - stopBuffer)
                horizontal = facingRight ? 1f : -1f;
        }

        SetFacing(facingRight);
        body.linearVelocity = new Vector2(horizontal * moveSpeed, body.linearVelocity.y);
        if (animator != null) animator.SetBool(MovingHash, Mathf.Abs(horizontal) > 0.01f);
    }

    private void BeginAttack()
    {
        state = State.Attack;
        stateTimer = attackWindup + attackFollowThrough;
        hitApplied = false;
        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        if (player != null) facingRight = player.position.x >= transform.position.x;
        SetFacing(facingRight);
        if (animator != null) animator.SetTrigger(AttackHash);
    }

    /// <summary>Animation Event opcional no quadro em que o machado acerta.</summary>
    public void AnimationEvent_DealMeleeDamage()
    {
        if (state != State.Attack || hitApplied) return;
        hitApplied = true;
        Vector2 center = (Vector2)transform.position + new Vector2(facingRight ? hitboxOffset.x : -hitboxOffset.x, hitboxOffset.y);
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, hitboxSize, 0f, hitLayers);
        foreach (Collider2D hit in hits)
        {
            if (hit == null || hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
            if (!IsPlayer(hit)) continue;

            IDamageable damageable = FindDamageable(hit);
            if (damageable != null) damageable.TakeDamage(damage);
            else hit.SendMessageUpwards("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
            break;
        }
    }

    private bool IsPlayer(Collider2D hit)
    {
        Transform root = hit.attachedRigidbody ? hit.attachedRigidbody.transform : hit.transform;
        try
        {
            for (Transform current = root; current != null; current = current.parent)
                if (current.CompareTag(playerTag)) return true;
        }
        catch (UnityException) { /* Tag opcional; o alvo atribuído no Inspector continua válido. */ }
        return player != null && (hit.transform == player || hit.transform.IsChildOf(player));
    }

    private static IDamageable FindDamageable(Collider2D hit)
    {
        MonoBehaviour[] components = hit.GetComponentsInParent<MonoBehaviour>();
        foreach (MonoBehaviour component in components)
            if (component is IDamageable damageable) return damageable;
        return null;
    }

    private void FindPlayer()
    {
        if (string.IsNullOrWhiteSpace(playerTag)) return;
        try
        {
            GameObject found = GameObject.FindGameObjectWithTag(playerTag);
            if (found != null) player = found.transform;
        }
        catch (UnityException) { /* Cadastre a tag Player ou arraste o alvo no Inspector. */ }
    }

    private void SetFacing(bool right)
    {
        if (spriteRenderer != null) spriteRenderer.flipX = !right;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red;
        Vector2 center = (Vector2)transform.position + new Vector2(facingRight ? hitboxOffset.x : -hitboxOffset.x, hitboxOffset.y);
        Gizmos.DrawWireCube(center, hitboxSize);
    }
}
