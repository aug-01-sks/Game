using Rpg.Contracts;
using UnityEngine;

/// <summary>Serialized Player attack configuration retained as a compatibility facade.</summary>
public class PlayerAttackDamage : MonoBehaviour
{
    [SerializeField] private CharacterAnimationController animationController;

    [Header("Damage")]
#pragma warning disable 0414 // Serialized compatibility pin; live damage comes from the weapon component.
    [SerializeField] private int attackDamage = 20;
#pragma warning restore 0414

    [Header("Animation Timing")]
    [SerializeField] private float attackDuration = 0.8f;
    [SerializeField] private float damageTime = 0.3f;
    [SerializeField] private float damageActiveTime = 0.2f;

    [Header("Weapon Hit Box View")]
    [SerializeField] private Collider weaponCollier;
    [SerializeField] private WeaponHitBoxDamage weaponDamage;

    internal int ConfiguredDamage => weaponDamage.Damage;
    internal float AttackDuration => attackDuration;
    internal float DamageTime => damageTime;
    internal float DamageActiveTime => damageActiveTime;
    internal IWeaponHitPort WeaponPort => weaponDamage;

    private void Awake()
    {
        ResolveReferences();
        GetComponent<PlayerController>()?.InitializeIfNeeded();
    }

    internal void ResolveReferences()
    {
        if (weaponDamage == null && weaponCollier != null)
        {
            weaponDamage = weaponCollier.GetComponent<WeaponHitBoxDamage>();
        }
        if (weaponCollier == null && weaponDamage != null)
        {
            weaponCollier = weaponDamage.GetComponent<Collider>();
        }

        weaponDamage?.ConfigureCollider(weaponCollier);
    }

    public void CancelAttack()
    {
        GetComponent<PlayerController>()?.CancelAttack();
    }
}
