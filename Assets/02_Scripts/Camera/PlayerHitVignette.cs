using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 마법사가 맞을 때마다 화면 테두리를 붉게 번쩍인다. 색과 세기는 Volume의 프로필이 정한다.
/// 늘 켜져 있는 후처리 비네트의 값만 바뀌므로 드로우콜이 늘지 않는다.
/// 카메라의 Volume 마스크에 맞춰 Default 레이어에 둔다.
/// </summary>
public class PlayerHitVignette : MonoBehaviour
{
    [SerializeField] private PlayerHealth _playerHealth;
    [Tooltip("붉은 비네트만 담은 전역 Volume. 우선순위가 기본 Volume보다 높아야 한다.")]
    [SerializeField] private Volume _volume;
    [Tooltip("맞은 순간부터 다 사라질 때까지의 시간(초).")]
    [SerializeField, Min(0.01f)] private float _duration = 0.5f;

    private Tween _fadeTween;

    private void OnEnable()
    {
        _playerHealth.Damaged += HandleDamaged;
    }

    private void OnDisable()
    {
        _playerHealth.Damaged -= HandleDamaged;
        _fadeTween?.Kill();
        _volume.weight = 0f;
    }

    private void HandleDamaged(double damage)
    {
        _fadeTween?.Kill();
        _volume.weight = 1f;

        // 게임 시간을 쓰므로 일시정지하면 카메라 흔들림처럼 그 자리에서 멈춘다.
        _fadeTween = DOTween
            .To(() => _volume.weight, weight => _volume.weight = weight, 0f, _duration)
            .SetEase(Ease.OutQuad)
            .SetLink(gameObject);
    }
}
