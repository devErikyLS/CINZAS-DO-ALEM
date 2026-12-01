using Game.Combate;
using UnityEngine;

namespace Game.Enemies
{
    [RequireComponent(typeof(Combate.Vida))]
    public sealed class AtaqueInimigoMago : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float dano = 1f;
        [SerializeField, Min(0.1f)] private float velocidade = 6f;
        [SerializeField, Min(0.1f)] private float alcance = 15f;
        [SerializeField, Min(0.1f)] private float preparacao = 0.55f;
        [SerializeField, Min(0.1f)] private float duracao = 0.9f;
        [SerializeField, Min(0.1f)] private float recuperacao = 1.05f;
        [SerializeField, Min(0f)] private float distanciaMaxima = 12f;
        [SerializeField, Min(0f)] private float distanciaMinima = 4.2f;

        private Animador2D animador;
        private Combate.Vida vida;
        private Combate.Vida vidaJogador;
        private Transform jogador;
        private float tempoEstado;
        private bool projetilLancado;
        private bool conjurando;
        private bool emRecuperacao;

        public void DefinirAlvo(Transform alvo, Combate.Vida vidaDoAlvo)
        {
            jogador = alvo;
            vidaJogador = vidaDoAlvo;
            tempoEstado = 0f;
            projetilLancado = false;
            conjurando = false;
            emRecuperacao = false;
        }

        private void Awake()
        {
            animador = GetComponent<Animador2D>();
            vida = GetComponent<Combate.Vida>();
        }

        private void FixedUpdate()
        {
            if (!conjurando && !emRecuperacao)
                return;

            tempoEstado += Time.fixedDeltaTime;
            if (conjurando)
            {
                if (!projetilLancado && tempoEstado >= preparacao)
                    LancarProjetil();
                if (tempoEstado >= duracao)
                {
                    conjurando = false;
                    emRecuperacao = true;
                    tempoEstado = 0f;
                }
            }
            else if (tempoEstado >= recuperacao)
            {
                emRecuperacao = false;
                tempoEstado = 0f;
            }
        }

        public bool TentarConjurar(float direcao, float distancia)
        {
            if (conjurando || emRecuperacao)
                return true;
            if (distancia < distanciaMinima || distancia > distanciaMaxima)
                return false;

            conjurando = true;
            tempoEstado = 0f;
            projetilLancado = false;
            animador?.ReproduzirAtaque(duracao);
            return true;
        }

        private void LancarProjetil()
        {
            projetilLancado = true;
            if (jogador == null || vida == null || vidaJogador == null)
                return;

            Vector2 origem = (Vector2)transform.position +
                             new Vector2(Mathf.Sign(transform.localScale.x) * 0.36f, 0.28f);
            GameObject objeto = new GameObject("Projetil magico do mago");
            objeto.transform.position = origem;
            Combate.ProjetilMagico2D projetil = objeto.AddComponent<Combate.ProjetilMagico2D>();
            projetil.Lancar(jogador.position - transform.position, vidaJogador, vida,
                dano, velocidade, alcance);
        }
    }
}
