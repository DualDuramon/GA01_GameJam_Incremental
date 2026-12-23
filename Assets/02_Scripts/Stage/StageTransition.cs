using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 포탈 → 어두워짐 → 암전 → 밝아짐 연출. 무엇이 바뀌는지는 모르고, 완전히 어두워졌을 때 받은 일을 부른다.
/// </summary>
public class StageTransition : MonoBehaviour
{
    [Tooltip("HUD까지 덮는 검은 화면. 켜져 있는 동안 클릭도 막는다.")]
    [SerializeField] private Image _fadeImage;

    [Header("포탈")]
    [SerializeField] private GameObject _portalPrefab;
    [Tooltip("포탈이 나타날 곳. 화면 가운데 바닥이다.")]
    [SerializeField] private Transform _portalPoint;

    [Header("시간(초)")]
    [SerializeField, Min(0f)] private float _portalDuration = 1f;
    [SerializeField, Min(0.01f)] private float _fadeOutDuration = 0.5f;
    [SerializeField, Min(0f)] private float _darkDuration = 0.3f;
    [SerializeField, Min(0.01f)] private float _fadeInDuration = 0.5f;

    /// <summary>
    /// 화면이 다 밝아지면 끝난다.
    /// </summary>
    public async UniTask PlayAsync(Action onDark, CancellationToken cancellationToken)
    {
        GameObject portal = Instantiate(_portalPrefab, _portalPoint.position, _portalPoint.rotation);
        await UniTask.Delay(TimeSpan.FromSeconds(_portalDuration), cancellationToken: cancellationToken);

        _fadeImage.enabled = true;
        await FadeAsync(1f, _fadeOutDuration, cancellationToken);

        Destroy(portal);
        onDark();
        await UniTask.Delay(TimeSpan.FromSeconds(_darkDuration), cancellationToken: cancellationToken);

        await FadeAsync(0f, _fadeInDuration, cancellationToken);
        _fadeImage.enabled = false;
    }

    private UniTask FadeAsync(float alpha, float duration, CancellationToken cancellationToken)
    {
        return _fadeImage.DOFade(alpha, duration)
            .SetEase(Ease.Linear)
            .ToUniTask(TweenCancelBehaviour.KillAndCancelAwait, cancellationToken);
    }
}
