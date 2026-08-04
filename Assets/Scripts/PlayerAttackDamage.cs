using System.Collections;
using UnityEngine;

public class PlayerAttackDamage : MonoBehaviour
{
    [SerializeField] private CharacterAnimationController animationController;

    [Header("Animation")]
    [SerializeField] private float attackDuration = 0.8f;
    [SerializeField] private float damageTime = 0.3f;
    [SerializeField] private float damageActiveTime = 0.2f;

    [Header("Weapon Hit Box")]
    [SerializeField] private Collider weaponCollier;
    [SerializeField] private WeaponHitBoxDamage weaponDamage;

    private bool isAttacking;

    private void Awake()
    {
        if (animationController == null)
        {
            animationController = GetComponent<CharacterAnimationController>();
        }
        if (animationController == null)
        {
            animationController = gameObject.AddComponent<CharacterAnimationController>();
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
        if (animationController == null || !animationController.TryPlayAttack())
        {
            yield break;
        }

        isAttacking = true;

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
        yield return new WaitForSeconds(
            Mathf.Max(0f, attackDuration - damageTime - damageActiveTime));
        isAttacking = false;
    }

    public void CancelAttack()
    {
        StopAllCoroutines();
        isAttacking = false;

        if (weaponCollier != null)
        {
            weaponCollier.enabled = false;
        }
    }
}
