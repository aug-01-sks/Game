using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerAttackDamage : MonoBehaviour
{
    [SerializeField] private Animator animator;

    [Header("Animation")]
    [SerializeField] private string attackStateName = "Attack01_SwordAndShiled";
    [SerializeField] private float attackDuration = 0.8f;
    [SerializeField] private float damageTime = 0.3f;
    [SerializeField] private float damageActiveTime = 0.2f;

    [Header("Weapon Hit Box")]
    [SerializeField] private Collider weaponCollier;
    [SerializeField] private WeaponHitBoxDamage weaponDamage;

    private bool isAttacking = false;

    private void Start()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
        if (weaponCollier != null)
        {
            weaponCollier.enabled = false;
        }
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0) && !isAttacking)
        {
            StartCoroutine(Attack());
        }
    }

    private IEnumerator Attack()
    {
        isAttacking = true;

        if (animator != null)
        {
            animator.Play(attackStateName, 0, 0f);
        }
        if (weaponDamage != null)
        {
            weaponDamage.ResetHit();
        }

        yield return new WaitForSeconds(damageTime);
        if (weaponCollier != null)
        {
            weaponCollier.enabled = true;
        }
        yield return new WaitForSeconds(damageActiveTime);
        if (weaponCollier != null)
        {
            weaponCollier.enabled = false;
        }
        yield return new WaitForSeconds(attackDuration - damageTime - damageActiveTime);
        isAttacking = false;
    }
}
