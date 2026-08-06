using System;
using Rpg.Contracts;
using UnityEngine;

/// <summary>Serialized Player health boundary retained for scene, save, and Enemy damage ports.</summary>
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

    private PlayerController playerController;

    public int CurrentHealth => playerController != null ? playerController.CurrentHealth : maxHealth;
    public int MaxHealth => playerController != null ? playerController.MaximumHealth : maxHealth;
    public bool IsHit => playerController != null && playerController.IsHitLocked;
    public bool IsDead => playerController != null && playerController.IsDead;

    internal int ConfiguredMaximumHealth => maxHealth;
    internal float HitRecoveryTime => hitRecoveryTime;
    internal IHealthPresentation HealthPresentation => healthBar;
    internal bool CanRestoreHealth
    {
        get
        {
            ResolveReferences();
            return playerController != null && playerController.IsOperational;
        }
    }

    private void Awake()
    {
        ResolveReferences();
        playerController?.InitializeIfNeeded();
    }

    internal void ResolveReferences()
    {
        playerController ??= GetComponent<PlayerController>();
    }

    public void TakeDamage(int damage)
    {
        playerController?.TakeDamage(damage);
    }

    public void RestoreHealth(int health)
    {
        playerController?.RestoreHealth(health);
    }

    internal bool TryRestoreHealth(int health)
    {
        if (!CanRestoreHealth)
        {
            return false;
        }

        playerController.RestoreHealth(health);
        return playerController.CurrentHealth == health;
    }

    internal void NotifyDied()
    {
        Died?.Invoke();
    }
}
