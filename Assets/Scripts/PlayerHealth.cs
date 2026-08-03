using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private HealthBar healthBar;

    [Header("Hit Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private string hitStateName = "GetHit01_SwordAndShield";
    [SerializeField] private float hitDuration = 0.6f;

    private int currentHealth;

    public bool IsHit { get; private set; }
    public bool IsDead { get; private set; }
    private void Awake()
    {
        currentHealth = maxHealth;
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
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
        Debug.Log($"玩家受到 {damage} 点伤害，剩余生命：{currentHealth}");
        if (currentHealth <= 0)
        {
            Die();
            return;
        }
        StartCoroutine(PlayHitAnimation());
    }

    private IEnumerator PlayHitAnimation()
    {
        IsHit = true;
        if (animator != null)
        {
            animator.CrossFade(hitStateName, 0.05f, 0, 0f);
        }
        yield return new WaitForSeconds(hitDuration);
        IsHit = false;
    }
    private void Die()
    {
        IsDead = true;
        Debug.Log("玩家死亡");
    }
}
