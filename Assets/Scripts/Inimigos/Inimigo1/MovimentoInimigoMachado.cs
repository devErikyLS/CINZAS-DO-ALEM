using Game.Combate;
using UnityEngine;

namespace Game.Enemies
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Vida))]
    [RequireComponent(typeof(VerificacaoChao2D))]
    public sealed class MovimentoInimigoMachado : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float velocidade = 1.65f;
        [SerializeField, Min(0f)] private float raioDeteccao = 8f;
        [SerializeField, Min(0f)] private float raioPerda = 10f;
        [SerializeField, Min(0f)] private float alcanceAtaque = 1.05f;
        [SerializeField, Min(0f)] private float toleranciaAltura = 0.75f;

        private Rigidbody2D corpo;
        private VerificacaoChao2D verificacaoChao;
        private Animador2D animador;
        private Combate.Vida vida;
        private Combate.Vida vidaJogador;
        private Transform jogador;
        private AtaqueInimigoMachado ataque;
        private bool detectouJogador;
        private float direcao = 1f;

        public void DefinirAlvo(Transform alvo)
        {
            jogador = alvo;
            vidaJogador = alvo == null ? null : alvo.GetComponentInParent<Combate.Vida>();
            detectouJogador = false;
            if (ataque != null)
                ataque.DefinirAlvo(vidaJogador);
        }

        private void Awake()
        {
            corpo = GetComponent<Rigidbody2D>();
            verificacaoChao = GetComponent<VerificacaoChao2D>();
            animador = GetComponent<Animador2D>();
            vida = GetComponent<Combate.Vida>();
            ataque = GetComponent<AtaqueInimigoMachado>() ?? gameObject.AddComponent<AtaqueInimigoMachado>();
            corpo.constraints |= RigidbodyConstraints2D.FreezeRotation;
            vida.Morreu += PararEDeserativar;
        }

        private void OnDestroy()
        {
            if (vida != null)
                vida.Morreu -= PararEDeserativar;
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
            else if (distancia > Mathf.Max(raioDeteccao, raioPerda))
            {
                detectouJogador = false;
                Parar();
                return;
            }

            if (Mathf.Abs(diferenca.x) > 0.05f)
                direcao = Mathf.Sign(diferenca.x);
            animador?.DefinirDirecao(new Vector2(direcao, 0f));

            bool mesmoNivel = Mathf.Abs(diferenca.y) <= toleranciaAltura;
            if (Mathf.Abs(diferenca.x) <= alcanceAtaque && mesmoNivel)
            {
                corpo.linearVelocity = new Vector2(0f, corpo.linearVelocity.y);
                animador?.DefinirMovimento(false);
                animador?.DefinirNoAr(!verificacaoChao.EstaNoChao);
                ataque?.TentarAtacar(direcao);
                return;
            }

            float horizontal = Mathf.Abs(diferenca.x) > 0.05f ? Mathf.Sign(diferenca.x) : 0f;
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

        private void PararEDeserativar()
        {
            corpo.linearVelocity = Vector2.zero;
            animador?.ReproduzirMorte();
            enabled = false;
            if (ataque != null)
                ataque.enabled = false;
        }
    }
}
