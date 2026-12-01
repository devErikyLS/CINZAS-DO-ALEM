using Game.Combate;
using UnityEngine;

namespace Game.Enemies
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Combate.Vida), typeof(VerificacaoChao2D))]
    public sealed class MovimentoInimigoMago : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float velocidade = 1.4f;
        [SerializeField, Min(0f)] private float raioDeteccao = 20f;
        [SerializeField, Min(0f)] private float distanciaMinima = 4.2f;
        [SerializeField, Min(0f)] private float distanciaPreferida = 7f;

        private Rigidbody2D corpo;
        private VerificacaoChao2D verificacaoChao;
        private Animador2D animador;
        private Combate.Vida vida;
        private Combate.Vida vidaJogador;
        private AtaqueInimigoMago ataque;
        private Transform jogador;
        private float direcao = 1f;
        private bool detectouJogador;

        public void DefinirAlvo(Transform alvo)
        {
            jogador = alvo;
            vidaJogador = alvo == null ? null : alvo.GetComponentInParent<Combate.Vida>();
            detectouJogador = false;
            if (ataque != null)
                ataque.DefinirAlvo(jogador, vidaJogador);
        }

        private void Awake()
        {
            corpo = GetComponent<Rigidbody2D>();
            verificacaoChao = GetComponent<VerificacaoChao2D>();
            animador = GetComponent<Animador2D>();
            vida = GetComponent<Combate.Vida>();
            ataque = GetComponent<AtaqueInimigoMago>() ?? gameObject.AddComponent<AtaqueInimigoMago>();
            corpo.constraints |= RigidbodyConstraints2D.FreezeRotation;
            vida.Morreu += Morrer;
        }

        private void OnDestroy()
        {
            if (vida != null)
                vida.Morreu -= Morrer;
        }

        private void FixedUpdate()
        {
            if (jogador == null || vidaJogador == null || vidaJogador.EstaMorto)
            {
                Parar();
                return;
            }

            Vector2 diferenca = (Vector2)jogador.position - corpo.position;
            float distancia = diferenca.magnitude;
            if (!detectouJogador)
            {
                if (distancia > raioDeteccao)
                {
                    Parar();
                    return;
                }
                detectouJogador = true;
            }

            if (Mathf.Abs(diferenca.x) > 0.05f)
                direcao = Mathf.Sign(diferenca.x);
            animador?.DefinirDirecao(new Vector2(direcao, 0f));

            if (ataque != null && ataque.TentarConjurar(direcao, distancia))
            {
                corpo.linearVelocity = new Vector2(0f, corpo.linearVelocity.y);
                return;
            }

            float horizontal;
            if (distancia < distanciaMinima)
                horizontal = diferenca.x > 0f ? -1f : 1f;
            else if (distancia > distanciaPreferida)
                horizontal = Mathf.Abs(diferenca.x) > 0.05f ? Mathf.Sign(diferenca.x) : 0f;
            else
                horizontal = 0f;

            corpo.linearVelocity = new Vector2(horizontal * velocidade, corpo.linearVelocity.y);
            animador?.DefinirMovimento(Mathf.Abs(horizontal) > 0.01f);
            animador?.DefinirNoAr(!verificacaoChao.EstaNoChao);
        }

        private void Parar()
        {
            corpo.linearVelocity = new Vector2(0f, corpo.linearVelocity.y);
            animador?.DefinirMovimento(false);
            animador?.DefinirNoAr(!verificacaoChao.EstaNoChao);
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
