using Game.Combate;
using Game.Enemies;
using Game.Player;
using UnityEngine;

namespace Game.Demo
{
    /// <summary>Monta em tempo de execução um exemplo de combate em plataforma com rolagem lateral.</summary>
    public sealed partial class InicializadorDemoInimigos : MonoBehaviour
    {
        private GameObject raizArena;
        private Camera cameraCena;
        private GameObject raizMundoDaCena;
        private Transform jogadorDaCena;
        private Transform inimigoMachadoDaCena;
        private Transform magaDaCena;
        private Transform chefeDaCena;
        private Vector3 posicaoInicialJogador;
        private Vector3 posicaoInicialInimigoMachado;
        private Vector3 posicaoInicialMaga;
        private Vector3 posicaoInicialChefe;
        private Vector3 escalaInicialChefe;
        private Vida vidaJogador;
        private Vida vidaChefe;
        private Vida vidaPrimeiroInimigo;
        private Transform alvoCamera;
        private Vector3 deslocamentoCamera;
        private Vector3 posicaoInicialCameraMenu;
        private Sprite spriteAlternativo;
        private Sprite spriteQuadrado;
        private int idPartidaAtiva;
        private float tempoRestanteTremorCamera;
        private float duracaoTremorCamera;
        private float intensidadeTremorCamera;
        private Vector3 posicaoBaseCamera;

        private void Start()
        {
            cameraCena = GetComponent<Camera>();
            if (cameraCena != null)
            {
                cameraCena.orthographic = true;
                cameraCena.orthographicSize = 11.8f;
                cameraCena.backgroundColor = new Color(0.12f, 0.16f, 0.19f);
            }
            posicaoInicialCameraMenu = new Vector3(1f, 0f, transform.position.z);
            transform.position = posicaoInicialCameraMenu;
            posicaoBaseCamera = posicaoInicialCameraMenu;

            // A cena inicia diretamente na partida, sem menu ou camada de UI Toolkit.
            raizMundoDaCena = GameObject.Find("World - Cinzas do Além");
            bool possuiPersonagensDaCena = raizMundoDaCena != null && LocalizarPersonagensDaCena();
            if (!possuiPersonagensDaCena)
            {
                raizMundoDaCena = null;
                spriteAlternativo = CriarSpriteCircular();
                spriteQuadrado = CriarSpriteQuadrado();
            }

            Time.timeScale = 1f;
            IniciarPartida(1);
        }

        private void IniciarPartida(int idPartida)
        {
            if (raizMundoDaCena != null)
            {
                IniciarPartidaComPersonagensDaCena(idPartida);
                return;
            }

            LimparArena();
            idPartidaAtiva = idPartida;
            if (cameraCena != null)
                cameraCena.orthographicSize = 5.2f;
            raizArena = new GameObject("Arena - Plataforma 2D");
            ConstruirFase();

            GameObject jogador = CriarPersonagem("Protagonista", new Vector2(-12f, -2.55f), spriteAlternativo,
                Color.white, 5f, new Vector2(0.52f, 1f), raizArena.transform);
            vidaJogador = jogador.GetComponent<Vida>();
            vidaJogador.DefinirAtrasoDestruicaoAoMorrer(1.1f);
            vidaJogador.VidaAlterada += AoJogadorReceberDano;
            jogador.AddComponent<BarraVida2D>();
            jogador.AddComponent<Animador2D>().Inicializar("Characters/Samurai");
            AlinharPersonagemAoChao(jogador.transform);
            jogador.AddComponent<AtaqueCorpoACorpo2D>().Configurar(1.5f, 0.35f, 0.18f,
                new Vector2(0.65f, 0.55f), 0.05f, 0.12f, 0.42f);
            jogador.AddComponent<BasicPlayerController>();
            alvoCamera = jogador.transform;
            deslocamentoCamera = new Vector3(0f, 0.6f, 0f);
            transform.position = jogador.transform.position + deslocamentoCamera + Vector3.forward * transform.position.z;
            posicaoBaseCamera = transform.position;

            GameObject primeiroInimigo = CriarInimigoEsqueleto(new Vector2(-1.5f, -2.55f), jogador.transform);
            vidaPrimeiroInimigo = primeiroInimigo.GetComponent<Vida>();
            vidaPrimeiroInimigo.VidaAlterada += AoInimigoReceberDano;

            CriarInimigoMago(new Vector2(5.5f, -2.45f), jogador.transform);
            GameObject chefe = CriarChefeFinal(new Vector2(15f, -1.9f), raizArena.transform,
                jogador.transform);
            vidaChefe = chefe.GetComponent<Vida>();
            vidaChefe.VidaAlterada += AoChefeReceberDano;

        }

        private bool LocalizarPersonagensDaCena()
        {
            jogadorDaCena = raizMundoDaCena.GetComponentInChildren<BasicPlayerController>(true)?.transform;
            inimigoMachadoDaCena = raizMundoDaCena.GetComponentInChildren<MovimentoInimigoMachado>(true)?.transform;
            magaDaCena = raizMundoDaCena.GetComponentInChildren<MovimentoInimigoMago>(true)?.transform;
            chefeDaCena = raizMundoDaCena.GetComponentInChildren<MovimentoChefeMinotauro>(true)?.transform;
            if (jogadorDaCena == null || inimigoMachadoDaCena == null || magaDaCena == null || chefeDaCena == null)
            {
                Debug.LogError("O objeto World - Cinzas do Além precisa conter um jogador, um esqueleto, uma Kitsune e um chefe minotauro.");
                return false;
            }

            posicaoInicialJogador = jogadorDaCena.localPosition;
            posicaoInicialInimigoMachado = inimigoMachadoDaCena.localPosition;
            posicaoInicialMaga = magaDaCena.localPosition;
            posicaoInicialChefe = chefeDaCena.localPosition;
            escalaInicialChefe = chefeDaCena.localScale;
            return true;
        }

        private void IniciarPartidaComPersonagensDaCena(int idPartida)
        {
            Time.timeScale = 1f;
            LimparArena();
            idPartidaAtiva = idPartida;
            raizMundoDaCena.SetActive(true);
            ConfigurarPersonagensDaCena(true);
            alvoCamera = jogadorDaCena;
            deslocamentoCamera = new Vector3(0f, 0.6f, 0f);
            if (cameraCena != null)
                cameraCena.orthographicSize = 5.2f;
            transform.position = jogadorDaCena.position + deslocamentoCamera + Vector3.forward * transform.position.z;
            posicaoBaseCamera = transform.position;
            vidaJogador.VidaAlterada += AoJogadorReceberDano;
            vidaPrimeiroInimigo.VidaAlterada += AoInimigoReceberDano;
            vidaChefe.VidaAlterada += AoChefeReceberDano;
        }

        private void ConfigurarPersonagensDaCena(bool partidaEmAndamento)
        {
            jogadorDaCena.localPosition = posicaoInicialJogador;
            inimigoMachadoDaCena.localPosition = posicaoInicialInimigoMachado;
            magaDaCena.localPosition = posicaoInicialMaga;
            chefeDaCena.localPosition = posicaoInicialChefe;
            chefeDaCena.localScale = escalaInicialChefe;

            vidaJogador = jogadorDaCena.GetComponent<Vida>();
            vidaPrimeiroInimigo = inimigoMachadoDaCena.GetComponent<Vida>();
            vidaChefe = chefeDaCena.GetComponent<Vida>();
            ReiniciarPersonagemDaCena(jogadorDaCena, vidaJogador, "Characters/Samurai", "Attack_1");
            ReiniciarPersonagemDaCena(inimigoMachadoDaCena, vidaPrimeiroInimigo,
                "Characters/SkeletonWarrior", "Attack_1");
            ReiniciarPersonagemDaCena(magaDaCena, magaDaCena.GetComponent<Vida>(),
                "Characters/Kitsune", "Attack_1");
            ReiniciarPersonagemDaCena(chefeDaCena, vidaChefe, "Characters/Minotaur", "Attack");
            AlinharPersonagemAoChao(jogadorDaCena);
            AlinharPersonagemAoChao(chefeDaCena);
            ConfigurarBarraVida(inimigoMachadoDaCena, 0.9f, 0.09f, 0.9f, new Color(0.2f, 0.9f, 0.28f));
            ConfigurarBarraVida(magaDaCena, 0.9f, 0.09f, 0.9f, new Color(0.2f, 0.9f, 0.28f));
            ConfigurarBarraVidaChefe(chefeDaCena);

            AtaqueCorpoACorpo2D ataqueJogador = jogadorDaCena.GetComponent<AtaqueCorpoACorpo2D>();
            ataqueJogador.ReiniciarParaNovaPartida();
            AtaqueCorpoACorpo2D ataqueInimigo = inimigoMachadoDaCena.GetComponent<AtaqueCorpoACorpo2D>();
            ataqueInimigo.ReiniciarParaNovaPartida();

            inimigoMachadoDaCena.GetComponent<MovimentoInimigoMachado>().DefinirAlvo(jogadorDaCena);
            magaDaCena.GetComponent<MovimentoInimigoMago>().DefinirAlvo(jogadorDaCena);
            chefeDaCena.GetComponent<MovimentoChefeMinotauro>().DefinirAlvo(partidaEmAndamento ? jogadorDaCena : null);
            BasicPlayerController controlesJogador = jogadorDaCena.GetComponent<BasicPlayerController>();
            controlesJogador.ReiniciarParaNovaPartida();
            controlesJogador.enabled = partidaEmAndamento;

        }

        private static void ReiniciarPersonagemDaCena(Transform personagem, Vida vida,
            string pastaAnimacao, string nomeAnimacaoAtaque)
        {
            vida.ReiniciarParaNovaPartida(vida.VidaMaxima);
            Animador2D animador = personagem.GetComponent<Animador2D>();
            animador.Inicializar(pastaAnimacao, nomeAnimacaoAtaque);
            animador.ReiniciarParaNovaPartida();
            Rigidbody2D corpoFisico = personagem.GetComponent<Rigidbody2D>();
            corpoFisico.linearVelocity = Vector2.zero;
            corpoFisico.angularVelocity = 0f;
            corpoFisico.position = personagem.position;
        }

    }
}
