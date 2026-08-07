using Rpg.Adapters.Player;
using Rpg.Models.Player;
using UnityEngine;
using PurePlayerController = Rpg.Controllers.Player.PlayerController;

/// <summary>
/// Serialized Player composition host. It preserves the BattleScene binding while delegating all Player rules
/// to the pure Controller and all Unity callbacks/capabilities to Player adapters.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private Rigidbody _rigidbody;
    [SerializeField] private CharacterAnimationController animationController;
    [SerializeField] private float _moveSpeed = 10f;
    [SerializeField] private float _jumpSpeed = 10f;
    [SerializeField] private float _turnSpeed = 720f;
    [SerializeField] private float _acceleeration = 25f;
    [SerializeField] private float _deceleration = 30f;
    [SerializeField] private float moveAnimationThreshold = 0.1f;
    [SerializeField] private string groundTag = "Ground";

    private PurePlayerController controller;
    private PlayerLifecycleAdapter lifecycle;
    private PlayerCombatAdapter combatAdapter;
    private PlayerHealth healthCompatibility;
    private bool initialized;

    public int CurrentHealth => controller != null ? controller.CurrentHealth : healthCompatibility?.ConfiguredMaximumHealth ?? 1;
    public int MaximumHealth => controller != null ? controller.MaximumHealth : healthCompatibility?.ConfiguredMaximumHealth ?? 1;
    public bool IsHitLocked => controller != null && controller.IsHitLocked;
    public bool IsDead => controller != null && controller.IsDead;
    internal bool IsOperational => controller != null;

    private void Awake()
    {
        InitializeIfNeeded();
    }

    private void OnDestroy()
    {
        if (lifecycle != null && controller != null)
        {
            lifecycle.InputSampled -= controller.SampleInput;
            lifecycle.TickRequested -= controller.Tick;
            lifecycle.FixedTickRequested -= controller.FixedTick;
            lifecycle.GroundedChanged -= controller.SetGrounded;
        }

        if (controller != null)
        {
            controller.Died -= HandleDied;
            controller.Dispose();
        }

        combatAdapter?.Dispose();
        controller = null;
        combatAdapter = null;
    }

    internal void InitializeIfNeeded()
    {
        if (initialized)
        {
            return;
        }

        initialized = true;
        _rigidbody ??= GetComponent<Rigidbody>();
        animationController ??= GetComponent<CharacterAnimationController>();
        PlayerAttackDamage attack = GetComponent<PlayerAttackDamage>();
        healthCompatibility = GetComponent<PlayerHealth>();
        attack?.ResolveReferences();
        healthCompatibility?.ResolveReferences();

        if (_rigidbody == null || animationController == null || attack == null ||
            healthCompatibility == null || attack.WeaponPort == null || healthCompatibility.HealthPresentation == null)
        {
            Debug.LogError(name + " is missing a required Player MVC composition binding.", this);
            enabled = false;
            return;
        }

        lifecycle = GetComponent<PlayerLifecycleAdapter>() ?? gameObject.AddComponent<PlayerLifecycleAdapter>();
        lifecycle.ConfigureGroundTag(groundTag);
        combatAdapter = new PlayerCombatAdapter(attack.WeaponPort);
        controller = new PurePlayerController(
            new PlayerMovementSettings(
                _moveSpeed,
                _jumpSpeed,
                _turnSpeed,
                _acceleeration,
                _deceleration,
                moveAnimationThreshold,
                animationController.JumpDuration),
            new PlayerCombatSettings(
                attack.ConfiguredDamage,
                attack.AttackDuration,
                attack.DamageTime,
                attack.DamageActiveTime,
                healthCompatibility.HitRecoveryTime),
            healthCompatibility.ConfiguredMaximumHealth,
            ApplicationBootstrap.Ensure().RuntimeGate,
            new PlayerMotorAdapter(_rigidbody),
            animationController,
            healthCompatibility.HealthPresentation,
            combatAdapter);

        lifecycle.InputSampled += controller.SampleInput;
        lifecycle.TickRequested += controller.Tick;
        lifecycle.FixedTickRequested += controller.FixedTick;
        lifecycle.GroundedChanged += controller.SetGrounded;
        controller.Died += HandleDied;
    }

    internal void TakeDamage(int damage)
    {
        InitializeIfNeeded();
        controller?.TakeDamage(damage);
    }

    internal void RestoreHealth(int health)
    {
        InitializeIfNeeded();
        controller?.RestoreHealth(health);
    }

    internal void CancelAttack()
    {
        InitializeIfNeeded();
        controller?.CancelAttack();
    }

    private void HandleDied()
    {
        healthCompatibility?.NotifyDied();
    }
}
