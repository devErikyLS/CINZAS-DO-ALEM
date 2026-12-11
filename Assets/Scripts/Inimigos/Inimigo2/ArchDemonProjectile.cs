using UnityEngine;

/// <summary>Projétil mágico em linha reta, com colisão e alcance limitados.</summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class ArchDemonProjectile : MonoBehaviour
{
    private static Sprite purpleOrbSprite;

    [SerializeField, Min(0f)] private float damage = 10f;
    [SerializeField, Min(0.1f)] private float speed = 7f;
    [SerializeField, Min(0.1f)] private float maxDistance = 12f;
    [SerializeField] private string targetTag = "Player";
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] flightFrames;
    [SerializeField] private Sprite[] impactFrames;
    [SerializeField, Min(0.01f)] private float frameDuration = 0.07f;

    private Rigidbody2D body;
    private Collider2D hitbox;
    private Vector2 direction;
    private Vector2 startPosition;
    private float frameTimer;
    private int frameIndex;
    private bool initialized;
    private bool spent;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.bodyType = RigidbodyType2D.Kinematic;
        body.freezeRotation = true;

        hitbox = GetComponent<Collider2D>();
        hitbox.isTrigger = true;

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null) spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        if (flightFrames == null || flightFrames.Length == 0)
            spriteRenderer.sprite = GetPurpleOrbSprite();
        else
            spriteRenderer.sprite = flightFrames[0];
        spriteRenderer.color = Color.white;
        spriteRenderer.sortingOrder = 5;
    }

    public void Launch(Vector2 travelDirection, float projectileSpeed, float projectileDamage, float distanceLimit, string playerTag)
    {
        direction = travelDirection.sqrMagnitude > 0f ? travelDirection.normalized : Vector2.right;
        transform.right = direction;
        speed = Mathf.Max(0.1f, projectileSpeed);
        damage = Mathf.Max(0f, projectileDamage);
        maxDistance = Mathf.Max(0.1f, distanceLimit);
        targetTag = string.IsNullOrWhiteSpace(playerTag) ? "Player" : playerTag;
        startPosition = transform.position;
        initialized = true;
    }

    private void FixedUpdate()
    {
        if (!initialized || spent) return;
        Vector2 nextPosition = body.position + direction * speed * Time.fixedDeltaTime;
        if (Vector2.Distance(startPosition, nextPosition) >= maxDistance)
        {
            Destroy(gameObject);
            return;
        }
        body.MovePosition(nextPosition);
    }

    private void Update()
    {
        if (!initialized || spent || flightFrames == null || flightFrames.Length < 2) return;
        frameTimer += Time.deltaTime;
        while (frameTimer >= frameDuration)
        {
            frameTimer -= frameDuration;
            frameIndex = (frameIndex + 1) % flightFrames.Length;
            spriteRenderer.sprite = flightFrames[frameIndex];
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (spent || !IsTarget(other)) return;
        spent = true;

        IDamageable damageable = FindDamageable(other);
        if (damageable != null)
            damageable.TakeDamage(damage);
        else
            other.SendMessageUpwards("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);

        hitbox.enabled = false;
        body.linearVelocity = Vector2.zero;
        StartCoroutine(PlayImpactAndRemove());
    }

    private System.Collections.IEnumerator PlayImpactAndRemove()
    {
        if (impactFrames == null || impactFrames.Length == 0)
        {
            Destroy(gameObject);
            yield break;
        }

        transform.rotation = Quaternion.identity;
        for (int i = 0; i < impactFrames.Length; i++)
        {
            spriteRenderer.sprite = impactFrames[i];
            yield return new WaitForSeconds(frameDuration);
        }
        Destroy(gameObject);
    }

    private bool IsTarget(Collider2D other)
    {
        Transform root = other.attachedRigidbody ? other.attachedRigidbody.transform : other.transform;
        try
        {
            for (Transform current = root; current != null; current = current.parent)
                if (current.CompareTag(targetTag)) return true;
            return false;
        }
        catch (UnityException) { return false; }
    }

    private static IDamageable FindDamageable(Collider2D other)
    {
        MonoBehaviour[] behaviours = other.GetComponentsInParent<MonoBehaviour>();
        foreach (MonoBehaviour behaviour in behaviours)
            if (behaviour is IDamageable damageable) return damageable;
        return null;
    }

    private static Sprite GetPurpleOrbSprite()
    {
        if (purpleOrbSprite != null) return purpleOrbSprite;

        const int size = 32;
        const float radius = 14.5f;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Arch Demon Purple Orb Texture",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size * 0.5f, size * 0.5f));
                byte alpha = (byte)(Mathf.Clamp01(radius + 0.5f - distance) * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        purpleOrbSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        purpleOrbSprite.name = "Arch Demon Purple Orb";
        return purpleOrbSprite;
    }

}
