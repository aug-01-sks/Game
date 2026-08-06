using System.Collections;
using UnityEngine;

/// <summary>
/// 玩家攻击 Controller。负责输入、攻击时序和伤害规则。
/// </summary>
public class PlayerAttackDamage : MonoBehaviour
{
    [SerializeField] private CharacterAnimationController animationController;

    [Header("Damage")]
    [SerializeField] private int attackDamage = 20;

    [Header("Animation Timing")]
    [SerializeField] private float attackDuration = 0.8f;
    [SerializeField] private float damageTime = 0.3f;
    [SerializeField] private float damageActiveTime = 0.2f;

    [Header("Weapon Hit Box View")]
    [SerializeField] private Collider weaponCollier;
    [SerializeField] private WeaponHitBoxDamage weaponDamage;

    private bool isAttacking;

    private void Awake()
    {
        animationController ??= GetComponent<CharacterAnimationController>();

        if (weaponDamage == null && weaponCollier != null)
        {
            weaponDamage = weaponCollier.GetComponent<WeaponHitBoxDamage>();
        }

        if (weaponDamage != null)
        {
            weaponDamage.EnemyEntered += HandleEnemyEntered;
        }

        SetWeaponActive(false);
    }

    private void OnDestroy()
    {
        if (weaponDamage != null)
        {
            weaponDamage.EnemyEntered -= HandleEnemyEntered;
        }
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0) && !isAttacking)
        {
            StartCoroutine(Attack());
        }
    }

    public void CancelAttack()
    {
        StopAllCoroutines();
        isAttacking = false;
        SetWeaponActive(false);
    }

    private IEnumerator Attack()
    {
        if (animationController == null || !animationController.TryPlayAttack())
        {
            yield break;
        }

        isAttacking = true;
        weaponDamage?.ResetHit();

        yield return new WaitForSeconds(Mathf.Max(0f, damageTime));
        SetWeaponActive(true);

        yield return new WaitForSeconds(Mathf.Max(0f, damageActiveTime));
        SetWeaponActive(false);

        float remaining = attackDuration - damageTime - damageActiveTime;
        yield return new WaitForSeconds(Mathf.Max(0f, remaining));
        isAttacking = false;
    }

    private void HandleEnemyEntered(Enemy enemy)
    {
        if (isAttacking && enemy != null)
        {
            enemy.TakeDamage(attackDamage);
        }
    }

    private void SetWeaponActive(bool active)
    {
        if (weaponCollier != null)
        {
            weaponCollier.enabled = active;
        }
    }
}
