using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// 데미지 숫자 하나가 카메라를 향한 채 떠오르며 투명해지는 연출. 풀링되므로
/// 활성화될 때 취소 소스를 만들고 비활성화될 때 취소한다.
/// </summary>
public class UI_DamageText : MonoBehaviour
{
    [SerializeField] private TextMeshPro _text;
    [SerializeField, Min(0.05f)] private float _duration = 0.7f;
    [SerializeField] private float _riseHeight = 1.2f;

    private CancellationTokenSource _cancellation;

    private void OnEnable()
    {
        _cancellation = new CancellationTokenSource();
    }

    private void OnDisable()
    {
        _cancellation.Cancel();
        _cancellation.Dispose();
        _cancellation = null;
    }

    public void Play(double damage, Vector3 position, Quaternion rotation, Action<UI_DamageText> onFinished)
    {
        PlayAsync(damage, position, rotation, onFinished).Forget();
    }

    private async UniTaskVoid PlayAsync(
        double damage,
        Vector3 position,
        Quaternion rotation,
        Action<UI_DamageText> onFinished)
    {
        transform.SetPositionAndRotation(position, rotation);
        _text.text = NumberFormatter.FormatFloor(damage);
        _text.alpha = 1f;

        // 떠오르기와 투명해지기를 하나로 묶어 그것만 기다린다.
        Tween rise = transform
            .DOMoveY(position.y + _riseHeight, _duration)
            .SetEase(Ease.OutCubic);
        Tween fade = DOTween
            .To(() => _text.alpha, alpha => _text.alpha = alpha, 0f, _duration)
            .SetEase(Ease.InQuad);

        Sequence sequence = DOTween.Sequence()
            .Join(rise)
            .Join(fade);

        await sequence.ToUniTask(TweenCancelBehaviour.KillAndCancelAwait, _cancellation.Token);

        onFinished(this);
    }
}
