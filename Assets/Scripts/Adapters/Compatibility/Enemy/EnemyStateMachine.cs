using Rpg.Adapters.Enemy;
using Rpg.Contracts;
using Rpg.Models.Enemy;
using UnityEngine;
using UnityEngine.AI;
using PureEnemyController = Rpg.Controllers.Enemy.EnemyController;

/// <summary>Serialized compatibility host for Enemy AI Unity callbacks and configuration.</summary>
public class EnemyStateMachine : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private EnemyAnimationController animationController;

    [Header("Movement Range")]
    [SerializeField] private float patrolRadius = 8f;
    [SerializeField] private float detectionRange = 10f;
    [SerializeField] private float attackRange = 2f;
    [SerializeField] private float loseTargetRange = 15f;
    [SerializeField] private float maxChaseDistance = 20f;
    [SerializeField] private float patrolWaitTime = 2f;

    [Header("Attack")]
    [SerializeField] private int attackDamage = 10;
    [SerializeField] private float attackInterval = 1.2f;
    [SerializeField] private float damageDelay = 0.3f;

    [SerializeField] private PlayerHealth playerHealth;

    private PureEnemyController controller;
    private EnemyNavigationAdapter navigation;
    private EnemySensingAdapter sensing;
    private EnemyAttackAdapter attack;
    private EnemyLifecycleAdapter lifecycle;

    public void Initialize(Transform playerTarget, PlayerHealth playerHealthController)
    {
        player = playerTarget;
        playerHealth = playerHealthController;
        sensing?.SetTarget(player);
        attack?.SetTarget(playerHealth);
    }

    internal PureEnemyController InitializeIfNeeded(
        int maximumHealth,
        IHealthPresentation healthPresentation,
        EnemyAnimationController presentation,
        bool disableColliderOnDeath)
    {
        if (controller != null)
        {
            return controller;
        }

        agent ??= GetComponent<NavMeshAgent>();
        animationController ??= presentation != null ? presentation : GetComponent<EnemyAnimationController>();
        if (player != null && playerHealth == null)
        {
            playerHealth = player.GetComponent<PlayerHealth>();
        }

        if (agent == null || animationController == null || healthPresentation == null)
        {
            Debug.LogError(name + " is missing an Enemy AI MVC dependency.", this);
            return null;
        }

        navigation = new EnemyNavigationAdapter(agent, transform);
        sensing = new EnemySensingAdapter(transform, player, navigation);
        attack = new EnemyAttackAdapter(playerHealth);
        lifecycle = GetComponent<EnemyLifecycleAdapter>() ?? gameObject.AddComponent<EnemyLifecycleAdapter>();
        lifecycle.Configure(GetComponent<Collider>(), GetComponent<Rigidbody>(), disableColliderOnDeath);

        controller = new PureEnemyController(
            new EnemyAiSettings(
                new EnemyMovementSettings(
                    patrolRadius,
                    detectionRange,
                    attackRange,
                    loseTargetRange,
                    maxChaseDistance,
                    patrolWaitTime),
                new EnemyCombatSettings(
                    attackDamage,
                    attackInterval,
                    damageDelay,
                    animationController.AttackDuration,
                    animationController.HitDuration)),
            maximumHealth,
            ApplicationBootstrap.Ensure().RuntimeGate,
            navigation,
            animationController,
            healthPresentation,
            attack,
            lifecycle);
        lifecycle.TickRequested += HandleTick;
        return controller;
    }

    private void Start()
    {
        if (controller == null)
        {
            Enemy enemy = GetComponent<Enemy>();
            if (enemy == null || !enemy.enabled)
            {
                enabled = false;
                return;
            }
        }

        if (controller != null)
        {
            Vector3 position = transform.position;
            controller.Initialize(new EnemyPosition(position.x, position.y, position.z));
        }
    }

    private void OnDestroy()
    {
        if (lifecycle != null)
        {
            lifecycle.TickRequested -= HandleTick;
        }

        controller?.Dispose();
        controller = null;
    }

    private void HandleTick(float deltaTime)
    {
        if (controller != null && sensing != null)
        {
            controller.Tick(sensing.Capture(controller.Home), deltaTime);
        }
    }

    public void RestorePose(Vector3 position, Quaternion rotation)
    {
        TryRestorePose(position, rotation, controller != null ? controller.CurrentHealth : 1);
    }

    internal bool TryRestorePose(Vector3 position, Quaternion rotation, int health)
    {
        return controller != null && controller.TryRestore(
            new EnemyPosition(position.x, position.y, position.z),
            new EnemyRotation(rotation.x, rotation.y, rotation.z, rotation.w),
            health);
    }

    internal bool TryPrepareRestorePose(
        Vector3 position,
        Quaternion rotation,
        int health,
        out Vector3 preparedPosition,
        out Quaternion preparedRotation)
    {
        preparedPosition = default;
        preparedRotation = default;
        if (controller == null || navigation == null || health <= 0 || health > controller.MaximumHealth)
        {
            return false;
        }

        var enemyPosition = new EnemyPosition(position.x, position.y, position.z);
        var enemyRotation = new EnemyRotation(rotation.x, rotation.y, rotation.z, rotation.w);
        if (!navigation.TryPrepareWarp(enemyPosition, enemyRotation, out EnemyPosition prepared))
        {
            return false;
        }

        preparedPosition = new Vector3(prepared.X, prepared.Y, prepared.Z);
        preparedRotation = rotation;
        return true;
    }

    public void StopAI()
    {
        controller?.Stop();
        lifecycle?.SetRunning(false);
    }

    public void CancelAttack()
    {
        controller?.CancelAttack();
    }

    private void OnDrawGizmosSelected()
    {
        EnemyPosition home = controller != null
            ? controller.Home
            : new EnemyPosition(transform.position.x, transform.position.y, transform.position.z);
        Vector3 center = new Vector3(home.X, home.Y, home.Z);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(center, patrolRadius);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(center, maxChaseDistance);
    }
}
