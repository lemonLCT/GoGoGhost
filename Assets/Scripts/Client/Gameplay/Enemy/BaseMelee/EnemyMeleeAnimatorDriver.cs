using UnityEngine;

[DisallowMultipleComponent]
public sealed class EnemyMeleeAnimatorDriver : MonoBehaviour
{
    private const int BaseLayerIndex = 0;
    private const string BaseLayerName = "Base Layer";
    private const float DefaultCrossFadeDuration = 0.08f;

    [SerializeField] private Animator animator;
    [SerializeField] private string idleStateName = "IdleNormal";
    [SerializeField] private string alternateIdleStateName = "IdleChest";
    [SerializeField] private string moveStateName = "Run";
    [SerializeField] private string attackStateName = "Attack01";
    [SerializeField] private string hitReactStateName = "GetHit";
    [SerializeField] private string deadStateName = "Die";
    [SerializeField, Min(0f)] private float crossFadeDuration = DefaultCrossFadeDuration;

    private void Awake()
    {
        ResolveAnimator();
    }

    public void PlayIdle()
    {
        if (!TryPlay(idleStateName))
        {
            TryPlay(alternateIdleStateName);
        }
    }

    public void PlayMove()
    {
        TryPlay(moveStateName);
    }

    public void PlayAttack()
    {
        TryPlay(attackStateName, true);
    }

    public void PlayHitReact()
    {
        TryPlay(hitReactStateName, true);
    }

    public void PlayDead()
    {
        TryPlay(deadStateName, true);
    }

    private bool TryPlay(string stateName, bool restart = false)
    {
        if (string.IsNullOrWhiteSpace(stateName))
        {
            return false;
        }

        ResolveAnimator();
        if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null)
        {
            return false;
        }

        if (!TryGetStateHash(stateName, out int stateHash))
        {
            return false;
        }

        if (restart)
        {
            animator.Play(stateHash, BaseLayerIndex, 0f);
            return true;
        }

        animator.CrossFade(stateHash, crossFadeDuration, BaseLayerIndex);
        return true;
    }

    private bool TryGetStateHash(string stateName, out int stateHash)
    {
        stateHash = Animator.StringToHash($"{BaseLayerName}.{stateName}");
        if (animator.HasState(BaseLayerIndex, stateHash))
        {
            return true;
        }

        stateHash = Animator.StringToHash(stateName);
        return animator.HasState(BaseLayerIndex, stateHash);
    }

    private void ResolveAnimator()
    {
        if (animator != null)
        {
            return;
        }

        animator = GetComponentInChildren<Animator>(true);
    }
}
