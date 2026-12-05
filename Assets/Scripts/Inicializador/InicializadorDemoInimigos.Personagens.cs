using Game.Combate;
using Game.Enemies;
using UnityEngine;

namespace Game.Demo
{
    public sealed partial class InicializadorDemoInimigos
    {
        private static void AlinharPersonagemAoChao(Transform personagem)
        {
            Collider2D colisorCorporal = null;
            foreach (Collider2D candidato in personagem.GetComponents<Collider2D>())
            {
                if (candidato.enabled && !candidato.isTrigger)
                {
                    colisorCorporal = candidato;
                    break;
                }
            }

            Rigidbody2D corpoFisico = personagem.GetComponent<Rigidbody2D>();
            SpriteRenderer spriteVisual = personagem.GetComponent<SpriteRenderer>();
            GameObject objetoChao = GameObject.Find("Chao de pedra");
            Collider2D colisorChao = objetoChao != null ? objetoChao.GetComponent<Collider2D>() : null;
            if (colisorCorporal == null || corpoFisico == null || spriteVisual == null || spriteVisual.sprite == null || colisorChao == null)
            {
                Debug.LogError("Nao foi possivel alinhar " + personagem.name + " ao chao: falta sprite, colisor ou piso.", personagem);
                return;
            }

            CapsuleCollider2D colisorCapsula = colisorCorporal as CapsuleCollider2D;
            BoxCollider2D colisorCaixa = colisorCorporal as BoxCollider2D;
            float escalaVertical = Mathf.Max(0.0001f, Mathf.Abs(personagem.lossyScale.y));
            float alturaPersonagem = spriteVisual.bounds.size.y / escalaVertical;
            if (colisorCapsula != null)
            {
                Vector2 tamanho = colisorCapsula.size;
                tamanho.y = alturaPersonagem;
                colisorCapsula.size = tamanho;
            }
            else if (colisorCaixa != null)
            {
                Vector2 tamanho = colisorCaixa.size;
                tamanho.y = alturaPersonagem;
                colisorCaixa.size = tamanho;
            }
            else
            {
                Debug.LogError("O colisor de " + personagem.name + " precisa ser CapsuleCollider2D ou BoxCollider2D.", personagem);
                return;
            }

            Vector2 deslocamento = colisorCorporal.offset;
            deslocamento.y = 0f;
            colisorCorporal.offset = deslocamento;
            corpoFisico.constraints &= ~RigidbodyConstraints2D.FreezePositionY;
            corpoFisico.linearVelocity = Vector2.zero;
            corpoFisico.position = personagem.position;
            Physics2D.SyncTransforms();

            Vector3 posicao = personagem.position;
            posicao.y += colisorChao.bounds.max.y - spriteVisual.bounds.min.y;
            personagem.position = posicao;
            corpoFisico.position = new Vector2(posicao.x, posicao.y);
            corpoFisico.WakeUp();
            Physics2D.SyncTransforms();
        }

        private static void ConfigurarBarraVida(Transform personagem, float largura, float altura,
            float deslocamento, Color cor)
        {
            BarraVida2D barra = personagem.GetComponent<BarraVida2D>();
            if (barra == null)
                barra = personagem.gameObject.AddComponent<BarraVida2D>();
            barra.Configurar(largura, altura, deslocamento, cor);
        }

        private static void ConfigurarBarraVidaChefe(Transform chefe)
        {
            BarraVida2D barra = chefe.GetComponent<BarraVida2D>();
            if (barra == null)
                barra = chefe.gameObject.AddComponent<BarraVida2D>();

            Texture2D barraVermelha = Resources.Load<Texture2D>("BossHealthBar/MinotaurHpRed");
            if (barraVermelha == null)
            {
                Debug.LogError("Nao foi possivel carregar Resources/BossHealthBar/MinotaurHpRed.png.");
                barra.Configurar(3f, 0.2f, -0.4f, new Color(0.95f, 0.18f, 0.22f));
                return;
            }

            barra.ConfigurarChefe(barraVermelha, 3f);
        }

        private GameObject CriarInimigoEsqueleto(Vector2 posicao, Transform alvo)
        {
            GameObject inimigo = CriarPersonagem("Inimigo terrestre 01 - Esqueleto com machado", posicao,
                spriteAlternativo, Color.white, 3f, new Vector2(0.72f, 0.86f), raizArena.transform);
            inimigo.AddComponent<Animador2D>().Inicializar("Characters/SkeletonWarrior");
            inimigo.AddComponent<AtaqueCorpoACorpo2D>().Configurar(1f, 1.2f, 0.95f,
                new Vector2(1.1f, 0.72f), 0.34f, 0.16f, 0.64f);
            inimigo.AddComponent<BarraVida2D>().Configurar(0.9f, 0.09f, 0.9f, new Color(0.2f, 0.9f, 0.28f));
            inimigo.AddComponent<MovimentoInimigoMachado>().DefinirAlvo(alvo);
            return inimigo;
        }

        private GameObject CriarInimigoMago(Vector2 posicao, Transform alvo)
        {
            GameObject maga = CriarPersonagem("Inimigo comum 02 - Kitsune maga", posicao,
                spriteAlternativo, Color.white, 8f,
                new Vector2(0.58f, 0.88f), raizArena.transform);
            maga.transform.localScale = Vector3.one * 1.2f;
            maga.GetComponent<Vida>().DefinirAtrasoDestruicaoAoMorrer(1.1f);
            maga.AddComponent<BarraVida2D>().Configurar(0.9f, 0.09f, 0.9f, new Color(0.2f, 0.9f, 0.28f));
            maga.AddComponent<Animador2D>().Inicializar("Characters/Kitsune", "Attack_1");
            maga.AddComponent<MovimentoInimigoMago>().DefinirAlvo(alvo);
            return maga;
        }

        private GameObject CriarChefeFinal(Vector2 posicao, Transform pai, Transform alvo)
        {
            GameObject chefe = CriarPersonagem("Chefe final - Minotauro", posicao, null,
                Color.white, 32f, new Vector2(0.9f, 1.25f), pai);
            chefe.transform.localScale = Vector3.one * 1.85f;
            Vida vidaChefe = chefe.GetComponent<Vida>();
            ConfigurarBarraVidaChefe(chefe.transform);
            // O chefe da cena é reiniciado para uma nova partida ao voltar ao menu.
            vidaChefe.DefinirPersistenciaAoMorrer(true);
            chefe.AddComponent<Animador2D>().Inicializar("Characters/Minotaur", "Attack", 10f);
            AlinharPersonagemAoChao(chefe.transform);
            chefe.AddComponent<MovimentoChefeMinotauro>().DefinirAlvo(alvo);
            return chefe;
        }

        private static GameObject CriarPersonagem(string nomePersonagem, Vector2 posicao, Sprite sprite,
            Color cor, float quantidadeVida, Vector2 tamanhoCorpo, Transform pai)
        {
            GameObject personagem = new GameObject(nomePersonagem);
            personagem.transform.SetParent(pai, false);
            personagem.transform.position = posicao;

            SpriteRenderer renderizador = personagem.AddComponent<SpriteRenderer>();
            renderizador.sprite = sprite;
            renderizador.color = cor;

            CapsuleCollider2D colisor = personagem.AddComponent<CapsuleCollider2D>();
            colisor.direction = CapsuleDirection2D.Vertical;
            colisor.size = tamanhoCorpo;

            Rigidbody2D corpoFisico = personagem.AddComponent<Rigidbody2D>();
            corpoFisico.gravityScale = 3f;
            corpoFisico.interpolation = RigidbodyInterpolation2D.Interpolate;
            corpoFisico.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            corpoFisico.constraints = RigidbodyConstraints2D.FreezeRotation;

            personagem.AddComponent<VerificacaoChao2D>();
            Vida vida = personagem.AddComponent<Vida>();
            vida.DefinirVidaMaxima(quantidadeVida);
            return personagem;
        }
    }
}
