using UnityEngine;

/// <summary>Interface opcional para personagens que recebem dano mágico.</summary>
public interface IDamageable
{
    void TakeDamage(float amount);
}
