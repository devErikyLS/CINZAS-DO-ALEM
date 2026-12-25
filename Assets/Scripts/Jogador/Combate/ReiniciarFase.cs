using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class ReiniciarFase : MonoBehaviour
{
    [Header("Configuração")]
    [Tooltip("Tempo mínimo em segundos após a morte ou vitória antes de aceitar os comandos.")]
    [SerializeField] private float atrasoMinimo = 0.3f;

    [Header("Interface (UI)")]
    [Tooltip("Painel exibido quando o jogador morre ou vence a fase.")]
    [SerializeField] private GameObject avisoMorteUI;

    private TMP_Text textoAviso;
    private bool estaMorto;
    private bool venceu;
    private bool jaReiniciou;
    private float instanteDoResultado;

    private void Awake()
    {
        if (avisoMorteUI != null)
        {
            textoAviso = avisoMorteUI.GetComponentInChildren<TMP_Text>(true);
            avisoMorteUI.SetActive(false);
        }
    }

    public void AtivarEstadoMorte()
    {
        if (estaMorto || venceu) return;

        estaMorto = true;
        instanteDoResultado = Time.unscaledTime;
        MostrarResultado("Você morreu!\nPressione R para reiniciar!");
    }

    public void AtivarEstadoVitoria()
    {
        if (estaMorto || venceu) return;

        venceu = true;
        instanteDoResultado = Time.unscaledTime;
        PlayerMovement movimento = GetComponent<PlayerMovement>();
        if (movimento == null) movimento = GetComponentInParent<PlayerMovement>();
        if (movimento != null) movimento.DefinirBloqueioMovimento(true);
        MostrarResultado("Você derrotou o Minotauro!\nR: reiniciar\nEsc: sair");
    }

    private void MostrarResultado(string mensagem)
    {
        if (textoAviso != null)
            textoAviso.text = mensagem;

        if (avisoMorteUI != null)
            avisoMorteUI.SetActive(true);
    }

    private void Update()
    {
        if ((!estaMorto && !venceu) || jaReiniciou) return;
        if (Time.unscaledTime - instanteDoResultado < atrasoMinimo) return;

        Keyboard teclado = Keyboard.current;
        if (teclado == null) return;

        if (teclado.rKey.wasPressedThisFrame || teclado.enterKey.wasPressedThisFrame)
        {
            jaReiniciou = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        else if (teclado.escapeKey.wasPressedThisFrame)
        {
            SairDoJogo();
        }
    }

    private void SairDoJogo()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
