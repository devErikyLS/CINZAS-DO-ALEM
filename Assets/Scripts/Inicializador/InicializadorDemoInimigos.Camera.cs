using UnityEngine;

namespace Game.Demo
{
    public sealed partial class InicializadorDemoInimigos
    {
        private void LateUpdate()
        {
            if (alvoCamera != null)
            {
                Vector3 posicaoAlvo = alvoCamera.position + deslocamentoCamera;
                posicaoAlvo.z = transform.position.z;
                posicaoBaseCamera = Vector3.Lerp(posicaoBaseCamera, posicaoAlvo,
                    1f - Mathf.Exp(-5f * Time.deltaTime));
            }

            if (tempoRestanteTremorCamera > 0f)
            {
                tempoRestanteTremorCamera = Mathf.Max(0f, tempoRestanteTremorCamera - Time.unscaledDeltaTime);
                float fatorTremor = duracaoTremorCamera > 0f ? tempoRestanteTremorCamera / duracaoTremorCamera : 0f;
                Vector2 deslocamento = Random.insideUnitCircle * (intensidadeTremorCamera * fatorTremor);
                transform.position = posicaoBaseCamera + new Vector3(deslocamento.x, deslocamento.y, 0f);
            }
            else
            {
                transform.position = posicaoBaseCamera;
                intensidadeTremorCamera = 0f;
                duracaoTremorCamera = 0f;
            }
        }

        private void AoJogadorReceberDano(float vidaAtual, float vidaMaxima)
        {
            TremerCamera(0.16f, 0.18f);
        }

        private void AoInimigoReceberDano(float vidaAtual, float vidaMaxima)
        {
            TremerCamera(0.07f, 0.12f);
        }

        private void AoChefeReceberDano(float vidaAtual, float vidaMaxima)
        {
            TremerCamera(0.11f, 0.15f);
        }

        private void TremerCamera(float intensidade, float duracao)
        {
            intensidadeTremorCamera = Mathf.Max(intensidadeTremorCamera, intensidade);
            duracaoTremorCamera = Mathf.Max(duracaoTremorCamera, duracao);
            tempoRestanteTremorCamera = Mathf.Max(tempoRestanteTremorCamera, duracao);
        }
    }
}
