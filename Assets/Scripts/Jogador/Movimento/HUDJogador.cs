using UnityEngine;

using UnityEngine.UI;

public class HUDJogador : MonoBehaviour
{
    [Header("Barras / Elementos Visuais")]
    [SerializeField] private Image barraVidaFill;
    [SerializeField] private Image barraEstaminaFill;

    public void AtualizarVida(float vidaAtual, float vidaMaxima)
    {
        if (barraVidaFill == null || vidaMaxima <= 0f) return;

        barraVidaFill.fillAmount = Mathf.Clamp01(vidaAtual / vidaMaxima);
    }

    public void AtualizarEstamina(float estaminaAtual, float estaminaMaxima)
    {
        if (barraEstaminaFill == null || estaminaMaxima <= 0f) return;

        barraEstaminaFill.fillAmount = Mathf.Clamp01(estaminaAtual / estaminaMaxima);
    }
}