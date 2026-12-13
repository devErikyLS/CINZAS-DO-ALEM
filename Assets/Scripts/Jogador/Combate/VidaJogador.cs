using System.Collections;
using UnityEngine;

public class VidaJogador : MonoBehaviour
{
    [Header("Configurações de Vida")]
    [SerializeField] private int vidaMaxima = 100;
    [SerializeField] private float tempoInvencivel = 0.8f;

    private int vidaAtual;
    private bool estaInvencivel = false;

    private void Awake()
    {
        vidaAtual = vidaMaxima;
    }

    public void ReceberDano(int quantidadeDano)
    {
        if (estaInvencivel || vidaAtual <= 0) return;

        vidaAtual -= quantidadeDano;
        Debug.Log($"Jogador recebeu {quantidadeDano} de dano. Vida restante: {vidaAtual}");

        if (vidaAtual <= 0)
        {
            Morrer();
        }
        else
        {
            StartCoroutine(AtivarInvencibilidade());
        }
    }

    private IEnumerator AtivarInvencibilidade()
    {
        estaInvencivel = true;
        yield return new WaitForSeconds(tempoInvencivel);
        estaInvencivel = false;
    }

    private void Morrer()
    {
        Debug.Log("Jogador morreu!");
        // Animação de morte, tela de Game Over, etc.
    }
}