using UnityEngine;

namespace Game.Combate
{
    /// <summary>Desenha uma barra de vida sobre o personagem.</summary>
    [RequireComponent(typeof(Vida))]
    public sealed class BarraVida2D : MonoBehaviour
    {
        [SerializeField, Min(0.1f), InspectorName("Largura")] private float width = 0.9f;
        [SerializeField, Min(0.02f), InspectorName("Altura")] private float height = 0.09f;
        [SerializeField, Min(0f), InspectorName("Deslocamento vertical")] private float verticalOffset = 0.68f;

        private Vida health;
        private SpriteRenderer backgroundRenderer;
        private SpriteRenderer fillRenderer;
        private Sprite barSprite;
        private Texture2D barTexture;
        private float fillWidth;
        private Color fillColor = new Color(0.2f, 0.9f, 0.28f);

        public void Configurar(float barWidth, float barHeight, float offset)
        {
            width = Mathf.Max(0.1f, barWidth);
            height = Mathf.Max(0.02f, barHeight);
            verticalOffset = Mathf.Max(0f, offset);
            if (backgroundRenderer == null || fillRenderer == null)
                return;

            fillWidth = Mathf.Max(0.01f, width - 0.04f);
            backgroundRenderer.transform.localPosition = new Vector3(0f, verticalOffset, -0.05f);
            backgroundRenderer.transform.localScale = new Vector3(width, height, 1f);
            fillRenderer.transform.localScale = new Vector3(fillWidth, Mathf.Max(0.01f, height - 0.04f), 1f);
            UpdateHealth(health.VidaAtual, health.VidaMaxima);
        }

        public void Configurar(float barWidth, float barHeight, float offset, Color corPreenchimento)
        {
            fillColor = corPreenchimento;
            Configurar(barWidth, barHeight, offset);
            if (fillRenderer != null)
                fillRenderer.color = fillColor;
        }

        private void Awake()
        {
            health = GetComponent<Vida>();
            CreateVisuals();
        }

        private void OnEnable()
        {
            if (health == null)
                health = GetComponent<Vida>();

            if (health == null)
                return;

            health.VidaAlterada += UpdateHealth;
            health.Morreu += HandleDeath;
            UpdateHealth(health.VidaAtual, health.VidaMaxima);
        }

        private void OnDisable()
        {
            if (health == null)
                return;

            health.VidaAlterada -= UpdateHealth;
            health.Morreu -= HandleDeath;
        }

        private void CreateVisuals()
        {
            Transform existingBackground = transform.Find("Health Bar Background");
            Transform existingFill = transform.Find("Health Bar Fill");
            if (existingBackground != null && existingFill != null)
            {
                backgroundRenderer = existingBackground.GetComponent<SpriteRenderer>();
                fillRenderer = existingFill.GetComponent<SpriteRenderer>();
                fillWidth = Mathf.Max(0.01f, width - 0.04f);
                existingBackground.localPosition = new Vector3(0f, verticalOffset, -0.05f);
                existingBackground.localScale = new Vector3(width, height, 1f);
                fillRenderer.transform.localScale = new Vector3(fillWidth, Mathf.Max(0.01f, height - 0.04f), 1f);
                return;
            }

            barTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                name = "Health Bar Pixel",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            barTexture.SetPixel(0, 0, Color.white);
            barTexture.Apply();
            barSprite = Sprite.Create(barTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);

            GameObject background = CreatePart("Health Bar Background", new Color(0.12f, 0.08f, 0.08f), 20);
            background.transform.localPosition = new Vector3(0f, verticalOffset, -0.05f);
            background.transform.localScale = new Vector3(width, height, 1f);
            backgroundRenderer = background.GetComponent<SpriteRenderer>();

            GameObject fill = CreatePart("Health Bar Fill", fillColor, 21);
            fill.transform.localPosition = new Vector3(0f, verticalOffset, -0.06f);
            fillRenderer = fill.GetComponent<SpriteRenderer>();
            fillWidth = Mathf.Max(0.01f, width - 0.04f);
            fillRenderer.transform.localScale = new Vector3(fillWidth, Mathf.Max(0.01f, height - 0.04f), 1f);
        }

        private GameObject CreatePart(string partName, Color color, int sortingOrder)
        {
            GameObject part = new GameObject(partName);
            part.transform.SetParent(transform, false);
            SpriteRenderer renderer = part.AddComponent<SpriteRenderer>();
            renderer.sprite = barSprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return part;
        }

        private void UpdateHealth(float current, float maximum)
        {
            if (fillRenderer == null)
                return;

            if (backgroundRenderer != null)
                backgroundRenderer.enabled = true;
            fillRenderer.enabled = true;

            float ratio = maximum > 0f ? Mathf.Clamp01(current / maximum) : 0f;
            float visibleWidth = fillWidth * ratio;
            fillRenderer.transform.localScale = new Vector3(visibleWidth, Mathf.Max(0.01f, height - 0.04f), 1f);
            fillRenderer.transform.localPosition = new Vector3(-((fillWidth - visibleWidth) * 0.5f), verticalOffset, -0.06f);
        }

        private void HandleDeath()
        {
            if (backgroundRenderer != null)
                backgroundRenderer.enabled = false;
            if (fillRenderer != null)
                fillRenderer.enabled = false;
        }

        private void OnDestroy()
        {
            if (barSprite != null)
                Destroy(barSprite);
            if (barTexture != null)
                Destroy(barTexture);
        }
    }
}
