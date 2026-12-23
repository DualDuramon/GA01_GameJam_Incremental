using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 화살비 한 번. 화살 다발이 화면 밖으로 올라간 뒤 빛나는 화살이 표적 원 안에 차례로 쏟아진다.
/// 마지막 화살이 꽂히는 순간 범위 피해를 1회 요청한다. 화살 수는 연출일 뿐이다.
/// 풀링하지 않으며, 꽂힌 채 잠시 뒤 파괴된다.
/// </summary>
public class ArrowRain : MonoBehaviour
{
    // 해바라기 씨앗 배열. 이 각도씩 돌리며 놓으면 원 안에 고르게 퍼진다.
    private const float GoldenAngle = 137.50776f;

    [Header("올라가는 화살")]
    [Tooltip("+Z가 촉인 모델.")]
    [SerializeField] private GameObject _risingArrowPrefab;
    [SerializeField, Min(1)] private int _risingArrowCount = 12;
    [Tooltip("올라가는 다발의 반경.")]
    [SerializeField, Min(0f)] private float _riseSpread = 0.5f;
    [Tooltip("올라가는 높이. 화면 밖으로 나가야 한다.")]
    [SerializeField] private float _riseHeight = 18f;
    [Tooltip("올라가는 동안 표적 쪽으로 나아가는 거리.")]
    [SerializeField] private float _riseForward = 6f;

    [Header("쏟아지는 화살")]
    [Tooltip("+Z가 촉인 모델.")]
    [SerializeField] private GameObject _rainArrowPrefab;
    [SerializeField, Min(2)] private int _rainArrowCount = 40;
    [Tooltip("떨어지기 시작하는 높이. 화면 밖이어야 한다.")]
    [SerializeField] private float _fallHeight = 24f;
    [Tooltip("궁수 쪽에서 비스듬히 떨어지는 거리. 0이면 곧게 떨어진다.")]
    [SerializeField] private float _fallSlant = 3f;

    [Header("시간 (전체 시간에 대한 비율)")]
    [Tooltip("올라가는 시간.")]
    [SerializeField, Range(0f, 1f)] private float _riseRatio = 0.25f;
    [Tooltip("첫 화살이 꽂히는 때. 마지막 화살은 항상 1, 곧 피해를 주는 순간에 꽂힌다.")]
    [SerializeField, Range(0f, 1f)] private float _firstLandRatio = 0.5f;
    [Tooltip("화살 하나가 떨어지는 시간.")]
    [SerializeField, Range(0.01f, 1f)] private float _fallRatio = 0.17f;
    [Tooltip("피해를 준 뒤 꽂힌 화살과 바닥 표시가 남아 있는 시간(초).")]
    [SerializeField, Min(0f)] private float _stuckDuration = 0.5f;

    [Header("빛")]
    [Tooltip("공격 범위를 바닥에 보여주는 데칼.")]
    [SerializeField] private DecalProjector _indicator;
    [SerializeField, Min(0.1f)] private float _indicatorDepth = 2f;
    [Tooltip("바닥 표시가 가운데에서 실제 범위까지 펼쳐지는 시간(초).")]
    [SerializeField, Min(0f)] private float _indicatorOpenDuration = 0.44f;
    [Tooltip("화살이 꽂힌 자리마다 튀는 빛.")]
    [SerializeField] private ParticleSystem _landEffect;
    [SerializeField, Min(0)] private int _landEffectCount = 3;

    private Transform _risingGroup;
    private Transform[] _rainArrows;
    private Vector3[] _landPoints;
    private Vector3 _origin;
    private Vector3 _rise;
    private Vector3 _fallOffset;
    private int _landedCount;
    private bool _isCancelled;

    public bool HasLanded { get; private set; }

    public void Launch(in CompanionAttackData data, Vector3 origin, Vector3 target, MonsterRegistry registry)
    {
        transform.position = target;

        Vector3 forward = target - origin;
        forward.y = 0f;
        forward.Normalize();

        _origin = origin;
        _rise = forward * _riseForward + Vector3.up * _riseHeight;
        _fallOffset = Vector3.up * _fallHeight - forward * _fallSlant;

        CreateRisingArrows();
        CreateRainArrows(target, data.Range);
        OpenIndicator(data.Range * 2f);
        FlyAsync(data, target, registry).Forget();
    }

    /// <summary>
    /// 피해 없이 없앤다. 파괴는 프레임 끝에 처리되므로, 그 전에 떨어져도 피해를 주지 않도록 표시해 둔다.
    /// </summary>
    public void Cancel()
    {
        _isCancelled = true;
        Destroy(gameObject);
    }

    private void CreateRisingArrows()
    {
        _risingGroup = new GameObject("RisingArrows").transform;
        _risingGroup.SetParent(transform);
        _risingGroup.SetPositionAndRotation(_origin, Quaternion.LookRotation(_rise));

        for (int i = 0; i < _risingArrowCount; i++)
        {
            Transform arrow = Instantiate(_risingArrowPrefab, _risingGroup).transform;
            arrow.localPosition = GetSpreadOffset(i, _risingArrowCount, _riseSpread);
        }
    }

    private void CreateRainArrows(Vector3 target, float radius)
    {
        _rainArrows = new Transform[_rainArrowCount];
        _landPoints = new Vector3[_rainArrowCount];

        // 배열은 가운데부터 바깥으로 놓이므로, 꽂히는 순서를 섞어야 비처럼 보인다.
        for (int i = 0; i < _rainArrowCount; i++)
        {
            Vector3 offset = GetSpreadOffset(i, _rainArrowCount, radius);
            Vector3 point = target + new Vector3(offset.x, 0f, offset.y);

            int slot = Random.Range(0, i + 1);
            _landPoints[i] = _landPoints[slot];
            _landPoints[slot] = point;
        }

        for (int i = 0; i < _rainArrowCount; i++)
        {
            GameObject arrow = Instantiate(
                _rainArrowPrefab,
                _landPoints[i] + _fallOffset,
                Quaternion.LookRotation(-_fallOffset),
                transform);

            // 떨어지기 시작할 때 켠다. 그래야 빛줄기도 그때부터 그려진다.
            arrow.SetActive(false);
            _rainArrows[i] = arrow.transform;
        }
    }

    private void OpenIndicator(float diameter)
    {
        // 크기가 0인 데칼을 만들지 않도록 아주 작은 값에서 시작한다.
        DOVirtual.Float(0.01f, diameter, _indicatorOpenDuration, SetIndicatorDiameter)
            .SetEase(Ease.OutQuad)
            .SetLink(gameObject);
        SetIndicatorDiameter(0.01f);
    }

    private void SetIndicatorDiameter(float diameter)
    {
        _indicator.size = new Vector3(diameter, diameter, _indicatorDepth);
    }

    private async UniTaskVoid FlyAsync(CompanionAttackData data, Vector3 target, MonsterRegistry registry)
    {
        // 화살마다 트윈을 만들지 않고 진행도 하나로 모두 움직인다.
        await DOVirtual.Float(0f, 1f, data.Duration, SetProgress)
            .SetEase(Ease.Linear)
            .ToUniTask(TweenCancelBehaviour.KillAndCancelAwait, destroyCancellationToken);

        if (_isCancelled)
            return;

        HasLanded = true;
        registry.ApplyCircleDamage(target, data.Range, data.Damage);

        DOVirtual.Float(1f, 0f, _stuckDuration, fade => _indicator.fadeFactor = fade).SetLink(gameObject);
        Destroy(gameObject, _stuckDuration);
    }

    private void SetProgress(float progress)
    {
        _risingGroup.gameObject.SetActive(progress < _riseRatio);
        _risingGroup.position = _origin + _rise * (progress / _riseRatio);

        // 꽂히는 순서대로 담겨 있으므로, 아직 떨어지지 않은 화살을 만나면 그 뒤는 볼 필요가 없다.
        for (int i = _landedCount; i < _rainArrows.Length; i++)
        {
            float landTime = Mathf.Lerp(_firstLandRatio, 1f, i / (_rainArrows.Length - 1f));
            float remaining = (landTime - progress) / _fallRatio;

            if (remaining > 1f)
                break;

            _rainArrows[i].gameObject.SetActive(true);
            _rainArrows[i].position = _landPoints[i] + _fallOffset * Mathf.Max(0f, remaining);

            if (remaining <= 0f)
            {
                _landedCount++;
                var landing = new ParticleSystem.EmitParams { position = _landPoints[i], applyShapeToPosition = true };
                _landEffect.Emit(landing, _landEffectCount);
            }
        }
    }

    private static Vector3 GetSpreadOffset(int index, int count, float radius)
    {
        float distance = radius * Mathf.Sqrt((index + 0.5f) / count);
        return Quaternion.Euler(0f, 0f, GoldenAngle * index) * Vector3.right * distance;
    }
}
