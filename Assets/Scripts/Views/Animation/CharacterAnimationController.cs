using Rpg.Contracts;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CharacterAnimationController : MonoBehaviour, ICharacterPresentation
{
    [SerializeField] private Animator animator;

    [Header("State Names")]
    [SerializeField]
    private string idleState =
        "Idle_Battle_SwordAndShield";

    [SerializeField]
    private string moveState =
        "MoveFWD_Normal_InPlace_SwordAndShield";

    [SerializeField]
    private string jumpState =
        "JumpFull_Normal_RM_SwordAndShield";

    [SerializeField]
    private string attackState =
        "Attack01_SwordAndShiled";

    [SerializeField]
    private string hitState =
        "GetHit01_SwordAndShield";

    [SerializeField]
    private string deathState =
        "Die01_SwordAndShield";

    [Header("Lock Durations")]
    [SerializeField] private float jumpDuration = 0.8f;
#pragma warning disable 0414 // Existing scene fields retained while pure models own action timing.
    [SerializeField] private float attackDuration = 0.8f;
    [SerializeField] private float hitDuration = 0.6f;
#pragma warning restore 0414
    [SerializeField] private float crossFadeTime = 0.1f;

    private int currentStateHash;
    private bool isDead;

    public bool IsDead => isDead;
    public float JumpDuration => jumpDuration;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (string.IsNullOrWhiteSpace(deathState))
        {
            deathState = "Die01_SwordAndShield";
        }
    }

    public void PresentLocomotion(bool moving)
    {
        if (!isDead)
        {
            PlayState(moving ? moveState : idleState, false);
        }
    }

    public void PresentAction(CharacterPresentationState state)
    {
        if (isDead && state != CharacterPresentationState.Death)
        {
            return;
        }

        switch (state)
        {
            case CharacterPresentationState.Jump:
                PlayState(jumpState, true);
                break;
            case CharacterPresentationState.Attack:
                PlayState(attackState, true);
                break;
            case CharacterPresentationState.Hit:
                PlayState(hitState, true);
                break;
            case CharacterPresentationState.Death:
                isDead = true;
                PlayState(deathState, true);
                break;
            default:
                PresentLocomotion(false);
                break;
        }
    }

    public void SetLocomotion(bool isMoving)
    {
        PresentLocomotion(isMoving);
    }

    public bool TryPlayJump()
    {
        if (isDead) return false;
        PresentAction(CharacterPresentationState.Jump);
        return true;
    }

    public bool TryPlayAttack()
    {
        if (isDead) return false;
        PresentAction(CharacterPresentationState.Attack);
        return true;
    }

    public bool TryPlayHit()
    {
        if (isDead) return false;
        PresentAction(CharacterPresentationState.Hit);
        return true;
    }

    public void PlayDeath()
    {
        PresentAction(CharacterPresentationState.Death);
    }

    private void PlayState(string stateName, bool restart)
    {
        if (animator == null || string.IsNullOrWhiteSpace(stateName))
        {
            return;
        }
        int stateHash = Animator.StringToHash(stateName);
        if (!animator.HasState(0, stateHash))
        {
            stateHash = Animator.StringToHash("Base Layer." + stateName);
        }
        if (!animator.HasState(0, stateHash))
        {
            Debug.LogWarning(name + " 的 Animator 中找不到状态：" + stateName, this);
            return;
        }
        if (!restart && currentStateHash == stateHash)
        {
            return;
        }
        animator.CrossFade(stateHash, crossFadeTime, 0, restart ? 0f : float.NegativeInfinity);
        currentStateHash = stateHash;
    }
}
