using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Combate
{
    public sealed class ParryJogador : MonoBehaviour
    {
        AudioManager audioManager;

        [Header("Janela e Recarga")]
        [SerializeField, Min(0.02f)] private float duracaoJanela = 0.20f;
        [SerializeField, Min(0f)] private float cooldown = 0.45f;

        [Header("Feedback Opcional")]
        [SerializeField] private Animator animator;
        [SerializeField] private string parametroTriggerParrySucesso = "ParrySucesso";
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip somSucessoParry;

        private float fimJanela;
        private float proximoUsoDisponivel;
        private int hashTriggerParrySucesso;

        public bool EstaEmJanelaDeParry => Time.time <= fimJanela;
        public event Action ParryExecutado;
        public event Action ParryBemSucedido;

        private void Awake()
        {
            audioManager = GameObject.FindGameObjectWithTag("Audio")?.GetComponent<AudioManager>();
            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            if (!string.IsNullOrWhiteSpace(parametroTriggerParrySucesso))
                hashTriggerParrySucesso = Animator.StringToHash(parametroTriggerParrySucesso);
        }

        private void Update()
        {
            var mouse = Mouse.current;
            var teclado = Keyboard.current;

            bool apertouBotaoDireito = mouse != null && mouse.rightButton.wasPressedThisFrame;
            bool apertouL = teclado != null && teclado.lKey.wasPressedThisFrame;

            if (apertouBotaoDireito || apertouL)
                TentarIniciarParry();
        }

        public void TentarIniciarParry()
        {
            if (Time.time < proximoUsoDisponivel)
                return;

            fimJanela = Time.time + duracaoJanela;
            proximoUsoDisponivel = Time.time + cooldown;

            ParryExecutado?.Invoke();
        }

        public bool TentarApararDano()
        {
            if (!EstaEmJanelaDeParry)
                return false;

            fimJanela = -1f;

            if (animator != null && hashTriggerParrySucesso != 0)
                animator.SetTrigger(hashTriggerParrySucesso);

            ParryBemSucedido?.Invoke();
            audioManager.PlaySFX(audioManager.parry);
            return true;
        }
    }
}