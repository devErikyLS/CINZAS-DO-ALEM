using Game.Combate;
using UnityEngine;

namespace Game.Enemies
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Combate.Vida))]
    public sealed class MovimentoChefeMinotauro : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float raioDeteccao = 24f;
        [SerializeField, Min(0f)] private float velocidade = 0.92f;
        [SerializeField, Min(0f)] private float distanciaParada = 1.65f;

        private Rigidbody2D corpo;
        private Combate.Vida vida;
        private Transform alvo;
        private Animador2D animador;
        private AtaqueChefeMinotauro ataque;

        public void DefinirAlvo(Transform novoAlvo)
        {
            alvo = novoAlvo;
            if (ataque == null)
                ataque = GetComponent<AtaqueChefeMinotauro>() ?? gameObject.AddComponent<AtaqueChefeMinotauro>();
            if (ataque != null)
                ataque.DefinirAlvo(novoAlvo);
        }

        private void Awake()
        {
            corpo = GetComponent<Rigidbody2D>();
            vida = GetComponent<Combate.Vida>();
            animador = GetComponent<Animador2D>();
            ataque = GetComponent<AtaqueChefeMinotauro>() ?? gameObject.AddComponent<AtaqueChefeMinotauro>();
            vida.Morreu += Morrer;
        }

        private void OnDestroy()
        {
            if (vida != null)
                vida.Morreu -= Morrer;
        }

        private void FixedUpdate()
        {
            if (alvo == null)
            {
                corpo.linearVelocity = new Vector2(0f, corpo.linearVelocity.y);
                animador?.DefinirMovimento(false);
                return;
            }

            Vector2 diferenca = (Vector2)alvo.position - corpo.position;
            if (diferenca.magnitude > raioDeteccao)
            {
                corpo.linearVelocity = new Vector2(0f, corpo.linearVelocity.y);
                animador?.DefinirMovimento(false);
                return;
            }

            float direcao = Mathf.Abs(diferenca.x) > 0.04f ? Mathf.Sign(diferenca.x) : 0f;
            animador?.DefinirDirecao(new Vector2(direcao, 0f));
            if (ataque != null && ataque.Ocupado)
            {
                animador?.DefinirMovimento(false);
                return;
            }

            if (Mathf.Abs(diferenca.x) <= distanciaParada)
            {
                corpo.linearVelocity = new Vector2(0f, corpo.linearVelocity.y);
                animador?.DefinirMovimento(false);
                ataque?.TentarAtaque(direcao);
                return;
            }

            corpo.linearVelocity = new Vector2(direcao * velocidade, corpo.linearVelocity.y);
            animador?.DefinirMovimento(true);
        }

        private void Morrer()
        {
            corpo.linearVelocity = Vector2.zero;
            animador?.ReproduzirMorte();
            enabled = false;
            if (ataque != null)
                ataque.enabled = false;
        }
    }
}
