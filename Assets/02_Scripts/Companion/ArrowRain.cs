using System;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// 화살비 한 번. 화살 다발이 화면 밖으로 올라간 뒤 빛나는 화살이 표적 원 안에 차례로 쏟아진다.
/// 쏟아지는 동안 범위 피해를 여러 번으로 나눠 요청하고, 마지막 타격은 마지막 화살이 꽂히는 순간이다.
/// 화살 수는 연출일 뿐이며, 타격을 모두 더하면 공격 한 번의 피해가 된다.
/// 풀링하지 않으며, 꽂힌 채 잠시 뒤 파괴된다.
/// </summary>
public class ArrowRain : MonoBehaviour
{
    // 해바라기 씨앗 배열. 이 각도씩 돌리며 놓으면 원 안에 고르게 퍼진다.
    private const float GoldenAngle = 137.50776f;

    [Header("타격")]
    [Tooltip("총 피해를 나눠 주는 횟수. 화살이 같은 수만큼 꽂힐 때마다 한 번씩 때린다.")]
    [SerializeField, Min(1)] private int _hitCount = 4;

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
    [Tooltip("첫 화살이 꽂히는 때. 마지막 화살은 항상 1, 곧 마지막 타격 순간에 꽂힌다.")]
    [SerializeField, Range(0f, 1f)] private float _firstLandRatio = 0.5f;
    [Tooltip("화살 하나가 떨어지는 시간.")]
    [SerializeField, Range(0.01f, 1f)] private float _fallRatio = 0.17f;
    [Tooltip("마지막 타격 뒤 꽂힌 화살과 바닥 표시가 남아 있는 시간(초).")]
    [SerializeField, Min(0f)] private float _stuckDuration = 0.5f;

    [Header("빛")]
    [Tooltip("공격 범위를 바닥에 보여주는 마법진. 화살비와 함께 저절로 재생된다.")]
    [SerializeField] private Transform _areaEffect;
    [Tooltip("크기가 1일 때 마법진의 지름. 실제 범위에 맞춰 키우고 줄이는 데 쓴다.")]
    [SerializeField, Min(0.1f)] private float _areaEffectDiameter = 5f;
    [Tooltip("화살이 꽂힌 자리마다 튀는 빛.")]
    [SerializeField] private ParticleSystem _landEffect;
    [SerializeField, Min(0)] private int _landEffectCount = 3;

    private Transform _risingGroup;
    private Transform[] _rainArrows;
    private Vector3[] _landPoints;
    private Vector3 _origin;
    private Vector3 _rise;
    private Vector3 _fallOffset;
    private CompanionAttackData _data;
    private Vector3 _target;
    private MonsterRegistry _registry;
    private int _landedCount;
    private int _appliedHitCount;
    private bool _isCancelled;

    public bool HasLanded { get; private set; }

    public void Launch(in CompanionAttackData data, Vector3 origin, Vector3 target, MonsterRegistry registry)
    {
        _data = data;
        _target = target;
        _registry = registry;
        transform.position = target;

        Vector3 forward = target - origin;
        forward.y = 0f;
        forward.Normalize();

        _origin = origin;
        _rise = forward * _riseForward + Vector3.up * _riseHeight;
        _fallOffset = Vector3.up * _fallHeight - forward * _fallSlant;

        CreateRisingArrows();
        CreateRainArrows(target, data.Range);
        _areaEffect.localScale = Vector3.one * (data.Range * 2f / _areaEffectDiameter);
        FlyAsync().Forget();
    }

    /// <summary>
    /// 남은 타격 없이 없앤다. 파괴는 프레임 끝에 처리되므로, 그 전에 화살이 꽂혀도 피해를 주지 않도록 표시해 둔다.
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

    private async UniTaskVoid FlyAsync()
    {
        // 화살마다 트윈을 만들지 않고 진행도 하나로 모두 움직인다.
        await DOVirtual.Float(0f, 1f, _data.Duration, SetProgress)
            .SetEase(Ease.Linear)
            .ToUniTask(TweenCancelBehaviour.KillAndCancelAwait, destroyCancellationToken);

        if (_isCancelled)
            return;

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

            // 첫 화살이 떨어지기 시작하는 순간 화살비 소리를 한 번만 낸다.
            if (i == 0 && !_rainArrows[i].gameObject.activeSelf)
            {
                SoundManager.Instance.Play(SfxType.ArrowGrounded);
            }

            _rainArrows[i].gameObject.SetActive(true);
            _rainArrows[i].position = _landPoints[i] + _fallOffset * Mathf.Max(0f, remaining);

            if (remaining <= 0f)
            {
                _landedCount++;
                var landing = new ParticleSystem.EmitParams { position = _landPoints[i], applyShapeToPosition = true };
                _landEffect.Emit(landing, _landEffectCount);
            }
        }

        ApplyLandedHits();
    }

    private void ApplyLandedHits()
    {
        // 프레임이 밀려 여러 타격이 한꺼번에 지나가도 빠뜨리지 않는다.
        int reachedHitCount = _landedCount * _hitCount / _rainArrows.Length;

        // 타격이 마지막 적을 죽이면 그 자리에서 Cancel이 불릴 수 있으므로 매번 확인한다.
        while (!_isCancelled && _appliedHitCount < reachedHitCount)
        {
            // 데미지 숫자는 소수점을 버리므로, 타격마다 정수로 나눠 합이 총 피해와 같게 한다. 예: 10 → 2, 3, 2, 3
            double previousTotal = Math.Floor(_data.Damage * _appliedHitCount / _hitCount);
            _appliedHitCount++;
            bool isLastHit = _appliedHitCount == _hitCount;
            double total = isLastHit
                ? _data.Damage
                : Math.Floor(_data.Damage * _appliedHitCount / _hitCount);

            // 마지막 타격 전에 표시해야, 그 타격으로 소탕돼도 꽂힌 화살이 바로 사라지지 않는다.
            HasLanded = isLastHit;
            _registry.ApplyCircleDamage(_target, _data.Range, total - previousTotal);
        }
    }

    private static Vector3 GetSpreadOffset(int index, int count, float radius)
    {
        float distance = radius * Mathf.Sqrt((index + 0.5f) / count);
        return Quaternion.Euler(0f, 0f, GoldenAngle * index) * Vector3.right * distance;
    }
}
