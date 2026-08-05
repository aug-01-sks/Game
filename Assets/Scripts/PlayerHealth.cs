using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public event Action Died;

    [Header("Health")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private HealthBar healthBar;

    [Header("Actions")]
    [SerializeField] private CharacterAnimationController animationController;
    [SerializeField] private PlayerAttackDamage playerAttack;

    private int currentHealth;
    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;

    public bool IsHit => animationController != null && animationController.IsPlayingHit;
    public bool IsDead { get; private set; }
    private void Awake()
    {
        currentHealth = maxHealth;
        if (animationController == null)
        {
            animationController = GetComponent<CharacterAnimationController>();
        }
        if (animationController == null)
        {
            animationController = gameObject.AddComponent<CharacterAnimationController>();
        }
        if (playerAttack == null)
        {
            playerAttack = GetComponent<PlayerAttackDamage>();
        }
    }

    private void Start()
    {
        if (healthBar != null)
        {
            healthBar.SetMaxHealth(maxHealth);
            healthBar.SetHealth(currentHealth);
        }
    }
    public void TakeDamage(int damage)
    {
        if (IsDead || IsHit)
            return;
        currentHealth = Mathf.Max(currentHealth - damage, 0);
        if (healthBar != null)
        {
            healthBar.SetHealth(currentHealth);
        }
        if (playerAttack != null)
        {
            playerAttack.CancelAttack();
        }
        Debug.Log($"玩家受到 {damage} 点伤害，剩余生命：{currentHealth}");
        if (currentHealth <= 0)
        {
            Die();
            return;
        }
        if (animationController != null)
        {
            animationController.TryPlayHit();
        }
    }

    public void  RestoreHealth(int health)
    {
        IsDead = false;
        currentHealth = Mathf.Clamp(health, 1, maxHealth);
        if (healthBar != null)
        {
            healthBar.SetMaxHealth(maxHealth);
            healthBar.SetHealth(currentHealth);
        }
    }

    private void Die()
    {
        IsDead = true;
        if (animationController != null)
        {
            animationController.PlayDeath();
        }
        Debug.Log("玩家死亡");
        Died?.Invoke();
    }
}
