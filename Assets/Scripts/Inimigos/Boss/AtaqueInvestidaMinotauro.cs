using System;
using Game.Combate;
using UnityEngine;

namespace Game.Enemies
{
    [Serializable]
    public sealed class AtaqueInvestidaMinotauro
    {
        [SerializeField, Min(0f)] private float dano = 2f;
        [SerializeField, Min(0.1f)] private float velocidade = 11f;
        [SerializeField, Min(0.1f)] private float distancia = 7f;
        [SerializeField, Min(0.1f)] private float preparacao = 0.65f;
        [SerializeField, Min(0.1f)] private float duracao = 0.55f;

        [NonSerialized] private float tempo;
        [NonSerialized] private float deslocamento;
        [NonSerialized] private bool danoAplicado;

        internal void Iniciar(AtaqueChefeMinotauro chefe)
        {
            tempo = 0f;
            deslocamento = 0f;
            danoAplicado = false;
            chefe.Animador?.ReproduzirAtaque(preparacao + duracao);

            Vector2 centro = new Vector2(
                chefe.transform.position.x + chefe.Direcao * distancia * 0.5f,
                chefe.AlturaIndicador());
            chefe.CriarAviso("Área de aviso do ataque", centro, new Vector2(distancia, 0.28f),
                new Color(1f, 0.12f, 0.36f, 0.62f));
        }

        internal bool Atualizar(AtaqueChefeMinotauro chefe, float deltaTime)
        {
            tempo += deltaTime;
            if (tempo < preparacao)
            {
                chefe.PararMovimento();
            }
            else if (tempo < preparacao + duracao)
            {
                float passo = Mathf.Min(velocidade * deltaTime, distancia - deslocamento);
                chefe.Corpo.linearVelocity = new Vector2(chefe.Direcao * velocidade, chefe.Corpo.linearVelocity.y);
                deslocamento += Mathf.Max(0f, passo);
                VerificarColisao(chefe);
            }
            else
            {
                return true;
            }

            return false;
        }

        private void VerificarColisao(AtaqueChefeMinotauro chefe)
        {
            Vida vidaAlvo = chefe.VidaAlvo;
            Transform alvo = chefe.Alvo;
            if (danoAplicado || vidaAlvo == null || vidaAlvo.EstaMorto || alvo == null)
                return;

            Vector2 delta = (Vector2)alvo.position - (Vector2)chefe.transform.position;
            if (Mathf.Abs(delta.x) <= 1.05f && Mathf.Abs(delta.y) <= 0.85f &&
                Mathf.Sign(delta.x) == chefe.Direcao)
            {
                danoAplicado = true;
                vidaAlvo.ReceberDano(dano);
            }
        }
    }
}
