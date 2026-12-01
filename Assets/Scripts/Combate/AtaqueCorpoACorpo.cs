using System.Collections.Generic;
using UnityEngine;

namespace Game.Combate
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Vida), typeof(BoxCollider2D))]
    public sealed class AtaqueCorpoACorpo2D : MonoBehaviour
    {
        [SerializeField, Min(0f), InspectorName("Dano")] private float damage = 1f;
        [SerializeField, Min(0.05f), InspectorName("Intervalo entre ataques")] private float cooldown = 0.5f;
        [SerializeField, Min(0f), InspectorName("Alcance")] private float reach = 0.72f;
        [SerializeField, InspectorName("Tamanho da área de acerto")] private Vector2 hitboxSize = new Vector2(1.05f, 0.8f);
        [SerializeField, Min(0f), InspectorName("Tempo de preparação")] private float windup = 0.06f;
        [SerializeField, Min(0.01f), InspectorName("Duração ativa")] private float activeTime = 0.12f;
        [SerializeField, Min(0.01f), InspectorName("Duração da animação")] private float animationDuration = 0.24f;

        private BoxCollider2D hitbox;
        private Vida ownerHealth;
        private Vida targetHealth;
        private Animador2D characterAnimator;
        private readonly HashSet<Vida> hitTargets = new HashSet<Vida>();
        private Vector2 attackDirection = Vector2.right;
        private float attackStartedAt;
        private float nextAttackAt;
        private bool isAttacking;
        private bool hitboxIsActive;
        private Collider2D bodyCollider;

        public bool PodeAtacar => !isAttacking && Time.time >= nextAttackAt && !ownerHealth.EstaMorto;
        public bool EstaAtacando => isAttacking;

        private void Awake()
        {
             hitbox = GetComponent<BoxCollider2D>();
            ownerHealth = GetComponent<Vida>();
            characterAnimator = GetComponent<Animador2D>();

            Collider2D[] colliders = GetComponents<Collider2D>();
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != hitbox && !colliders[i].isTrigger)
                {
                    bodyCollider = colliders[i];
                    break;
                }
            }

            hitbox.isTrigger = true;
            hitbox.enabled = false;

        }

        private void Update()
        {
            if (!isAttacking)
                return;

            if (ownerHealth.EstaMorto)
            {
                CancelAttack();
                return;
            }

            float elapsed = Time.time - attackStartedAt;
            float hitboxEnd = windup + activeTime;

            if (!hitboxIsActive && elapsed >= windup && elapsed < hitboxEnd)
                SetHitboxActive(true);
            else if (hitboxIsActive && elapsed >= hitboxEnd)
                SetHitboxActive(false);

            if (elapsed >= Mathf.Max(animationDuration, hitboxEnd))
                isAttacking = false;
        }

        public void Configurar(float attackDamage, float attackCooldown, float attackReach,
            Vector2 attackHitboxSize, float attackWindup, float attackActiveTime,
            float attackAnimationDuration)
        {
            damage = Mathf.Max(0f, attackDamage);
            cooldown = Mathf.Max(0.05f, attackCooldown);
            reach = Mathf.Max(0f, attackReach);
            hitboxSize = new Vector2(Mathf.Max(0.05f, attackHitboxSize.x), Mathf.Max(0.05f, attackHitboxSize.y));
            windup = Mathf.Max(0f, attackWindup);
            activeTime = Mathf.Max(0.01f, attackActiveTime);
            animationDuration = Mathf.Max(0.01f, attackAnimationDuration);
        }

        public void DefinirAlvo(Vida target)
        {
            targetHealth = target;
        }

        public void ReiniciarParaNovaPartida()
        {
            SetHitboxActive(false);
            isAttacking = false;
            hitTargets.Clear();
            attackStartedAt = 0f;
            nextAttackAt = 0f;
        }

        public bool TentarAtacar(Vector2 direction)
        {
            if (!PodeAtacar)
                return false;

            attackDirection = CardinalDirection(direction);
            attackStartedAt = Time.time;
            nextAttackAt = Time.time + cooldown;
            isAttacking = true;
            hitTargets.Clear();
            ConfigureHitbox();
            if (characterAnimator != null)
                characterAnimator.ReproduzirAtaque(animationDuration);
            return true;
        }

        private void ConfigureHitbox()
        {
            bool vertical = Mathf.Abs(attackDirection.y) > 0.5f;
            hitbox.size = vertical ? new Vector2(hitboxSize.y, hitboxSize.x) : hitboxSize;
            Vector2 bodyCenter = bodyCollider != null ? bodyCollider.offset : Vector2.zero;
            hitbox.offset = bodyCenter + attackDirection * reach;
        }

        private void SetHitboxActive(bool active)
        {
            hitboxIsActive = active;
            hitbox.enabled = active;
        }

        private void CancelAttack()
        {
            SetHitboxActive(false);
            isAttacking = false;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryApplyHit(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            // Também acerta alvos que já estavam sobrepostos quando a área de ataque foi ativada.
            TryApplyHit(other);
        }

        private void TryApplyHit(Collider2D other)
        {
            if (!hitboxIsActive || other.isTrigger)
                return;

            Vida target = other.GetComponentInParent<Vida>();
            if (target == null || target == ownerHealth || target.EstaMorto)
                return;

            if (targetHealth != null && target != targetHealth)
                return;

            if (hitTargets.Add(target))
                target.ReceberDano(damage);
        }

        private void OnDrawGizmosSelected()
        {
            Vector2 drawDirection = attackDirection;
            SpriteRenderer renderer = GetComponent<SpriteRenderer>();
            if (Mathf.Abs(drawDirection.x) > 0.5f && renderer != null)
                drawDirection = renderer.flipX ? Vector2.left : Vector2.right;

            bool vertical = Mathf.Abs(drawDirection.y) > 0.5f;
            Vector2 size = vertical ? new Vector2(hitboxSize.y, hitboxSize.x) : hitboxSize;
            CapsuleCollider2D body = GetComponent<CapsuleCollider2D>();
            Vector2 offset = (body != null ? body.offset : Vector2.zero) + drawDirection * reach;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.85f, 0.15f, 0.8f);
            Gizmos.DrawWireCube(offset, size);
            Gizmos.matrix = Matrix4x4.identity;
        }

        private static Vector2 CardinalDirection(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.001f)
                return Vector2.right;

            return Mathf.Abs(direction.x) >= Mathf.Abs(direction.y)
                ? new Vector2(Mathf.Sign(direction.x), 0f)
                : new Vector2(0f, Mathf.Sign(direction.y));
        }
    }
}
