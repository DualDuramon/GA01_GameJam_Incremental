using DG.Tweening;
using UnityEngine;

/// <summary>
/// 전장에 서는 동료의 모습. 해금하면 포탈에서 나타나고, 강화하면 발밑에서 빛이 솟는다.
/// 해금 알림을 들어야 하므로 이 오브젝트는 켜 두고 모델만 끈다.
/// </summary>
public class CompanionView : MonoBehaviour
{
    [SerializeField] private UpgradeType _type;

    [Tooltip("해금할 때 켜는 모습.")]
    [SerializeField] private GameObject _model;
    [Tooltip("포탈과 강화 이펙트가 나오는 발밑. 돌아가는 모델의 자식으로 두지 않는다.")]
    [SerializeField] private Transform _effectPoint;

    [Header("소환")]
    [SerializeField] private GameObject _portalPrefab;
    [Tooltip("포탈이 다 열리고 모습이 나타날 때까지의 시간(초). 소환 시간 안에 포함된다.")]
    [SerializeField, Min(0.01f)] private float _portalOpenDuration = 0.4f;
    [Tooltip("포탈이 사라질 때까지의 시간(초).")]
    [SerializeField, Min(0.01f)] private float _summonDuration = 1f;
    [Tooltip("열리는 동안 위쪽 축으로 도는 각도.")]
    [SerializeField] private float _portalOpenAngle = 180f;
    [SerializeField] private Ease _portalOpenEase = Ease.OutBack;

    [Header("강화")]
    [SerializeField] private GameObject _upgradeEffectPrefab;
    [Tooltip("이펙트를 없앨 때까지의 시간(초). 파티클이 모두 사라지는 시간보다 길게 둔다.")]
    [SerializeField, Min(0.01f)] private float _upgradeEffectDuration = 3f;

    private UpgradeManager _manager;
    private Sequence _summonSequence;
    private GameObject _portal;
    private GameObject _upgradeEffect;

    private void OnEnable()
    {
        // 꺼질 때 매니저가 이미 파괴되었을 수 있으므로 구독한 대상을 보관한다.
        _manager = UpgradeManager.Instance;
        _manager.Changed += HandleUpgradeChanged;

        // 저장된 레벨로 시작해도 연출 없이 상태만 맞춘다.
        _model.SetActive(_manager.Levels.GetLevel(_type) > 0);
    }

    private void OnDisable()
    {
        _manager.Changed -= HandleUpgradeChanged;
    }

    /// <summary>
    /// 남은 연출을 없애고 해금한 동료를 바로 세운다. 화면이 완전히 어두울 때 부른다.
    /// </summary>
    public void CompleteSummon()
    {
        _summonSequence?.Kill();
        Destroy(_portal);
        Destroy(_upgradeEffect);
        _model.SetActive(_manager.Levels.GetLevel(_type) > 0);
    }

    private void HandleUpgradeChanged(UpgradeType type)
    {
        if (type != _type)
            return;

        // 산 뒤의 레벨이 1이면 방금 해금한 것이다.
        if (_manager.Levels.GetLevel(type) == 1)
        {
            PlaySummon();
        }
        else
        {
            PlayUpgrade();
        }
    }

    private void PlaySummon()
    {
        _portal = Instantiate(_portalPrefab, _effectPoint.position, _effectPoint.rotation);

        Transform portal = _portal.transform;
        Vector3 openScale = portal.localScale;
        portal.localScale = Vector3.zero;

        _summonSequence = DOTween.Sequence()
            .Append(portal
                .DOScale(openScale, _portalOpenDuration)
                .SetEase(_portalOpenEase))
            .Join(portal
                .DORotate(Vector3.up * _portalOpenAngle, _portalOpenDuration, RotateMode.WorldAxisAdd)
                .SetEase(_portalOpenEase))
            .AppendCallback(() => _model.SetActive(true))
            .AppendInterval(Mathf.Max(0f, _summonDuration - _portalOpenDuration))
            .OnComplete(() => Destroy(_portal))
            .SetLink(gameObject);
    }

    // 연달아 사면 앞의 것을 없애고 처음부터 다시 재생한다.
    private void PlayUpgrade()
    {
        Destroy(_upgradeEffect);
        _upgradeEffect = Instantiate(_upgradeEffectPrefab, _effectPoint.position, _effectPoint.rotation);
        Destroy(_upgradeEffect, _upgradeEffectDuration);
    }
}
