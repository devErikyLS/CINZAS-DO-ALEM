using UnityEngine;

namespace Game.Combate
{
    /// <summary>Verifica o contato com o chão para o movimento do jogador e dos inimigos.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class VerificacaoChao2D : MonoBehaviour
    {
        [SerializeField, Min(0.01f), InspectorName("Distância da verificação")] private float checkDistance = 0.18f;
        [SerializeField, Range(0f, 1f), InspectorName("Normal mínima do chão")] private float minimumGroundNormalY = 0.45f;

        private Rigidbody2D body;
        private Collider2D bodyCollider;
        private readonly RaycastHit2D[] results = new RaycastHit2D[8];
        private ContactFilter2D filter;

        public bool EstaNoChao { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            filter = new ContactFilter2D
            {
                useTriggers = false,
                useLayerMask = true,
                layerMask = Physics2D.DefaultRaycastLayers
            };
        }

        private void FixedUpdate()
        {
            AtualizarVerificacao();
        }

        public bool AtualizarVerificacao()
        {
            if (bodyCollider == null || body.linearVelocity.y > 0.05f)
            {
                EstaNoChao = false;
                return false;
            }

            Bounds bounds = bodyCollider.bounds;
            Vector2 origin = new Vector2(bounds.center.x, bounds.min.y - 0.01f);
            int hitCount = Physics2D.Raycast(origin, Vector2.down, filter, results, checkDistance);
            EstaNoChao = false;

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hitCollider = results[i].collider;
                if (hitCollider == null || hitCollider.attachedRigidbody == body || hitCollider.isTrigger)
                    continue;

                if (results[i].normal.y >= minimumGroundNormalY)
                {
                    EstaNoChao = true;
                    break;
                }
            }

            return EstaNoChao;
        }
    }
}
