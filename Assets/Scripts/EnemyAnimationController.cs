using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

[DisallowMultipleComponent]
public class EnemyAnimationController : MonoBehaviour
{
    private enum AnimationPriority
    {
        Locomotion = 0,
        Attack = 20,
        Hit = 30,
        Death = 100,
    }
    [Header("Reference")]
    [SerializeField] private Animator animator;

    [Header("Animator State Names")]
    [SerializeField]
    private string idleState =
        "Idle_Battle_SwordAndShield";

    [SerializeField]
    private string moveState =
        "MoveFWD_Normal_InPlace_SwordAndShield";

    [SerializeField]
    private string attackState =
        "Attack01_SwordAndShiled";

    [SerializeField]
    private string hitState =
        "GetHit01_SwordAndShield";

    [SerializeField]
    private string deathState =
        "Die01_SwordAndShield";

    [Header("Animation Time")]
    [SerializeField] private float attackDuration = 0.8f;
    [SerializeField] private float hitDuration = 0.6f;
    [SerializeField] private float crossFadeTime = 0.1f;

    private AnimationPriority currentPriority;
    private Coroutine releaseCoroutine;
    private int currentStateHash;

    private bool wantsToMove;
    private bool isDead;

    public bool IsDead => isDead;

    private void Awake()
    {
         if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
         if (animator == null)
        {
            Debug.LogError(name + "找不到Animator组件。", this);
        }
    }

    public void SetLocomotion(bool isMoving)
    {
        wantsToMove = isMoving;
        if (isDead || currentPriority > AnimationPriority.Locomotion)
        {
            return;
        }
        PlayState(isMoving ? moveState : idleState, false);
    }

    public bool TryPlayAttack()
    {
        return TryPlayLocked(attackState, AnimationPriority.Attack, attackDuration);
    }

    public bool TryPlayHit()
    {
        return TryPlayLocked(hitState, AnimationPriority.Hit, hitDuration);
    }

    public void PlayDeath()
    {
        if (isDead)
            return;
        isDead = true;
        StopReleaseCoroutine();
        currentPriority = AnimationPriority.Death;
        PlayState(deathState, true);
    }

    private bool TryPlayLocked(string stateName,  AnimationPriority priority, float duration)
    {
        if (isDead || string.IsNullOrWhiteSpace(stateName))
        {
            return false;
        }
        if (priority < currentPriority)
        {
            return false;
        }
        StopReleaseCoroutine();
        currentPriority = priority;
        if (!PlayState(stateName, true))
        {
            currentPriority = AnimationPriority.Locomotion;
            return false;
        }
        releaseCoroutine = StartCoroutine(ReleaseAfter(duration, priority));
        return true;
    }

    private IEnumerator ReleaseAfter(float duration, AnimationPriority owner)
    {
        yield return new WaitForSeconds(Mathf.Max(0f, duration));
        if (currentPriority == owner)
        {
            currentPriority = AnimationPriority.Locomotion;
            PlayState(wantsToMove ? moveState : idleState, false);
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

    private bool PlayState(string stateName, bool restart)
    {
        if (animator == null || string.IsNullOrWhiteSpace(stateName))
        {
            return false;
        }
        int stateHash = Animator.StringToHash(stateName);
        if (!animator.HasState(0, stateHash))
        {
            stateHash = Animator.StringToHash("Base Layer." +  stateName);
        }
        if (!animator.HasState(0, stateHash))
        {
            Debug.LogWarning(name + "的Animator中找不到状态：" + stateName, this);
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
}
