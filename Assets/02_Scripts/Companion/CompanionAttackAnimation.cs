using UnityEngine;

/// <summary>
/// 궁수가 화살비를 쏘는 순간 활 쏘는 동작을 재생한다. 몸의 방향은 공격 부품(ArrowRainAttack)이 돌린다.
/// </summary>
[RequireComponent(typeof(Companion))]
public class CompanionAttackAnimation : MonoBehaviour
{
    private const float ReleaseFadeDuration = 0.1f;

    private static readonly int ReleaseState = Animator.StringToHash("Ranged_Bow_Release");
    private static readonly int ReleaseSpeedParameter = Animator.StringToHash("ReleaseSpeed");

    [SerializeField] private Animator _animator;
    [SerializeField] private AnimationClip _releaseClip;

    private Companion _companion;

    private void Awake()
    {
        _companion = GetComponent<Companion>();
    }

    private void OnEnable()
    {
        _companion.AttackStarted += HandleAttackStarted;
    }

    private void OnDisable()
    {
        _companion.AttackStarted -= HandleAttackStarted;
    }

    private void HandleAttackStarted()
    {
        // 소환 연출 중에는 모델이 아직 꺼져 있을 수 있다.
        if (!_animator.isActiveAndEnabled)
            return;

        // 이때 남은 시간은 방금 시작한 한 주기다. 동작보다 짧으면 그 안에 끝나도록 빠르게 재생한다.
        float speed = Mathf.Max(1f, _releaseClip.length / _companion.RemainingTime);

        _animator.SetFloat(ReleaseSpeedParameter, speed);
        _animator.CrossFadeInFixedTime(ReleaseState, ReleaseFadeDuration, 0, 0f);
    }
}
