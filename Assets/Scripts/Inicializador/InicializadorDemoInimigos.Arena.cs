using UnityEngine;

namespace Game.Demo
{
    public sealed partial class InicializadorDemoInimigos
    {
        private void ConstruirFase()
        {
            CriarBlocoSolido("Chao de pedra", new Vector2(1f, -3.55f), new Vector2(40f, 0.9f),
                new Color(0.2f, 0.3f, 0.25f), new Color(0.35f, 0.46f, 0.34f));
        }

        private void CriarBlocoSolido(string nomeBloco, Vector2 centro, Vector2 tamanho, Color corPedra, Color corBorda)
        {
            GameObject bloco = new GameObject(nomeBloco);
            bloco.transform.SetParent(raizArena.transform, false);
            bloco.transform.position = new Vector3(centro.x, centro.y, 1f);

            BoxCollider2D colisor = bloco.AddComponent<BoxCollider2D>();
            colisor.size = tamanho;

            GameObject spriteVisual = new GameObject("Pedra");
            spriteVisual.transform.SetParent(bloco.transform, false);
            spriteVisual.transform.localPosition = new Vector3(0f, 0f, 0.1f);
            spriteVisual.transform.localScale = new Vector3(tamanho.x / 2f, tamanho.y / 2f, 1f);
            SpriteRenderer renderizador = spriteVisual.AddComponent<SpriteRenderer>();
            renderizador.sprite = spriteQuadrado;
            renderizador.color = corPedra;
            renderizador.sortingOrder = -5;

            if (tamanho.y < 1.2f)
            {
                GameObject borda = new GameObject("Borda superior");
                borda.transform.SetParent(bloco.transform, false);
                borda.transform.localPosition = new Vector3(0f, tamanho.y * 0.5f - 0.045f, 0f);
                borda.transform.localScale = new Vector3(tamanho.x / 2f, 0.045f, 1f);
                SpriteRenderer renderizadorBorda = borda.AddComponent<SpriteRenderer>();
                renderizadorBorda.sprite = spriteQuadrado;
                renderizadorBorda.color = corBorda;
                renderizadorBorda.sortingOrder = -4;
            }
        }

        private void LimparArena()
        {
            if (vidaJogador != null)
            {
                vidaJogador.VidaAlterada -= AoJogadorReceberDano;
            }
            if (vidaPrimeiroInimigo != null)
                vidaPrimeiroInimigo.VidaAlterada -= AoInimigoReceberDano;
            if (vidaChefe != null)
            {
                vidaChefe.VidaAlterada -= AoChefeReceberDano;
            }

            vidaJogador = null;
            vidaChefe = null;
            vidaPrimeiroInimigo = null;
            alvoCamera = null;
            tempoRestanteTremorCamera = 0f;
            duracaoTremorCamera = 0f;
            intensidadeTremorCamera = 0f;
            posicaoBaseCamera = transform.position;

            if (raizArena != null)
            {
                raizArena.SetActive(false);
                Destroy(raizArena);
                raizArena = null;
            }
        }

        private void OnDestroy()
        {
            LimparArena();
            DestruirSpriteTemporario(spriteAlternativo);
            DestruirSpriteTemporario(spriteQuadrado);
            Time.timeScale = 1f;
        }

        private static void DestruirSpriteTemporario(Sprite sprite)
        {
            if (sprite == null)
                return;

            Texture2D textura = sprite.texture;
            Destroy(sprite);
            if (textura != null)
                Destroy(textura);
        }

        private static Sprite CriarSpriteCircular()
        {
            const int tamanho = 32;
            Texture2D textura = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false);
            textura.filterMode = FilterMode.Point;
            Vector2 centro = new Vector2((tamanho - 1) * 0.5f, (tamanho - 1) * 0.5f);
            float raio = tamanho * 0.46f;

            for (int linha = 0; linha < tamanho; linha++)
            for (int coluna = 0; coluna < tamanho; coluna++)
            {
                float distancia = Vector2.Distance(new Vector2(coluna, linha), centro);
                textura.SetPixel(coluna, linha, distancia <= raio ? Color.white : Color.clear);
            }

            textura.Apply();
            return Sprite.Create(textura, new Rect(0, 0, tamanho, tamanho), new Vector2(0.5f, 0.5f), tamanho);
        }

        private static Sprite CriarSpriteQuadrado()
        {
            Texture2D textura = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            textura.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            textura.Apply();
            return Sprite.Create(textura, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 1f);
        }
    }
}
