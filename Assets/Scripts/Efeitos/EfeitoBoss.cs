using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Effects
{
    public sealed class EfeitoBoss : MonoBehaviour
    {
        [Header("Raio em queda")]
        [Tooltip("Caminho relativo a Resources, sem extensao.")]
        [SerializeField] private string spritesRaio = "BossMagic/Foundry/LightningBoltFlight/sprite-sheet";
        [SerializeField, Min(0.01f)] private float quadrosPorSegundoRaio = 16.67f;
        [SerializeField, Min(0.01f)] private float duracaoQueda = 0.38f;
        [SerializeField] private Vector3 inicioRaio = new Vector3(0f, 3f, 0f);
        [SerializeField] private Vector3 fimRaio = Vector3.zero;
        [SerializeField] private Vector3 escalaRaio = new Vector3(0.4f, 0.4f, 1f);
        [SerializeField] private float rotacaoRaio = -90f;
        [SerializeField] private Color corRaio = Color.white;

        [Header("Impacto do raio")]
        [Tooltip("Caminho relativo a Resources, sem extensao.")]
        [SerializeField] private string spritesImpacto = "BossMagic/Foundry/LightningBoltImpact/sprite-sheet";
        [SerializeField, Min(0.01f)] private float quadrosPorSegundoImpacto = 16.67f;
        [SerializeField, Min(0f)] private float atrasoImpacto;
        [SerializeField] private Vector3 offsetImpacto = Vector3.zero;
        [SerializeField] private Vector3 escalaImpacto = new Vector3(0.35f, 0.35f, 1f);
        [SerializeField] private float rotacaoImpacto;
        [SerializeField] private Color corImpacto = Color.white;

        [Header("Fumaca final")]
        [Tooltip("Caminho relativo a Resources, sem extensao.")]
        [SerializeField] private string spritesFumaca = "BossMagic/Foundry/SootBurst/sprite-sheet";
        [SerializeField, Min(0.01f)] private float quadrosPorSegundoFumaca = 14.29f;
        [SerializeField, Min(0f)] private float atrasoFumaca = 0.05f;
        [SerializeField] private Vector3 offsetFumaca = new Vector3(0f, 0.15f, 0f);
        [SerializeField] private Vector3 escalaFumaca = new Vector3(0.3f, 0.3f, 1f);
        [SerializeField] private float rotacaoFumaca;
        [SerializeField] private Color corFumaca = Color.white;

        [Header("Execucao")]
        [SerializeField] private bool reproduzirAoIniciar = true;
        [SerializeField] private bool destruirAoTerminar = true;
        [SerializeField] private string camadaOrdenacao = "Default";
        [SerializeField] private int ordemOrdenacao = 110;

        private Coroutine rotina;
        private readonly List<GameObject> visuais = new List<GameObject>();

        private void Start()
        {
            if (reproduzirAoIniciar)
                Reproduzir();
        }

        public void Reproduzir()
        {
            if (rotina != null)
                StopCoroutine(rotina);

            LimparVisuais();
            rotina = StartCoroutine(ReproduzirSequencia());
        }

        public void Reproduzir(Vector3 pontoDeImpacto)
        {
            transform.position = pontoDeImpacto;
            Reproduzir();
        }

        private IEnumerator ReproduzirSequencia()
        {
            Sprite[] quadrosRaio = CarregarSprites(spritesRaio);
            Sprite[] quadrosImpacto = CarregarSprites(spritesImpacto);
            Sprite[] quadrosFumaca = CarregarSprites(spritesFumaca);
            if (quadrosRaio.Length == 0 || quadrosImpacto.Length == 0 || quadrosFumaca.Length == 0)
            {
                rotina = null;
                yield break;
            }

            yield return AnimarRaio(quadrosRaio);
            if (atrasoImpacto > 0f)
                yield return new WaitForSeconds(atrasoImpacto);

            yield return AnimarQuadros("Impacto do raio", quadrosImpacto,
                quadrosPorSegundoImpacto, offsetImpacto, escalaImpacto, rotacaoImpacto, corImpacto);
            if (atrasoFumaca > 0f)
                yield return new WaitForSeconds(atrasoFumaca);

            yield return AnimarQuadros("Fumaca", quadrosFumaca,
                quadrosPorSegundoFumaca, offsetFumaca, escalaFumaca, rotacaoFumaca, corFumaca);

            rotina = null;
            if (destruirAoTerminar)
                Destroy(gameObject);
        }

        private IEnumerator AnimarRaio(Sprite[] quadros)
        {
            GameObject objeto = CriarObjetoVisual("Raio em queda", inicioRaio,
                escalaRaio, rotacaoRaio, corRaio);
            SpriteRenderer renderer = objeto.GetComponent<SpriteRenderer>();
            float decorrido = 0f;
            float duracao = Mathf.Max(0.01f, duracaoQueda);
            float fps = Mathf.Max(0.01f, quadrosPorSegundoRaio);

            while (decorrido < duracao)
            {
                int indice = Mathf.FloorToInt(decorrido * fps) % quadros.Length;
                renderer.sprite = quadros[indice];
                objeto.transform.localPosition = Vector3.Lerp(
                    inicioRaio, fimRaio, Mathf.Clamp01(decorrido / duracao));
                decorrido += Time.deltaTime;
                yield return null;
            }

            objeto.transform.localPosition = fimRaio;
            DestruirVisual(objeto);
        }

        private IEnumerator AnimarQuadros(string nome, Sprite[] quadros, float quadrosPorSegundo,
            Vector3 offset, Vector3 escala, float rotacao, Color cor)
        {
            GameObject objeto = CriarObjetoVisual(nome, offset, escala, rotacao, cor);
            SpriteRenderer renderer = objeto.GetComponent<SpriteRenderer>();
            float duracaoQuadro = 1f / Mathf.Max(0.01f, quadrosPorSegundo);

            for (int i = 0; i < quadros.Length; i++)
            {
                renderer.sprite = quadros[i];
                yield return new WaitForSeconds(duracaoQuadro);
            }

            DestruirVisual(objeto);
        }

        private GameObject CriarObjetoVisual(string nome, Vector3 offset,
            Vector3 escala, float rotacao, Color cor)
        {
            GameObject objeto = new GameObject(nome);
            objeto.transform.SetParent(transform, false);
            objeto.transform.localPosition = offset;
            objeto.transform.localScale = escala;
            objeto.transform.localRotation = Quaternion.Euler(0f, 0f, rotacao);

            SpriteRenderer renderer = objeto.AddComponent<SpriteRenderer>();
            renderer.color = cor;
            renderer.sortingLayerName = camadaOrdenacao;
            renderer.sortingOrder = ordemOrdenacao;
            visuais.Add(objeto);
            return objeto;
        }

        private void DestruirVisual(GameObject objeto)
        {
            visuais.Remove(objeto);
            if (objeto != null)
                Destroy(objeto);
        }

        private void LimparVisuais()
        {
            foreach (GameObject objeto in visuais)
                if (objeto != null)
                    Destroy(objeto);
            visuais.Clear();
        }

        private Sprite[] CarregarSprites(string caminho)
        {
            Sprite[] sprites = Resources.LoadAll<Sprite>(caminho);
            if (sprites.Length == 0)
            {
                Debug.LogError("Nenhum quadro de efeito foi encontrado em Resources/" +
                    caminho + ". Importe o spritesheet PVFX e confira o caminho no Inspector.", this);
                return sprites;
            }

            Array.Sort(sprites, (a, b) => string.CompareOrdinal(a.name, b.name));
            return sprites;
        }
    }
}
