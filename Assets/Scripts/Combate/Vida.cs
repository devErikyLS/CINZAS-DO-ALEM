using System;
using System.Collections;
using UnityEngine;

namespace Game.Combate
{
    /// <summary>Recebe dano e controla a vida e a morte de um personagem.</summary>
    public sealed class Vida : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1f), InspectorName("Vida máxima")] private float maxHealth = 3f;
        [SerializeField, InspectorName("Destruir ao morrer")] private bool destroyOnDeath = true;
        [SerializeField, Min(0f), InspectorName("Atraso para destruir")] private float destroyDelay = 0f;

        private float currentHealth;
        private bool isDead;
        private Coroutine destroyCoroutine;

        public float VidaAtual => currentHealth;
        public float VidaMaxima => maxHealth;
        public bool EstaMorto => isDead;

        public event Action<float, float> VidaAlterada;
        public event Action Morreu;

        public void DefinirVidaMaxima(float amount)
        {
            maxHealth = Mathf.Max(1f, amount);
            currentHealth = maxHealth;
        }

        public void DefinirAtrasoDestruicaoAoMorrer(float delay)
        {
            destroyOnDeath = true;
            destroyDelay = Mathf.Max(0f, delay);
        }

        public void DefinirPersistenciaAoMorrer(bool persistent)
        {
            destroyOnDeath = !persistent;
        }

        public void ReiniciarParaNovaPartida(float amount)
        {
            if (destroyCoroutine != null)
            {
                StopCoroutine(destroyCoroutine);
                destroyCoroutine = null;
            }

            maxHealth = Mathf.Max(1f, amount);
            currentHealth = maxHealth;
            isDead = false;
            foreach (Collider2D hitbox in GetComponentsInChildren<Collider2D>())
                hitbox.enabled = true;
            VidaAlterada?.Invoke(currentHealth, maxHealth);
        }

        private void Awake()
        {
            currentHealth = maxHealth;
            VidaAlterada?.Invoke(currentHealth, maxHealth);
        }

        public void TakeDamage(float amount) => ReceberDano(amount);

        public void ReceberDano(float amount)
        {
            if (isDead || amount <= 0f)
                return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            VidaAlterada?.Invoke(currentHealth, maxHealth);

            if (currentHealth <= 0f)
                Die();
        }

        private void Die()
        {
            if (isDead)
                return;

            isDead = true;
            foreach (Collider2D hitbox in GetComponentsInChildren<Collider2D>())
                hitbox.enabled = false;

            Morreu?.Invoke();

            if (destroyOnDeath)
            {
                if (destroyDelay <= 0f)
                    Destroy(gameObject);
                else
                    destroyCoroutine = StartCoroutine(DestroyAfterDelayRealtime());
            }
        }

        private IEnumerator DestroyAfterDelayRealtime()
        {
            yield return new WaitForSecondsRealtime(destroyDelay);
            if (this != null)
                Destroy(gameObject);
        }
    }
}

