using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// 경험치 구슬 하나가 베지어 곡선을 그리며 목표로 빨려 들어가는 연출. 지급은 하지 않고 도착과 중단만 알린다.
/// 본체와 꼬리를 Quad 한 장에 그린다. 지나온 쪽으로 Quad를 돌리고 늘리면, 셰이더가 경로를 따라 휜 꼬리를 그린다.
/// 풀링되므로 활성화될 때 취소 소스를 만들고 비활성화될 때 취소한다.
/// </summary>
public class ExperienceOrb : MonoBehaviour
{
    // 본체와 빛 번짐이 차지하는 폭. ExperienceOrb.shader의 BODY_WIDTH와 같아야 한다.
    private const float QuadWidthPerRadius = 4f;

    [Header("모양")]
    [SerializeField, Min(0.01f)] private float _radius = 0.16f;

    [Tooltip("꼬리 길이. 전체 경로에서 꼬리 끝이 본체보다 뒤처지는 비율이다.")]
    [SerializeField, Range(0.01f, 0.5f)] private float _tailLag = 0.3f;

    [Header("비행")]
    [SerializeField, Min(0.05f)] private float _minDuration = 0.7f;
    [SerializeField, Min(0.05f)] private float _maxDuration = 1f;
    [SerializeField] private Ease _ease = Ease.InQuad;

    [Header("곡선")]
    [Tooltip("경로가 휘는 정도. 시작과 도착 사이 거리에 대한 비율이며, 알갱이마다 두 값 사이에서 고른다.")]
    [SerializeField, Min(0f)] private float _minBend = 0.3f;
    [SerializeField, Min(0f)] private float _maxBend = 0.6f;

    private CancellationTokenSource _cancellation;

    /// <summary>
    /// 지급할 경험치. 날아가는 동안 성장 단계가 올라도 나올 때의 값을 지킨다.
    /// </summary>
    public Experience Value { get; private set; }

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

    /// <summary>
    /// 도착하면 onArrived를, 도착 전에 꺼지거나 파괴되면 onInterrupted를 부른다. 둘 중 하나만 한 번 부른다.
    /// </summary>
    public void Play(
        Experience value,
        Vector3 start,
        Vector3 end,
        Transform cameraTransform,
        Action<ExperienceOrb> onArrived,
        Action<ExperienceOrb> onInterrupted)
    {
        Value = value;
        PlayAsync(start, end, cameraTransform, onArrived, onInterrupted).Forget();
    }

    private async UniTaskVoid PlayAsync(
        Vector3 start,
        Vector3 end,
        Transform cameraTransform,
        Action<ExperienceOrb> onArrived,
        Action<ExperienceOrb> onInterrupted)
    {
        // 화면에서 진행 방향의 수직으로 휘어야 어느 위치에서 출발해도 곡선으로 보인다.
        // 절벽 옆면을 뚫지 않도록 위쪽으로만 휜다.
        Vector3 cameraPosition = cameraTransform.position;
        Vector3 middle = (start + end) * 0.5f;
        Vector3 bendDirection = Vector3.Cross(middle - cameraPosition, end - start).normalized;
        if (bendDirection.y < 0f)
        {
            bendDirection = -bendDirection;
        }

        // 한꺼번에 나온 알갱이가 겹치지 않도록 휘는 정도와 비행 시간을 저마다 다르게 한다.
        float bend = Vector3.Distance(start, end) * Random.Range(_minBend, _maxBend);
        Vector3 control = middle + bendDirection * bend;
        float duration = Random.Range(_minDuration, _maxDuration);

        transform.rotation = cameraTransform.rotation;
        Place(cameraPosition, start, start, start);

        // 본체가 도착한 뒤에도 꼬리 끝이 따라 들어올 만큼 더 진행한다.
        bool isInterrupted = await DOVirtual
            .Float(0f, 1f + _tailLag, duration, t =>
            {
                float headTime = Mathf.Min(t, 1f);
                float tailTime = Mathf.Max(t - _tailLag, 0f);

                Place(
                    cameraPosition,
                    EvaluateCurve(start, control, end, headTime),
                    EvaluateCurve(start, control, end, (headTime + tailTime) * 0.5f),
                    EvaluateCurve(start, control, end, tailTime));
            })
            .SetEase(_ease)
            .ToUniTask(TweenCancelBehaviour.KillAndCancelAwait, _cancellation.Token)
            .SuppressCancellationThrow();

        if (isInterrupted)
        {
            onInterrupted(this);
        }
        else
        {
            onArrived(this);
        }
    }

    /// <summary>
    /// 본체를 head에 두고, 화면에서 보이는 tail 쪽으로 Quad를 돌리고 늘린다.
    /// 꼬리는 middle을 지나도록 휜다.
    /// </summary>
    private void Place(Vector3 cameraPosition, Vector3 head, Vector3 middle, Vector3 tail)
    {
        Vector3 forward = transform.forward;

        // 카메라 쪽으로 다가오는 알갱이는 꼬리가 본체보다 훨씬 멀리 있다. 카메라에서 보이는 자리를 지키며
        // 본체와 같은 깊이로 옮겨야 꼬리가 지나온 궤적과 겹친다.
        float headDepth = Vector3.Dot(head - cameraPosition, forward);
        middle = MoveToDepth(cameraPosition, forward, middle, headDepth);
        tail = MoveToDepth(cameraPosition, forward, tail, headDepth);

        Vector3 tailOffset = tail - head;
        float tailLength = tailOffset.magnitude;

        if (tailLength > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(forward, tailOffset);
        }

        // Quad는 납작해 z 스케일이 모양에 영향을 주지 않으므로, 휘어진 정도를 셰이더에 넘기는 데 쓴다.
        // 머티리얼 값을 알갱이마다 바꾸면 한꺼번에 그리는 배칭이 깨진다.
        float bend = Vector3.Dot(middle - (head + tail) * 0.5f, transform.right);
        float bodyWidth = _radius * QuadWidthPerRadius;
        float quadWidth = bodyWidth + Mathf.Abs(bend) * 2f;
        transform.localScale = new Vector3(quadWidth, bodyWidth + tailLength, quadWidth + bend);
        transform.position = head + tailOffset * 0.5f;
    }

    private static Vector3 MoveToDepth(Vector3 cameraPosition, Vector3 forward, Vector3 point, float depth)
    {
        Vector3 offset = point - cameraPosition;
        return cameraPosition + offset * (depth / Vector3.Dot(offset, forward));
    }

    private static Vector3 EvaluateCurve(Vector3 start, Vector3 control, Vector3 end, float t)
    {
        return Vector3.Lerp(
            Vector3.Lerp(start, control, t),
            Vector3.Lerp(control, end, t),
            t);
    }
}
