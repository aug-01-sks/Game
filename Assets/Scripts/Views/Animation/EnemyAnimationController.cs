using Rpg.Contracts;
using UnityEngine;

[DisallowMultipleComponent]
public class EnemyAnimationController : MonoBehaviour, IEnemyPresentation
{
    [Header("Reference")]
    [SerializeField] private Animator animator;

    [Header("Animator State Names")]
    [SerializeField] private string idleState = "Idle_Battle_SwordAndShield";
    [SerializeField] private string moveState = "MoveFWD_Normal_InPlace_SwordAndShield";
    [SerializeField] private string attackState = "Attack01_SwordAndShiled";
    [SerializeField] private string hitState = "GetHit01_SwordAndShield";
    [SerializeField] private string deathState = "Die01_SwordAndShield";

    [Header("Animation Time")]
    [SerializeField] private float attackDuration = 0.8f;
    [SerializeField] private float hitDuration = 0.6f;
    [SerializeField] private float crossFadeTime = 0.1f;

    private int currentStateHash;
    private int idleStateHash;
    private int moveStateHash;
    private int attackStateHash;
    private int hitStateHash;
    private int deathStateHash;
    private bool isDead;

    public bool IsDead => isDead;
    public float AttackDuration => attackDuration;
    public float HitDuration => hitDuration;

    private void Awake()
    {
        animator ??= GetComponentInChildren<Animator>();
        if (animator == null)
        {
            Debug.LogError(name + " is missing an Animator component.", this);
            return;
        }

        idleStateHash = ResolveStateHash(idleState);
        moveStateHash = ResolveStateHash(moveState);
        attackStateHash = ResolveStateHash(attackState);
        hitStateHash = ResolveStateHash(hitState);
        deathStateHash = ResolveStateHash(deathState);
    }

    public void PresentLocomotion(bool moving)
    {
        if (!isDead)
        {
            PlayState(
                moving ? moveStateHash : idleStateHash,
                false);
        }
    }

    public bool TryPresentAction(EnemyPresentationState state)
    {
        if (isDead && state != EnemyPresentationState.Death)
        {
            return false;
        }

        switch (state)
        {
            case EnemyPresentationState.Attack:
                return PlayState(attackStateHash, true);
            case EnemyPresentationState.Hit:
                return PlayState(hitStateHash, true);
            case EnemyPresentationState.Death:
                if (isDead)
                {
                    return true;
                }

                isDead = true;
                return PlayState(deathStateHash, true);
            default:
                return false;
        }
    }

    public void SetLocomotion(bool moving) => PresentLocomotion(moving);
    public bool TryPlayAttack() => TryPresentAction(EnemyPresentationState.Attack);
    public bool TryPlayHit() => TryPresentAction(EnemyPresentationState.Hit);
    public void PlayDeath() => TryPresentAction(EnemyPresentationState.Death);

    private bool PlayState(int stateHash, bool restart)
    {
        if (animator == null || stateHash == 0)
        {
            return false;
        }

        if (!restart && currentStateHash == stateHash)
        {
            return true;
        }

        animator.CrossFade(stateHash, crossFadeTime, 0, restart ? 0f : float.NegativeInfinity);
        currentStateHash = stateHash;
        return true;
    }

    private int ResolveStateHash(string stateName)
    {
        if (string.IsNullOrWhiteSpace(stateName))
        {
            return 0;
        }

        int stateHash = Animator.StringToHash(stateName);
        if (animator.HasState(0, stateHash))
        {
            return stateHash;
        }

        stateHash = Animator.StringToHash("Base Layer." + stateName);
        if (animator.HasState(0, stateHash))
        {
            return stateHash;
        }

        Debug.LogWarning(name + " Animator is missing state: " + stateName, this);
        return 0;
    }
}
