using System;
using System.Collections;
using Rpg.Models;
using UnityEngine;

/// <summary>
/// 玩家生命值 Controller。数据由 HealthModel 保存，画面交给 HealthBar 和动画 View。
/// 保留原类名以维持 BattleScene 的脚本引用。
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    public event Action Died;

    [Header("Health")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private HealthBar healthBar;
    [SerializeField] private float hitRecoveryTime = 0.6f;

    [Header("Views and Controllers")]
    [SerializeField] private CharacterAnimationController animationController;
    [SerializeField] private PlayerAttackDamage playerAttack;

    private HealthModel healthModel;
    private bool isHitLocked;

    public int CurrentHealth => healthModel != null ? healthModel.Current : maxHealth;
    public int MaxHealth => healthModel != null ? healthModel.Max : maxHealth;
    public bool IsHit => isHitLocked;
    public bool IsDead => healthModel != null && healthModel.IsDead;

    private void Awake()
    {
        animationController ??= GetComponent<CharacterAnimationController>();
        playerAttack ??= GetComponent<PlayerAttackDamage>();

        healthModel = new HealthModel(maxHealth);
        healthModel.Changed += HandleHealthChanged;
        healthModel.Died += HandleDeath;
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
        if (IsDead || isHitLocked || damage <= 0)
        {
            return;
        }

        playerAttack?.CancelAttack();

        if (!healthModel.TakeDamage(damage))
        {
            return;
        }

        Debug.Log($"玩家受到 {damage} 点伤害，剩余生命：{healthModel.Current}");

        if (!healthModel.IsDead)
        {
            animationController?.TryPlayHit();
            StartCoroutine(ReleaseHitLock());
        }
    }

    public void RestoreHealth(int health)
    {
        StopAllCoroutines();
        isHitLocked = false;
        healthModel.Restore(health);
    }

    private IEnumerator ReleaseHitLock()
    {
        isHitLocked = true;
        yield return new WaitForSeconds(Mathf.Max(0f, hitRecoveryTime));
        isHitLocked = false;
    }

    private void HandleHealthChanged(int current, int max)
    {
        healthBar?.Render(current, max);
    }

    private void HandleDeath()
    {
        isHitLocked = false;
        playerAttack?.CancelAttack();
        animationController?.PlayDeath();
        Debug.Log("玩家死亡");
        Died?.Invoke();
    }
}
