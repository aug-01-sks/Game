using System;
using Rpg.Contracts;
using UnityEngine;

/// <summary>Serialized Player health facade retained for scene, save, and old Enemy compatibility.</summary>
public class PlayerHealth : MonoBehaviour, IDamageReceiver
{
    public event Action Died;

    [Header("Health")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private HealthBar healthBar;
    [SerializeField] private float hitRecoveryTime = 0.6f;

    [Header("Views and Controllers")]
    [SerializeField] private CharacterAnimationController animationController;
    [SerializeField] private PlayerAttackDamage playerAttack;

    private PlayerController compatibilityController;

    public int CurrentHealth => compatibilityController != null ? compatibilityController.CurrentHealth : maxHealth;
    public int MaxHealth => compatibilityController != null ? compatibilityController.MaximumHealth : maxHealth;
    public bool IsHit => compatibilityController != null && compatibilityController.IsHitLocked;
    public bool IsDead => compatibilityController != null && compatibilityController.IsDead;

    internal int ConfiguredMaximumHealth => maxHealth;
    internal float HitRecoveryTime => hitRecoveryTime;
    internal IHealthPresentation HealthPresentation => healthBar;
    internal bool CanRestoreHealth
    {
        get
        {
            ResolveReferences();
            return compatibilityController != null && compatibilityController.IsOperational;
        }
    }

    private void Awake()
    {
        ResolveReferences();
        compatibilityController?.InitializeIfNeeded();
    }

    internal void ResolveReferences()
    {
        compatibilityController ??= GetComponent<PlayerController>();
    }

    public void TakeDamage(int damage)
    {
        compatibilityController?.TakeDamage(damage);
    }

    public void RestoreHealth(int health)
    {
        compatibilityController?.RestoreHealth(health);
    }

    internal bool TryRestoreHealth(int health)
    {
        if (!CanRestoreHealth)
        {
            return false;
        }

        compatibilityController.RestoreHealth(health);
        return compatibilityController.CurrentHealth == health;
    }

    internal void NotifyDied()
    {
        Died?.Invoke();
    }
}
