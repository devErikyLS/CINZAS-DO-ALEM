using System.Collections.Generic;
using Game.Combate;
using UnityEngine;

namespace Game.Enemies
{
    [RequireComponent(typeof(Vida), typeof(Rigidbody2D))]
    public sealed class AtaqueChefeMinotauro : MonoBehaviour
    {
        private enum Padrao { Nenhum, Martelo, Investida, Magia }

        [SerializeField] private AtaqueMarteloMinotauro ataqueMartelo = new AtaqueMarteloMinotauro();
        [SerializeField] private AtaqueInvestidaMinotauro ataqueInvestida = new AtaqueInvestidaMinotauro();
        [SerializeField] private AtaqueMagiaMinotauro ataqueMagia = new AtaqueMagiaMinotauro();
        [Header("Ritmo")]
        [SerializeField, Min(0.1f)] private float recuperacao = 1.15f;
        [SerializeField, Min(0.1f)] private float intervaloAtaques = 0.65f;

        private readonly List<GameObject> avisos = new List<GameObject>();
        private static Sprite spriteCirculo;
        private Transform alvo;
        private Vida vidaAlvo;
        private Rigidbody2D corpo;
        private Animador2D animador;
        private Padrao padrao;
        private float cooldown;
        private float direcao = 1f;
        private int proximoPadrao;
        private bool mostrarAvisoInicial;

        public bool Ocupado => padrao != Padrao.Nenhum;

        internal Transform Alvo => alvo;
        internal Vida VidaAlvo => vidaAlvo;
        internal Rigidbody2D Corpo => corpo;
        internal Animador2D Animador => animador;
        internal float Direcao => direcao;

        public void DefinirAlvo(Transform novoAlvo)
        {
            alvo = novoAlvo;
            vidaAlvo = novoAlvo == null ? null : novoAlvo.GetComponentInParent<Vida>();
            if (novoAlvo == null)
            {
                mostrarAvisoInicial = false;
                if (Ocupado)
                    EncerrarPadrao();
                return;
            }

            if (!Ocupado && !mostrarAvisoInicial)
            {
                mostrarAvisoInicial = true;
                Iniciar(Padrao.Magia);
            }
        }

        private void Awake()
        {
            corpo = GetComponent<Rigidbody2D>();
            animador = GetComponent<Animador2D>();
            CriarSpriteCirculo();
        }

        private void FixedUpdate()
        {
            if (alvo == null || vidaAlvo == null || vidaAlvo.EstaMorto)
            {
                if (Ocupado)
                    EncerrarPadrao();
                cooldown = 0f;
                return;
            }

            if (Ocupado)
            {
                AtualizarPadrao(Time.fixedDeltaTime);
                return;
            }

            cooldown -= Time.fixedDeltaTime;
            Vector2 delta = (Vector2)alvo.position - corpo.position;
            if (Mathf.Abs(delta.x) > 0.05f)
                direcao = Mathf.Sign(delta.x);
            if (cooldown <= 0f)
                IniciarProximoPadrao(delta);
        }

        public bool TentarAtaque(float direcaoAlvo)
        {
            return Ocupado;
        }

        private void IniciarProximoPadrao(Vector2 delta)
        {
            if (proximoPadrao == 0 && Mathf.Abs(delta.x) <= ataqueMartelo.Alcance + 0.8f)
                Iniciar(Padrao.Martelo);
            else if (proximoPadrao == 1)
                Iniciar(Padrao.Investida);
            else
                Iniciar(Padrao.Magia);

            proximoPadrao = (proximoPadrao + 1) % 3;
            mostrarAvisoInicial = false;
        }

        private void Iniciar(Padrao novoPadrao)
        {
            padrao = novoPadrao;
            corpo.linearVelocity = new Vector2(0f, corpo.linearVelocity.y);
            animador?.DefinirDirecao(new Vector2(direcao, 0f));

            switch (padrao)
            {
                case Padrao.Martelo:
                    ataqueMartelo.Iniciar(this);
                    break;
                case Padrao.Investida:
                    ataqueInvestida.Iniciar(this);
                    break;
                case Padrao.Magia:
                    ataqueMagia.Iniciar(this);
                    break;
            }
        }

        private void AtualizarPadrao(float deltaTime)
        {
            bool concluido;
            switch (padrao)
            {
                case Padrao.Martelo:
                    concluido = ataqueMartelo.Atualizar(this, deltaTime);
                    break;
                case Padrao.Investida:
                    concluido = ataqueInvestida.Atualizar(this, deltaTime);
                    break;
                case Padrao.Magia:
                    concluido = ataqueMagia.Atualizar(this, deltaTime);
                    break;
                default:
                    return;
            }

            if (concluido)
                IrParaRecuperacao();
        }

        private void IrParaRecuperacao()
        {
            EncerrarPadrao();
            cooldown = recuperacao + intervaloAtaques;
        }

        private void EncerrarPadrao()
        {
            padrao = Padrao.Nenhum;
            corpo.linearVelocity = new Vector2(0f, corpo.linearVelocity.y);
            ataqueMagia.Cancelar(this);
            RemoverAvisos();
        }

        internal void PararMovimento()
        {
            corpo.linearVelocity = new Vector2(0f, corpo.linearVelocity.y);
        }

        internal GameObject CriarAviso(string nome, Vector2 posicao, Vector2 tamanho, Color cor, int ordem = -1)
        {
            GameObject aviso = CriarMarcador(nome, posicao, tamanho, cor, ordem);
            avisos.Add(aviso);
            return aviso;
        }

        internal GameObject CriarEfeito(string nome, Vector2 posicao, Vector2 tamanho, Color cor, int ordem)
        {
            return CriarMarcador(nome, posicao, tamanho, cor, ordem);
        }

        internal void RemoverAviso(GameObject aviso)
        {
            avisos.Remove(aviso);
            if (aviso != null)
                Destroy(aviso);
        }

        internal void DefinirAvisos(bool ativo)
        {
            foreach (GameObject aviso in avisos)
                if (aviso != null)
                    aviso.SetActive(ativo);
        }

        internal void RemoverAvisos()
        {
            foreach (GameObject aviso in avisos)
                if (aviso != null)
                    Destroy(aviso);
            avisos.Clear();
        }

        internal float AlturaIndicador()
        {
            return alvo != null ? alvo.position.y - 0.5f : transform.position.y - 0.5f;
        }

        internal bool TentarObterPontoNoChao(float x, out Vector2 ponto)
        {
            ponto = default;
            if (alvo == null)
                return false;

            Rigidbody2D corpoAlvo = alvo.GetComponentInParent<Rigidbody2D>();
            Vector2 origem = new Vector2(x, Mathf.Max(alvo.position.y, transform.position.y) + 100f);
            RaycastHit2D[] impactos = Physics2D.RaycastAll(origem, Vector2.down);
            float menorDistancia = float.PositiveInfinity;
            bool encontrouChao = false;

            foreach (RaycastHit2D impacto in impactos)
            {
                Collider2D colisor = impacto.collider;
                if (colisor == null || colisor.isTrigger ||
                    colisor.attachedRigidbody == corpoAlvo || impacto.normal.y < 0.45f ||
                    impacto.distance >= menorDistancia)
                    continue;

                ponto = impacto.point;
                menorDistancia = impacto.distance;
                encontrouChao = true;
            }

            return encontrouChao;
        }

        internal float AlturaAlvoAcimaDoChao()
        {
            if (alvo == null)
                return 0f;

            Collider2D colisor = vidaAlvo != null
                ? vidaAlvo.GetComponentInChildren<Collider2D>()
                : alvo.GetComponentInChildren<Collider2D>();
            if (colisor == null || !TentarObterPontoNoChao(alvo.position.x, out Vector2 chao))
                return 0f;

            return Mathf.Max(0f, colisor.bounds.min.y - chao.y);
        }

        internal void AplicarDanoNaArea(Vector2 centro, Vector2 tamanho, float amount)
        {
            if (vidaAlvo == null || vidaAlvo.EstaMorto)
                return;

            Collider2D col = vidaAlvo.GetComponent<Collider2D>();
            if (col == null)
                col = vidaAlvo.GetComponentInChildren<Collider2D>();
            if (col == null)
                return;

            Vector2 ponto = col.ClosestPoint(centro);
            if (Mathf.Abs(ponto.y - centro.y) <= tamanho.y * 0.5f + col.bounds.size.y * 0.15f &&
                Mathf.Abs(ponto.x - centro.x) <= tamanho.x * 0.5f)
                vidaAlvo.ReceberDano(amount);
        }

        private GameObject CriarMarcador(string nome, Vector2 posicao, Vector2 tamanho, Color cor, int ordem)
        {
            GameObject marcador = new GameObject(nome);
            marcador.transform.position = posicao;
            marcador.transform.localScale = new Vector3(tamanho.x, tamanho.y, 1f);
            SpriteRenderer renderer = marcador.AddComponent<SpriteRenderer>();
            renderer.sprite = spriteCirculo;
            renderer.color = cor;
            renderer.sortingOrder = ordem + 100;
            return marcador;
        }

        private void OnDisable()
        {
            if (corpo != null)
                EncerrarPadrao();
            else
                RemoverAvisos();
        }

        private void OnDestroy()
        {
            if (spriteCirculo != null)
                Destroy(spriteCirculo);
        }

        private static void CriarSpriteCirculo()
        {
            if (spriteCirculo != null)
                return;

            const int tamanho = 32;
            Texture2D textura = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false);
            textura.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < tamanho; y++)
            for (int x = 0; x < tamanho; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f));
                textura.SetPixel(x, y, d <= 15f ? Color.white : Color.clear);
            }

            textura.Apply();
            spriteCirculo = Sprite.Create(textura, new Rect(0, 0, tamanho, tamanho),
                new Vector2(0.5f, 0.5f), 32f);
        }
    }
}
