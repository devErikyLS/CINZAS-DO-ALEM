using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class ReiniciarFase : MonoBehaviour
{
    [Header("Configuração")]
    [Tooltip("Tempo mínimo em segundos após a morte antes de aceitar o reinício.")]
    [SerializeField] private float atrasoMinimo = 0.3f;

    [Header("Interface (UI)")]
    [Tooltip("Painel ou texto exibido na tela quando o jogador morre.")]
    [SerializeField] private GameObject avisoMorteUI;

    private bool estaMorto;
    private bool jaReiniciou;
    private float instanteDaMorte;

    private void Awake()
    {
        if (avisoMorteUI != null)
        {
            avisoMorteUI.SetActive(false);
        }
    }

    public void AtivarEstadoMorte()
    {
        if (estaMorto) return;

        estaMorto = true;
        instanteDaMorte = Time.time;

        if (avisoMorteUI != null)
        {
            avisoMorteUI.SetActive(true);
        }
    }

    private void Update()
    {
        if (!estaMorto || jaReiniciou) return;

        if (Time.time - instanteDaMorte < atrasoMinimo) return;

        if (TeclaReiniciarPressionada())
        {
            jaReiniciou = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    private bool TeclaReiniciarPressionada()
    {
        Keyboard teclado = Keyboard.current;
        if (teclado == null) return false;

        return teclado.rKey.wasPressedThisFrame || teclado.enterKey.wasPressedThisFrame;
    }
}