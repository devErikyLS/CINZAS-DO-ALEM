using System;
using UnityEngine;

namespace Game.Enemies
{
    [Serializable]
    public sealed class AtaqueMarteloMinotauro
    {
        [SerializeField, Min(0.1f)] private float alcance = 2.8f;
        [SerializeField, Min(0.1f)] private float largura = 2.5f;
        [SerializeField, Min(0.1f)] private float preparacao = 0.85f;

        [NonSerialized] private float tempo;
        [NonSerialized] private bool danoAplicado;

        internal float Alcance => alcance;

        internal void Iniciar(AtaqueChefeMinotauro chefe)
        {
            tempo = 0f;
            danoAplicado = false;
            chefe.Animador?.ReproduzirAtaque(preparacao + 0.25f);

            Vector2 centro = (Vector2)chefe.transform.position +
                Vector2.right * (chefe.Direcao * alcance * 0.58f);
            centro.y = chefe.AlturaIndicador();
            chefe.CriarAviso("Área de aviso do ataque", centro, new Vector2(largura, 0.28f),
                new Color(1f, 0.12f, 0.36f, 0.62f));
        }

        internal bool Atualizar(AtaqueChefeMinotauro chefe, float deltaTime)
        {
            tempo += deltaTime;
            chefe.PararMovimento();

            if (tempo >= preparacao && !danoAplicado)
            {
                danoAplicado = true;
                Vector2 centro = (Vector2)chefe.transform.position +
                    Vector2.right * (chefe.Direcao * alcance * 0.58f);
                chefe.AplicarDanoNaArea(centro, new Vector2(largura, 1.25f), 0.85f);
                chefe.DefinirAvisos(false);
            }

            return tempo >= preparacao + 0.32f;
        }
    }
}
