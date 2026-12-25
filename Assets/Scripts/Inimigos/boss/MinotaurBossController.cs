using System.Collections;
using UnityEngine;

/// <summary>IA e ataques do chefe minotauro para arenas 2D.</summary>
[RequireComponent(typeof(Rigidbody2D))]
public sealed class MinotaurBossController : MonoBehaviour
{
    private enum State { Idle, Chase, HammerWindup, HammerRecovery, ChargeWindup, Charging, ChargeRecovery, Casting, MagicRecovery, Dead }

    private static readonly int IsMoving = Animator.StringToHash("IsMoving");
    private static readonly int IsDead = Animator.StringToHash("IsDead");
    private static readonly int Attack = Animator.StringToHash("Attack");
    private static readonly int Charge = Animator.StringToHash("Charge");
    private static readonly int Cast = Animator.StringToHash("Cast");

    [Header("Alvo e movimento")]
    [SerializeField] private Transform player;
    [SerializeField] private string playerTag = "Player";
    [SerializeField, Min(0f)] private float detectionRange = 12f;
    [SerializeField, Min(0f)] private float moveSpeed = 1.8f;
    [SerializeField, Min(0f)] private float preferredDistance = 2.1f;
    [SerializeField] private bool startsFacingRight = true;

    [Header("Limites da arena (opcional)")]
    [SerializeField] private Transform ledgeCheck;
    [SerializeField, Min(0.05f)] private float ledgeCheckDistance = 0.6f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private bool useArenaBoundsX = false;
    [SerializeField] private float minArenaX = -10f;
    [SerializeField] private float maxArenaX = 10f;

    [Header("Golpe de martelo")]
    [SerializeField, Min(0f)] private float hammerWindup = 0.38f;
    [SerializeField, Min(0f)] private float hammerRecovery = 0.9f;
    [SerializeField, Min(0f)] private float hammerDamage = 28f;
    [SerializeField] private Vector2 hammerHitbox = new Vector2(2.9f, 1.15f);

    [Header("Investida")]
    [SerializeField, Min(0f)] private float chargeWindup = 0.45f;
    [SerializeField, Min(0.1f)] private float chargeSpeed = 8f;
    [SerializeField, Min(0.1f)] private float chargeDistance = 4.8f;
    [SerializeField, Min(0f)] private float chargeDamage = 22f;
    [SerializeField, Min(0f)] private float chargeRecovery = 1.1f;
    [SerializeField, Min(0.1f)] private float chargeHitRadius = 0.9f;

    [Header("Chuva de magia")]
    [SerializeField, Min(1)] private int magicProjectileCount = 5;
    [SerializeField, Min(0.1f)] private float magicWarningTime = 0.65f;
    [SerializeField, Min(0f)] private float magicDamage = 18f;
    [SerializeField, Min(0.1f)] private float magicAreaRadius = 0.95f;
    [SerializeField, Min(0f)] private float magicRecovery = 1.25f;
    [SerializeField, Min(0f)] private float timeBetweenAttacks = 0.45f;
    [SerializeField] private Vector2 magicScatter = new Vector2(4.2f, 1.2f);

    private Rigidbody2D body;
    private Animator animator;
    private SpriteRenderer visual;
    private ContactFilter2D groundFilter;
    private State state;
    private bool facingRight;
    private float homeX;
    private int attacksSinceMagic;
    private bool playerHitByCharge;
    private Coroutine attackRoutine;
    private Coroutine deathRoutine;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        visual = GetComponentInChildren<SpriteRenderer>();
        animator = visual != null ? visual.GetComponent<Animator>() : GetComponentInChildren<Animator>();
        groundFilter = new ContactFilter2D { useTriggers = false };
        groundFilter.SetNormalAngle(45f, 135f);
        body.freezeRotation = true;
        body.gravityScale = Mathf.Max(1f, body.gravityScale);

        Game.Combate.Vida health = GetComponent<Game.Combate.Vida>();
        if (health != null) health.Morreu += Morrer;

        homeX = body.position.x;
        facingRight = startsFacingRight;
        SetFacing(facingRight);
        state = State.Idle;
    }

    private void Start()
    {
        if (player == null) FindPlayer();
    }

    private void Update()
    {
        if (state == State.Dead) return;
        if (player == null) FindPlayer();

        if (player == null)
        {
            if (attackRoutine == null) state = State.Idle;
            SetMoving(false);
            return;
        }

        float distance = Vector2.Distance(player.position, transform.position);

        // SÃ³ ativa/persegue quando o jogador entrar no detectionRange
        if (attackRoutine == null)
        {
            if (distance > detectionRange)
            {
                state = State.Idle;
                SetMoving(false);
                return;
            }

            if (state == State.Idle)
            {
                state = State.Chase;
            }
        }

        if (state == State.Chase && distance <= detectionRange && attackRoutine == null)
        {
            if (attacksSinceMagic >= 2)
            {
                attacksSinceMagic = 0;
                attackRoutine = StartCoroutine(CastMagicSequence());
            }
            else if (Mathf.Abs(player.position.x - transform.position.x) <= preferredDistance + 0.8f)
            {
                attacksSinceMagic++;
                attackRoutine = StartCoroutine((attacksSinceMagic % 2 == 1) ? HammerSequence() : ChargeSequence());
            }
        }
    }

    private void FixedUpdate()
    {
        if (state == State.Dead || state == State.Idle)
        {
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            SetMoving(false);
            return;
        }

        if (state != State.Chase)
        {
            float vx = 0f;
            if (state == State.Charging)
            {
                float dir = facingRight ? 1f : -1f;
                if (CanMoveHorizontally(dir, chargeSpeed))
                    vx = dir * chargeSpeed;
            }
            body.linearVelocity = new Vector2(vx, body.linearVelocity.y);
            SetMoving(state == State.Charging && Mathf.Abs(vx) > 0.01f);
            return;
        }

        if (player == null)
        {
            state = State.Idle;
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            SetMoving(false);
            return;
        }

        float delta = player.position.x - transform.position.x;
        facingRight = delta >= 0f;
        SetFacing(facingRight);

        float move = Mathf.Abs(delta) > preferredDistance ? Mathf.Sign(delta) : 0f;
        if (Mathf.Abs(move) > 0.01f && !CanMoveHorizontally(move, moveSpeed))
        {
            move = 0f;
        }

        body.linearVelocity = new Vector2(move * moveSpeed, body.linearVelocity.y);
        SetMoving(move != 0f);
    }

    private bool CanMoveHorizontally(float dirX, float speed)
    {
        float nextX = body.position.x + Mathf.Sign(dirX) * speed * Time.fixedDeltaTime;

        if (useArenaBoundsX && (nextX < minArenaX || nextX > maxArenaX))
            return false;

        if (ledgeCheck != null && groundLayer.value != 0)
        {
            float sign = Mathf.Sign(dirX);
            float localOffsetX = Mathf.Abs(ledgeCheck.localPosition.x) * sign;
            Vector2 checkOrigin = new Vector2(transform.position.x + localOffsetX, ledgeCheck.position.y);
            RaycastHit2D hit = Physics2D.Raycast(checkOrigin, Vector2.down, ledgeCheckDistance, groundLayer);
            if (hit.collider == null)
                return false;
        }

        return true;
    }

    private IEnumerator HammerSequence()
    {
        state = State.HammerWindup;
        FacePlayer();
        SetMoving(false);
        if (animator != null) animator.SetTrigger(Attack);
        yield return new WaitForSeconds(hammerWindup);
        Vector2 center = (Vector2)transform.position + Vector2.right * (facingRight ? 1f : -1f) * (hammerHitbox.x * 0.5f + 0.45f);
        DamageGroundArea(center, hammerHitbox, hammerDamage);
        state = State.HammerRecovery;
        yield return new WaitForSeconds(hammerRecovery + timeBetweenAttacks);
        FinishAttack();
    }

    private IEnumerator ChargeSequence()
    {
        state = State.ChargeWindup;
        FacePlayer();
        SetMoving(false);
        if (animator != null) animator.SetTrigger(Charge);
        yield return new WaitForSeconds(chargeWindup);
        state = State.Charging;
        playerHitByCharge = false;
        float travelled = 0f;
        while (travelled < chargeDistance)
        {
            Vector2 before = body.position;
            yield return new WaitForFixedUpdate();
            travelled += Vector2.Distance(before, body.position);
            if (!playerHitByCharge && DamageGroundArea(body.position, Vector2.one * chargeHitRadius * 2f, chargeDamage))
                playerHitByCharge = true;
        }
        state = State.ChargeRecovery;
        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        yield return new WaitForSeconds(chargeRecovery + timeBetweenAttacks);
        FinishAttack();
    }

    private IEnumerator CastMagicSequence()
    {
        state = State.Casting;
        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        SetMoving(false);
        if (animator != null) animator.SetTrigger(Cast);

        int count = Mathf.Max(1, magicProjectileCount);
        Vector2[] targets = new Vector2[count];
        Vector2 targetPosition = player != null ? player.position : transform.position;
        if (player != null)
        {
            Collider2D playerCollider = player.GetComponentInChildren<Collider2D>();
            if (playerCollider == null) playerCollider = player.GetComponent<Collider2D>();
            if (playerCollider == null) playerCollider = player.GetComponentInParent<Collider2D>();
            if (playerCollider != null) targetPosition.y = playerCollider.bounds.min.y + magicAreaRadius * 0.35f;
        }
        for (int i = 0; i < count; i++)
        {
            Vector2 p = targetPosition + new Vector2(Random.Range(-magicScatter.x, magicScatter.x), Random.Range(-magicScatter.y, magicScatter.y));
            targets[i] = p;
            CreateMagicMarker(p, magicAreaRadius);
        }

        yield return new WaitForSeconds(magicWarningTime);
        for (int i = 0; i < targets.Length; i++)
        {
            CreateMagicImpact(targets[i], magicAreaRadius);
            DamageGroundArea(targets[i], Vector2.one * magicAreaRadius * 2f, magicDamage);
            if (i < targets.Length - 1) yield return new WaitForSeconds(0.16f);
        }

        state = State.MagicRecovery;
        yield return new WaitForSeconds(magicRecovery + timeBetweenAttacks);
        FinishAttack();
    }

    private void CreateMagicMarker(Vector2 position, float radius)
    {
        GameObject marker = new GameObject("Boss Magic Warning");
        marker.transform.position = new Vector3(position.x, position.y + 0.06f, -0.1f);
        SpriteRenderer renderer = marker.AddComponent<SpriteRenderer>();
        renderer.sprite = GetDiscSprite();
        renderer.color = new Color(1f, 0.12f, 0.08f, 0.42f);
        renderer.sortingOrder = 20;
        marker.transform.localScale = Vector3.one * radius * 2f;
        Destroy(marker, magicWarningTime);
    }

    private void CreateMagicImpact(Vector2 position, float radius)
    {
        GameObject impact = new GameObject("Boss Magic Impact");
        impact.transform.position = new Vector3(position.x, position.y + 0.08f, -0.12f);
        SpriteRenderer renderer = impact.AddComponent<SpriteRenderer>();
        renderer.sprite = GetDiscSprite();
        renderer.color = new Color(0.54f, 0.12f, 1f, 0.82f);
        renderer.sortingOrder = 21;
        impact.transform.localScale = Vector3.one * radius * 2f;
        Destroy(impact, 0.22f);
    }

    private static Sprite GetDiscSprite()
    {
        if (discSprite != null) return discSprite;
        const int size = 32;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float distance = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f));
            float alpha = Mathf.Clamp01(16f - distance);
            texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
        }
        texture.Apply();
        discSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return discSprite;
    }
    private static Sprite discSprite;

    private bool DamageGroundArea(Vector2 center, Vector2 size, float damage)
    {
        if (player == null || damage <= 0f) return false;
        Rigidbody2D playerBody = player.GetComponentInParent<Rigidbody2D>();
        if (playerBody != null && !playerBody.IsTouching(groundFilter)) return false;
        Collider2D[] colliders = Physics2D.OverlapBoxAll(center, size, 0f);
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i].transform != player && !colliders[i].transform.IsChildOf(player)) continue;
            MonoBehaviour[] receivers = colliders[i].GetComponentsInParent<MonoBehaviour>();
            for (int receiverIndex = 0; receiverIndex < receivers.Length; receiverIndex++)
            {
                IDamageable damageable = receivers[receiverIndex] as IDamageable;
                if (damageable == null) continue;
                damageable.TakeDamage(damage);
                break;
            }
            return true;
        }
        return false;
    }

    private void FinishAttack()
    {
        state = State.Chase;
        attackRoutine = null;
    }

    private void FacePlayer()
    {
        if (player != null) facingRight = player.position.x >= transform.position.x;
        SetFacing(facingRight);
    }

    private void SetFacing(bool right)
    {
        facingRight = right;
        if (visual != null) visual.flipX = right;
    }

    private void SetMoving(bool moving)
    {
        if (animator != null) animator.SetBool(IsMoving, moving);
    }

    private void FindPlayer()
    {
        if (string.IsNullOrWhiteSpace(playerTag)) return;
        try
        {
            GameObject found = GameObject.FindGameObjectWithTag(playerTag);
            if (found != null) player = found.transform;
        }
        catch (UnityException) { /* Atribua o alvo no Inspector enquanto a tag Player nÃ£o existir. */ }
    }

    public void ReceberDano(float amount) => GetComponent<Game.Combate.Vida>()?.ReceberDano(amount);

    public void Morrer()
    {
        if (state == State.Dead) return;
        state = State.Dead;

        if (player == null) FindPlayer();
        if (player != null)
        {
            ReiniciarFase reiniciarFase = player.GetComponent<ReiniciarFase>();
            if (reiniciarFase == null) reiniciarFase = player.GetComponentInParent<ReiniciarFase>();
            if (reiniciarFase != null) reiniciarFase.AtivarEstadoVitoria();
        }
        if (attackRoutine != null) StopCoroutine(attackRoutine);
        body.linearVelocity = Vector2.zero;
        body.simulated = false;
        if (animator != null) animator.SetBool(IsDead, true);
        if (deathRoutine == null) deathRoutine = StartCoroutine(DestroyAfterDeath());
    }

    private IEnumerator DestroyAfterDeath()
    {
        yield return new WaitForSeconds(0.8f);
        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.9f, 0.1f, 0.1f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = new Color(0.9f, 0.45f, 0.05f, 0.8f);
        Gizmos.DrawWireCube(transform.position + Vector3.right * (facingRight ? 1f : -1f) * (hammerHitbox.x * 0.5f + 0.45f), hammerHitbox);

        if (ledgeCheck != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(ledgeCheck.position, ledgeCheck.position + Vector3.down * ledgeCheckDistance);
        }
    }
}
