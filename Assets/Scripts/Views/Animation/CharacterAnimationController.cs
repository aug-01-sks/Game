using System.Collections;
using UnityEngine;

public enum CharacterAnimationPriority
{
    Locomotion = 0,
    Jump = 10,
    Attack = 20,
    Hit = 30,
    Death = 100
}

[DisallowMultipleComponent]
public sealed class CharacterAnimationController : MonoBehaviour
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
    [SerializeField] private float attackDuration = 0.8f;
    [SerializeField] private float hitDuration = 0.6f;
    [SerializeField] private float crossFadeTime = 0.1f;

    private CharacterAnimationPriority currentPriority;
    private Coroutine releaseCoroutine;
    private int currentStateHash;
    private bool isDead;

    public bool IsLocked => currentPriority > CharacterAnimationPriority.Locomotion;
    public bool IsPlayingHit => currentPriority == CharacterAnimationPriority.Hit;
    public bool IsDead => isDead;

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

    public void SetLocomotion(bool isMoving)
    {
        if (isDead || IsLocked)
            return;
        PlayState(isMoving ? moveState : idleState, false);
    }

    public bool TryPlayJump()
    {
        return TryPlayLocked(jumpState, CharacterAnimationPriority.Jump, jumpDuration);
    }

    public bool TryPlayAttack()
    {
        return TryPlayLocked(attackState, CharacterAnimationPriority.Attack, attackDuration);
    }

    public bool TryPlayHit()
    {
        return TryPlayLocked(hitState, CharacterAnimationPriority.Hit, hitDuration);
    }

    public void PlayDeath()
    {
        if (isDead)
            return;
        isDead = true;
        StopReleaseCoroutine();
        currentPriority = CharacterAnimationPriority.Death;
        PlayState(deathState, true);
    }

    private bool TryPlayLocked(string stateName, CharacterAnimationPriority priority, float duration)
    {
        if (isDead || string.IsNullOrWhiteSpace(stateName))
            return false;
        if (priority < currentPriority)
            return false;

        StopReleaseCoroutine();
        currentPriority = priority;
        PlayState(stateName, true);
        releaseCoroutine = StartCoroutine(ReleaseAfter(duration, priority));
        return true;
    }

    private IEnumerator ReleaseAfter(float duration, CharacterAnimationPriority owner)
    {
        yield return new WaitForSeconds(Mathf.Max(0f, duration));
        if (currentPriority == owner)
        {
            currentPriority = CharacterAnimationPriority.Locomotion;
        }
        releaseCoroutine = null;
    }

    private void StopReleaseCoroutine()
    {
        if (releaseCoroutine == null)
            return;

        StopCoroutine(releaseCoroutine);
        releaseCoroutine = null;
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
