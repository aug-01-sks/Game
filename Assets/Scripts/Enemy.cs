using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyAnimationController))]

public class Enemy : MonoBehaviour
{
    public event Action Died;

    [Header("Health")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private HealthBar healthBar;

    [Header("Death")]
    [SerializeField]
    private bool disableColliderOnDeath = true;

    [Header("References")]
    [SerializeField]
    private EnemyAnimationController animationController;

    private int currentHealth;
    private bool isDead;

    private EnemyStateMachine stateMachine;
    private Collider enemyCollider;
    private Rigidbody enemyRigidbody;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => isDead;

    private void Awake()
    {
        if (animationController == null)
        {
            animationController =
                GetComponent<EnemyAnimationController>();
        }

        stateMachine = GetComponent<EnemyStateMachine>();
        enemyCollider = GetComponent<Collider>();
        enemyRigidbody = GetComponent<Rigidbody>();

        if (animationController == null)
        {
            Debug.LogError(
                name + " 缺少 EnemyAnimationController。",
                this);
        }
    }

    private void Start()
    {
        currentHealth = maxHealth;

        if (healthBar != null)
        {
            healthBar.SetMaxHealth(maxHealth);
            healthBar.SetHealth(currentHealth);
        }
    }

    public void TakeDamage(int damage)
    {
        if (isDead || damage <= 0)
            return;

        currentHealth -= damage;
        currentHealth =
            Mathf.Clamp(currentHealth, 0, maxHealth);

        if (healthBar != null)
        {
            healthBar.SetHealth(currentHealth);
        }

        Debug.Log(
            name +
            " took damage: " +
            damage +
            ", current health: " +
            currentHealth);

        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        // 受击时取消正在执行的攻击伤害
        if (stateMachine != null)
        {
            stateMachine.CancelAttack();
        }

        // 直接向唯一的敌人动画脚本发送请求
        if (animationController != null)
        {
            animationController.TryPlayHit();
        }
    }

    public void RestoreHealth(int health)
    {
        isDead = false;
        currentHealth = Mathf.Clamp(health, 1, maxHealth);
        if (healthBar != null)
        {
            healthBar.SetMaxHealth(maxHealth);
            healthBar.SetHealth(currentHealth);
        }
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;
        currentHealth = 0;

        if (healthBar != null)
        {
            healthBar.SetHealth(0);
        }

        if (stateMachine != null)
        {
            stateMachine.StopAI();
        }

        if (disableColliderOnDeath &&
            enemyCollider != null)
        {
            enemyCollider.enabled = false;
        }

        if (enemyRigidbody != null)
        {
            enemyRigidbody.useGravity = false;
        }

        if (animationController != null)
        {
            animationController.PlayDeath();
        }

        Died?.Invoke();
    }
}
