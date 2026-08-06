using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class EnemyStateMachine : MonoBehaviour
{
    private enum State
    {
        Patrol,
        Chase,
        Attack,
        Return
    }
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

    private State currentState;
    private Vector3 homePosition;
    private float patrolTimer;
    private bool isAttacking;

    public void Initialize(Transform playerTarget, PlayerHealth playerHealthController)
    {
        player = playerTarget;
        playerHealth = playerHealthController;
    }

    private void Start()
    {
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        if (animationController == null)
        {
            animationController = GetComponent<EnemyAnimationController>();
        }

        if (animationController == null)
        {
            Debug.LogError(name + " 缺少 EnemyAnimationController。", this);
            enabled = false;
            return;
        }

        homePosition = transform.position;
        ChangeState(State.Patrol);
        if (player != null && playerHealth == null)
        {
            playerHealth = player.GetComponent<PlayerHealth>();
        }
    }

    private void Update()
    {
        if (player == null || agent == null)
            return;

        float playerDistance =
            Vector3.Distance(transform.position, player.position);

        float homeDistance =
            Vector3.Distance(transform.position, homePosition);

        float playerHomeDistance = 
            Vector3.Distance(player.position, homePosition);

        switch (currentState)
        {
            case State.Patrol:
                UpdatePatrol(playerHomeDistance);
                break;

            case State.Chase:
                UpdateChase(playerDistance, homeDistance);
                break;

            case State.Attack:
                UpdateAttack(playerDistance, homeDistance);
                break;

            case State.Return:
                UpdateReturn();
                break;
        }
    }

    private void UpdatePatrol(float playerHomeDistance)
    {
        if (playerHomeDistance <= detectionRange)
        {
            ChangeState(State.Chase);
            return;
        }

        if (agent.pathPending)
            return;

        if (agent.remainingDistance <= agent.stoppingDistance + 0.1f)
        {
            animationController.SetLocomotion(false);
            patrolTimer += Time.deltaTime;

            if (patrolTimer >= patrolWaitTime)
            {
                patrolTimer = 0f;
                SetRandomPatrolPoint();
            }
        }
    }

    private void UpdateChase(float playerDistance, float homeDistance)
    {
        if (homeDistance >= maxChaseDistance ||
            playerDistance >= loseTargetRange)
        {
            ChangeState(State.Return);
            return;
        }

        if (playerDistance <= attackRange)
        {
            ChangeState(State.Attack);
            return;
        }

        agent.SetDestination(player.position);
    }

    private void UpdateAttack(float playerDistance, float homeDistance)
    {
        if (homeDistance >= maxChaseDistance || playerDistance >= loseTargetRange)
        {
            ChangeState(State.Return);
            return;
        }
        if (playerDistance > attackRange + 0.5f)
        {
            ChangeState(State.Chase);
            return;
        }
        RotateTowardsPlayer();
        if (!isAttacking)
            StartCoroutine(AttackRoutine());
    }

    private void UpdateReturn()
    {
        if (agent.pathPending)
            return;
        if (agent.remainingDistance <= agent.stoppingDistance + 0.1f)
        {
            ChangeState(State.Patrol);
        }
    }

    private void ChangeState(State newState)
    {
        currentState = newState;
        switch (newState)
        {
            case State.Patrol:
                agent.isStopped = false;
                SetRandomPatrolPoint();
                break;

            case State.Chase:
                agent.isStopped = false;
                animationController.SetLocomotion(true);
                break;

            case State.Attack:
                agent.isStopped = true;
                animationController.SetLocomotion(false);
                break;

            case State.Return:
                agent.isStopped = false;
                agent.SetDestination(homePosition);
                animationController.SetLocomotion(true);
                break;
        }
    }

    private void SetRandomPatrolPoint()
    {
        Vector2 randomCircle = Random.insideUnitCircle * patrolRadius;
        Vector3 randomPosition = homePosition + new Vector3(randomCircle.x, 0f, randomCircle.y);
        if (NavMesh.SamplePosition(randomPosition, out NavMeshHit hit, patrolRadius, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
            animationController.SetLocomotion(true);
        }
    }

    private IEnumerator AttackRoutine()
    {
        if (animationController == null || !animationController.TryPlayAttack())
        {
            yield break;
        }

        isAttacking = true;
        yield return new WaitForSeconds(damageDelay);
        if (currentState == State.Attack && Vector3.Distance(transform.position, player.position) <= attackRange + 0.5f)
        {
            //player.SendMessage("TakeDamage", attackDamage, SendMessageOptions.DontRequireReceiver);
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(attackDamage);
            }
        }
        yield return new WaitForSeconds(Mathf.Max(0f, attackInterval - damageDelay));
        if (currentState == State.Attack)
            animationController.SetLocomotion(false);
        isAttacking = false;
    }

    private void RotateTowardsPlayer()
    {
        Vector3 direction = player.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 10f * Time.deltaTime);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = Application.isPlaying ? homePosition : transform.position;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(center, patrolRadius);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(center, maxChaseDistance);
    }

    public void RestorePose(Vector3 position, Quaternion rotation)
    {
        CancelAttack();
        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        if (agent != null && agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.Warp(position);
            agent.isStopped = false;
        }

        else
        {
            transform.position = position;
        }
        transform.rotation = rotation;
        homePosition = position;
        patrolTimer = 0f;
        isAttacking  = false;
        currentState = State.Patrol;
        if (animationController != null)
        {
            animationController.SetLocomotion(false);
        }
    }

    public void StopAI()
    {
        CancelAttack();
        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }
        enabled = false;
    }

    public void CancelAttack()
    {
        StopAllCoroutines();
        isAttacking = false;
    }
}
