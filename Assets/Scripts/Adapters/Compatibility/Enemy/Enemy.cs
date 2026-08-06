using System;
using Rpg.Contracts;
using UnityEngine;
using PureEnemyController = Rpg.Controllers.Enemy.EnemyController;

/// <summary>Serialized compatibility host retained for the BattleScene Enemy binding.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyAnimationController))]
public class Enemy : MonoBehaviour, IDamageReceiver
{
    public event Action Died;

    [Header("Health")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private HealthBar healthBar;

    [Header("Death")]
    [SerializeField] private bool disableColliderOnDeath = true;

    [Header("Views and Controllers")]
    [SerializeField] private EnemyAnimationController animationController;

    private PureEnemyController controller;
    private EnemyStateMachine stateMachine;

    public int CurrentHealth => controller != null ? controller.CurrentHealth : maxHealth;
    public int MaxHealth => controller != null ? controller.MaximumHealth : maxHealth;
    public bool IsDead => controller != null && controller.IsDead;

    private void Awake()
    {
        animationController ??= GetComponent<EnemyAnimationController>();
        stateMachine = GetComponent<EnemyStateMachine>();
        if (animationController == null || healthBar == null || stateMachine == null)
        {
            Debug.LogError(name + " is missing an Enemy MVC compatibility binding.", this);
            enabled = false;
            return;
        }

        controller = stateMachine.InitializeIfNeeded(
            maxHealth,
            healthBar,
            animationController,
            disableColliderOnDeath);
        if (controller == null)
        {
            enabled = false;
            return;
        }

        controller.Died += HandleDied;
    }

    private void OnDestroy()
    {
        if (controller != null)
        {
            controller.Died -= HandleDied;
        }
    }

    public void TakeDamage(int damage)
    {
        controller?.TakeDamage(damage);
    }

    public void RestoreHealth(int health)
    {
        controller?.RestoreHealth(health);
    }

    private void HandleDied()
    {
        Died?.Invoke();
    }
}
