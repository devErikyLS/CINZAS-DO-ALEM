using System;
using UnityEngine;

namespace Game.Combate
{
    /// <summary>Projétil mágico visível, com alcance limitado, lançado pelo mago.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(SpriteRenderer))]
    public sealed class ProjetilMagico2D : MonoBehaviour
    {
        private const float PooledImpactDuration = 0.18f;
        private const float PooledImpactLift = 0.3f;

        private Rigidbody2D body;
        private Vida target;
        private Vida owner;
        private SpriteRenderer spriteRenderer;
        private CircleCollider2D hitbox;
        private float damage;
        private float maximumDistance;
        private float distanceTravelled;
        private Vector2 previousPosition;
        private bool launched;
        private bool pooledMode;
        private bool impacting;
        private float impactRadius;
        private float impactDurationRemaining;
        private int interpolationRestoreSteps;
        private Vector2 plannedImpactPosition;
        private Action<ProjetilMagico2D> pooledReturn;
        private Sprite[] projectileFrames;
        private float frameTimer;
        private int frameIndex;
        private const float FramesPerSecond = 18f;
        private string visualResourceFolder;
        private string visualFramePrefix;
        private int visualFrameCount;

        public void Lancar(Vector2 direction, Vida targetHealth, Vida ownerHealth,
            float projectileDamage, float speed, float range)
        {
            Lancar(direction, targetHealth, ownerHealth, projectileDamage, speed, range,
                null, null, 0);
        }

        public void Lancar(Vector2 direction, Vida targetHealth, Vida ownerHealth,
            float projectileDamage, float speed, float range, string effectResourceFolder,
            string effectFramePrefix, int effectFrameCount)
        {
            pooledMode = false;
            impacting = false;
            target = targetHealth;
            owner = ownerHealth;
            damage = Mathf.Max(0f, projectileDamage);
            maximumDistance = Mathf.Max(0.1f, range);
            distanceTravelled = 0f;
            if (!string.IsNullOrEmpty(effectResourceFolder) &&
                (visualResourceFolder != effectResourceFolder ||
                 visualFramePrefix != effectFramePrefix ||
                 visualFrameCount != effectFrameCount || projectileFrames == null))
            {
                visualResourceFolder = effectResourceFolder;
                visualFramePrefix = effectFramePrefix;
                visualFrameCount = effectFrameCount;
                CreateOrbVisual();
            }
            ResetProjectileVisual();
            if (direction.sqrMagnitude < 0.001f)
                direction = Vector2.right;
            hitbox.enabled = true;
            body.linearVelocity = direction.normalized * Mathf.Max(0.1f, speed);
            previousPosition = body.position;
            launched = true;
        }

        public void LancarEmArea(Vector2 impactPosition, Vida targetHealth,
            Vida ownerHealth, float projectileDamage, float speed, float radius,
            Action<ProjetilMagico2D> returnAction, string effectResourceFolder,
            string effectFramePrefix, int effectFrameCount)
        {
            pooledMode = true;
            impacting = false;
            target = targetHealth;
            owner = ownerHealth;
            damage = Mathf.Max(0f, projectileDamage);
            impactRadius = Mathf.Max(0.1f, radius);
            plannedImpactPosition = impactPosition;

            
            body.interpolation = RigidbodyInterpolation2D.None;
            body.linearVelocity = Vector2.zero;
            body.position = transform.position;
            interpolationRestoreSteps = 2;

            maximumDistance = Mathf.Max(0.1f, Vector2.Distance(body.position, impactPosition) + 1f);
            distanceTravelled = 0f;
            pooledReturn = returnAction;
            if (visualResourceFolder != effectResourceFolder ||
                visualFramePrefix != effectFramePrefix ||
                visualFrameCount != effectFrameCount || projectileFrames == null)
            {
                visualResourceFolder = effectResourceFolder;
                visualFramePrefix = effectFramePrefix;
                visualFrameCount = effectFrameCount;
                CreateOrbVisual();
            }

            ResetProjectileVisual();
            hitbox.enabled = true;
            body.linearVelocity = Vector2.down * Mathf.Max(0.1f, speed);
            previousPosition = body.position;
            launched = true;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            hitbox = GetComponent<CircleCollider2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            hitbox.isTrigger = true;
            hitbox.radius = 0.25f;

            CreateOrbVisual();
        }

        private void FixedUpdate()
        {
            if (interpolationRestoreSteps > 0 && --interpolationRestoreSteps == 0 && !impacting)
                body.interpolation = RigidbodyInterpolation2D.Interpolate;

            if (impacting)
            {
                impactDurationRemaining -= Time.fixedDeltaTime;
                if (impactDurationRemaining <= 0f)
                    ReturnToPool();
                return;
            }

            if (!launched)
                return;

            Vector2 currentPosition = body.position;
            distanceTravelled += Vector2.Distance(previousPosition, currentPosition);
            previousPosition = currentPosition;
            if (pooledMode && currentPosition.y <= plannedImpactPosition.y)
            {
                StartPooledImpact(plannedImpactPosition);
                return;
            }

            if (distanceTravelled >= maximumDistance)
            {
                if (pooledMode)
                    StartPooledImpact(currentPosition);
                else
                    Destroy(gameObject);
            }
        }

        private void Update()
        {
            if (impacting && spriteRenderer != null)
            {
                
                float t = 1f - Mathf.Clamp01(impactDurationRemaining / PooledImpactDuration);
                transform.localScale = Vector3.one * Mathf.Lerp(1.05f, 1.5f, t);
                spriteRenderer.color = new Color(1f, 0.82f, 0.28f, 1f - t);
            }

            if (projectileFrames == null || projectileFrames.Length == 0)
                return;

            frameTimer += Time.deltaTime;
            float frameDuration = 1f / FramesPerSecond;
            while (frameTimer >= frameDuration)
            {
                frameTimer -= frameDuration;
                frameIndex = (frameIndex + 1) % projectileFrames.Length;
                spriteRenderer.sprite = projectileFrames[frameIndex];
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!launched || other.isTrigger)
                return;

        
            if (pooledMode)
                return;

            Vida hit = other.GetComponentInParent<Vida>();
            if (hit != null)
            {
                if (hit == owner || hit != target || hit.EstaMorto)
                    return;

                hit.ReceberDano(damage);
                Destroy(gameObject);
                return;
            }

            
            Destroy(gameObject);
        }

        public void CancelarArea()
        {
            if (!pooledMode)
                return;

            launched = false;
            impacting = false;
            body.linearVelocity = Vector2.zero;
            hitbox.enabled = false;
            ReturnToPool();
        }

        private void OnDestroy()
        {
            ReleaseProjectileFrames();
        }

        private void StartPooledImpact(Vector2 impactPosition)
        {
            if (!pooledMode || impacting)
                return;

            launched = false;
            impacting = true;
            impactDurationRemaining = PooledImpactDuration;
            body.linearVelocity = Vector2.zero;
            
            body.interpolation = RigidbodyInterpolation2D.None;
            body.position = impactPosition + Vector2.up * PooledImpactLift;
            hitbox.enabled = false;
            if (spriteRenderer != null)
                spriteRenderer.color = new Color(1f, 0.82f, 0.28f, 1f);
            transform.localScale = Vector3.one * 1.05f;

            if (target != null && !target.EstaMorto)
            {
                Collider2D targetCollider = target.GetComponent<Collider2D>();
                if (targetCollider == null)
                    targetCollider = target.GetComponentInChildren<Collider2D>();

                Vector2 closestPoint = targetCollider != null
                    ? targetCollider.ClosestPoint(impactPosition)
                    : (Vector2)target.transform.position;
                if ((closestPoint - impactPosition).sqrMagnitude <= impactRadius * impactRadius)
                    target.ReceberDano(damage);
            }
        }

        private void ReturnToPool()
        {
            if (!pooledMode)
                return;

            launched = false;
            impacting = false;
            pooledMode = false;
            interpolationRestoreSteps = 0;
            body.linearVelocity = Vector2.zero;
            hitbox.enabled = false;
            target = null;
            owner = null;
            if (spriteRenderer != null)
                spriteRenderer.color = Color.white;

            Action<ProjetilMagico2D> returnAction = pooledReturn;
            pooledReturn = null;
            returnAction?.Invoke(this);
        }

        private void ResetProjectileVisual()
        {
            frameTimer = 0f;
            frameIndex = 0;
            if (spriteRenderer != null && projectileFrames != null &&
                projectileFrames.Length > 0)
                spriteRenderer.sprite = projectileFrames[0];
            if (spriteRenderer != null)
                spriteRenderer.color = Color.white;
        }

        private void CreateOrbVisual()
        {
            ReleaseProjectileFrames();
            if (!string.IsNullOrEmpty(visualResourceFolder) && visualFrameCount > 0)
            {
                projectileFrames = new Sprite[visualFrameCount];
                for (int i = 0; i < visualFrameCount; i++)
                {
                    Texture2D frameTexture = Resources.Load<Texture2D>(
                        visualResourceFolder + "/" + visualFramePrefix + (i + 1));
                    if (frameTexture == null)
                    {
                        ReleaseProjectileFrames();
                        return;
                    }

                    projectileFrames[i] = Sprite.Create(frameTexture,
                        new Rect(0f, 0f, frameTexture.width, frameTexture.height),
                        new Vector2(0.5f, 0.5f), 128f);
                    projectileFrames[i].name = visualFramePrefix + "_" + (i + 1);
                }

                SpriteRenderer effectRenderer = GetComponent<SpriteRenderer>();
                effectRenderer.sortingOrder = 2;
                effectRenderer.sprite = projectileFrames[0];
                return;
            }

            Texture2D sheet = Resources.Load<Texture2D>("Characters/Kitsune/Fire_1");
            SpriteRenderer renderer = GetComponent<SpriteRenderer>();
            renderer.sortingOrder = 2;
            if (sheet == null || sheet.width < 64 || sheet.height < 64)
                return;

            const int frameSize = 64;
            int frameCount = sheet.width / frameSize;
            projectileFrames = new Sprite[frameCount];
            for (int i = 0; i < frameCount; i++)
            {
                projectileFrames[i] = Sprite.Create(sheet,
                    new Rect(i * frameSize, 0f, frameSize, frameSize),
                    new Vector2(0.5f, 0.5f), frameSize);
                projectileFrames[i].name = "Kitsune_Fire_" + i;
            }

            renderer.sprite = projectileFrames[0];
        }

        private void ReleaseProjectileFrames()
        {
            if (projectileFrames == null)
                return;
            foreach (Sprite frame in projectileFrames)
                if (frame != null)
                    Destroy(frame);
            projectileFrames = null;
        }
    }
}