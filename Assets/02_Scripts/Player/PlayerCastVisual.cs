using DG.Tweening;
using UnityEngine;

/// <summary>
/// 마법을 쏠 때 마법사의 모습만 움직인다. 발사는 이 연출을 기다리지 않는다.
/// 포탈과 보스의 표적이 루트를 기준으로 하므로 루트는 돌리지 않고 모델만 돌린다.
/// </summary>
public class PlayerCastVisual : MonoBehaviour
{
    private const float CastFadeDuration = 0.05f;

    private static readonly int CastState = Animator.StringToHash("Ranged_Magic_Shoot");
    private static readonly int CastSpeedParameter = Animator.StringToHash("CastSpeed");

    [SerializeField] private Transform _model;
    [SerializeField] private Animator _animator;
    [SerializeField] private AnimationClip _castClip;
    [SerializeField] private ParticleSystem _staffFlash;

    [Tooltip("조준한 쪽으로 몸을 돌리는 시간(초).")]
    [SerializeField, Min(0f)] private float _turnDuration = 0.1f;

    private Tween _turnTween;

    /// <summary>
    /// 연사하면 처음부터 다시 재생한다. 재발사 시간이 동작보다 짧으면 그 안에 끝나도록 빠르게 재생한다.
    /// </summary>
    public void Play(Vector3 aimPoint, float cooldown)
    {
        TurnTo(aimPoint);

        _animator.SetFloat(CastSpeedParameter, Mathf.Max(1f, _castClip.length / cooldown));
        _animator.CrossFadeInFixedTime(CastState, CastFadeDuration, 0, 0f);
        _staffFlash.Play();
    }

    private void TurnTo(Vector3 aimPoint)
    {
        // 절벽 아래를 보며 몸이 기울지 않도록 높이 차이는 뺀다.
        Vector3 direction = aimPoint - _model.position;
        direction.y = 0f;

        // 발밑을 조준하면 방향이 없다.
        if (direction.sqrMagnitude < 0.0001f)
            return;

        _turnTween?.Kill();
        _turnTween = _model
            .DORotateQuaternion(Quaternion.LookRotation(direction), _turnDuration)
            .SetLink(gameObject);
    }
}
