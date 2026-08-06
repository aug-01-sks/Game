using System;
using Rpg.Contracts;
using Rpg.Models;
using UnityEngine;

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

    private HealthModel healthModel;
    private EnemyStateMachine stateMachine;
    private Collider enemyCollider;
    private Rigidbody enemyRigidbody;

    public int CurrentHealth => healthModel != null ? healthModel.Current : maxHealth;
    public int MaxHealth => healthModel != null ? healthModel.Max : maxHealth;
    public bool IsDead => healthModel != null && healthModel.IsDead;

    private void Awake()
    {
        animationController ??= GetComponent<EnemyAnimationController>();
        stateMachine = GetComponent<EnemyStateMachine>();
        enemyCollider = GetComponent<Collider>();
        enemyRigidbody = GetComponent<Rigidbody>();

        healthModel = new HealthModel(maxHealth);
        healthModel.Changed += HandleHealthChanged;
        healthModel.Died += HandleDeath;

        if (animationController == null)
        {
            Debug.LogError(name + " 缺少 EnemyAnimationController。", this);
        }
    }

    private void Start()
    {
        HandleHealthChanged(healthModel.Current, healthModel.Max);
    }

    private void OnDestroy()
    {
        if (healthModel == null)
        {
            return;
        }

        healthModel.Changed -= HandleHealthChanged;
        healthModel.Died -= HandleDeath;
    }

    public void TakeDamage(int damage)
    {
        if (!healthModel.TakeDamage(damage))
        {
            return;
        }

        Debug.Log($"{name} 受到 {damage} 点伤害，剩余生命：{healthModel.Current}");

        if (healthModel.IsDead)
        {
            return;
        }

        stateMachine?.CancelAttack();
        animationController?.TryPlayHit();
    }

    public void RestoreHealth(int health)
    {
        if (disableColliderOnDeath && enemyCollider != null)
        {
            enemyCollider.enabled = true;
        }

        if (enemyRigidbody != null)
        {
            enemyRigidbody.useGravity = true;
        }

        healthModel.Restore(health);
    }

    private void HandleHealthChanged(int current, int max)
    {
        healthBar?.Render(current, max);
    }

    private void HandleDeath()
    {
        stateMachine?.StopAI();

        if (disableColliderOnDeath && enemyCollider != null)
        {
            enemyCollider.enabled = false;
        }

        if (enemyRigidbody != null)
        {
            enemyRigidbody.useGravity = false;
        }

        animationController?.PlayDeath();
        Died?.Invoke();
    }
}
