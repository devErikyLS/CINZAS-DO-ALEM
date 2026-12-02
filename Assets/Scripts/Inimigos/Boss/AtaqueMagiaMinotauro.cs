using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Enemies
{
    [Serializable]
    public sealed class AtaqueMagiaMinotauro
    {
        [SerializeField, Min(0f)] private float dano = 1.5f;
        [SerializeField, Min(0.1f)] private float intervaloConjuracao = 0.8f;
        [SerializeField, Min(1)] private int quantidadeProjeteis = 4;
        [SerializeField, Min(0.1f)] private float raioImpacto = 0.9f;

        [NonSerialized] private List<Projetil> projeteis = new List<Projetil>();
        [NonSerialized] private float tempo;
        [NonSerialized] private bool iniciado;

        internal void Iniciar(AtaqueChefeMinotauro chefe)
        {
            if (projeteis == null)
                projeteis = new List<Projetil>();
            Cancelar(chefe);
            tempo = 0f;
            iniciado = true;
            chefe.Animador?.ReproduzirAtaque(intervaloConjuracao * quantidadeProjeteis + 0.3f);

            float centroX = chefe.Alvo != null ? chefe.Alvo.position.x : chefe.transform.position.x;
            float centroY = chefe.Alvo != null ? chefe.Alvo.position.y - 0.5f : chefe.transform.position.y - 0.5f;
            for (int i = 0; i < quantidadeProjeteis; i++)
            {
                Vector2 impacto = new Vector2(centroX + UnityEngine.Random.Range(-3.2f, 3.2f), centroY);
                GameObject aviso = chefe.CriarAviso("Aviso de impacto", impacto,
                    new Vector2(raioImpacto * 2f, 0.28f), new Color(1f, 0.12f, 0.36f, 0.62f));
                projeteis.Add(new Projetil
                {
                    impacto = impacto,
                    tempoQueda = intervaloConjuracao * (i + 1),
                    aviso = aviso
                });
            }
        }

        internal bool Atualizar(AtaqueChefeMinotauro chefe, float deltaTime)
        {
            if (!iniciado)
                return true;

            tempo += deltaTime;
            chefe.PararMovimento();
            for (int i = 0; i < projeteis.Count; i++)
            {
                Projetil projetil = projeteis[i];
                if (!projetil.iniciado && tempo >= projetil.tempoQueda)
                {
                    projetil.iniciado = true;
                    projetil.orbe = chefe.CriarEfeito("Projétil mágico caindo",
                        projetil.impacto + Vector2.up * 3f, Vector2.one * 0.55f,
                        new Color(0.62f, 0.3f, 1f, 1f), 2);
                    projetil.posicaoInicial = projetil.orbe.transform.position;
                }

                if (projetil.iniciado && !projetil.atingiu)
                {
                    projetil.tempoAnimacao += deltaTime;
                    float progresso = Mathf.Clamp01(projetil.tempoAnimacao / 0.38f);
                    projetil.orbe.transform.position = Vector2.Lerp(
                        projetil.posicaoInicial, projetil.impacto, progresso);
                    if (progresso >= 1f)
                    {
                        projetil.atingiu = true;
                        chefe.AplicarDanoNaArea(projetil.impacto,
                            Vector2.one * raioImpacto * 2f, dano);
                        chefe.RemoverAviso(projetil.aviso);
                        projetil.aviso = null;
                        if (projetil.orbe != null)
                            UnityEngine.Object.Destroy(projetil.orbe, 0.14f);
                        projetil.orbe = null;
                    }
                }

                projeteis[i] = projetil;
            }

            return tempo >= intervaloConjuracao * quantidadeProjeteis + 0.65f;
        }

        internal void Cancelar(AtaqueChefeMinotauro chefe)
        {
            if (projeteis == null)
                return;

            foreach (Projetil projetil in projeteis)
            {
                chefe.RemoverAviso(projetil.aviso);
                if (projetil.orbe != null)
                    UnityEngine.Object.Destroy(projetil.orbe);
            }

            projeteis.Clear();
            iniciado = false;
        }

        private struct Projetil
        {
            public Vector2 impacto;
            public float tempoQueda;
            public GameObject aviso;
            public GameObject orbe;
            public Vector3 posicaoInicial;
            public float tempoAnimacao;
            public bool iniciado;
            public bool atingiu;
        }
    }
}
