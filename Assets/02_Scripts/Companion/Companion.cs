using System;
using UnityEngine;

/// <summary>
/// 동료 한 명의 대기 시간과 능력치를 관리하고, 때가 되면 공격 부품에 공격을 시도하게 한다.
/// 해금 알림을 들어야 하므로 이 오브젝트는 잠겨 있을 때도 끄지 않는다.
/// </summary>
public class Companion : MonoBehaviour
{
    [SerializeField] private UpgradeType _type;

    private UpgradeManager _manager;
    private CompanionSpec _spec;
    private ICompanionAttack _attack;

    private CompanionAttackData _attackData;
    private float _period;
    private bool _isUnlocked;
    private bool _isLocked;

    /// <summary>
    /// 공격을 시작했다. 전투 쪽이 UI를 모르게 하려고 알리기만 한다.
    /// </summary>
    public event Action AttackStarted;

    /// <summary>
    /// 다음 공격까지 남은 시간(초). 노릴 적을 기다리는 중이면 0이다.
    /// </summary>
    public float RemainingTime { get; private set; }

    private void Awake()
    {
        _manager = UpgradeManager.Instance;

        if (!_manager.Spec.TryGetCompanion(_type, out _spec))
        {
            Debug.LogError($"{name}: {_type}의 동료 기획 데이터가 없습니다.", this);
        }

        if (!TryGetComponent(out _attack))
        {
            Debug.LogError($"{name}: 공격 부품(ICompanionAttack)이 없습니다.", this);
        }

        // 첫 공격 시간은 해금한 뒤 한 번만 쓴다. 해금하기 전에는 줄지 않으므로 해금한 순간부터 센다.
        // 이미 해금한 채 시작하면 한 주기를 처음부터 세어, 다시 들어올 때마다 바로 공격하지 못하게 한다.
        int level = _manager.Levels.GetLevel(_type);
        RemainingTime = level > 0 ? _spec.GetPeriod(level) : _spec.FirstAttackDelay;
    }

    private void OnEnable()
    {
        _manager.Changed += HandleChanged;
        Refresh();
    }

    private void OnDisable()
    {
        _manager.Changed -= HandleChanged;
    }

    private void Update()
    {
        if (!_isUnlocked || _isLocked)
            return;

        RemainingTime = Mathf.Max(0f, RemainingTime - Time.deltaTime);

        // 노릴 적이 없으면 0에 멈춘 채 매 프레임 다시 시도한다.
        if (RemainingTime > 0f || !_attack.TryAttack(_attackData))
            return;

        RemainingTime = _period;
        AttackStarted?.Invoke();
    }

    /// <summary>
    /// 잠그면 남은 시간을 멈추고 진행 중인 공격을 피해 없이 없앤다. 풀면 남은 시간부터 이어서 센다.
    /// </summary>
    public void SetLocked(bool isLocked)
    {
        _isLocked = isLocked;

        if (isLocked)
        {
            _attack.Cancel();
        }
    }

    private void HandleChanged(UpgradeType type)
    {
        if (type == _type)
        {
            Refresh();
        }
    }

    // 진행 중인 대기는 건드리지 않는다. 새 주기는 다음 공격을 시작할 때부터 쓴다.
    private void Refresh()
    {
        int level = _manager.Levels.GetLevel(_type);
        _isUnlocked = level > 0;

        if (!_isUnlocked)
            return;

        _attackData = new CompanionAttackData(
            _spec.GetDamage(level),
            _spec.GetRange(level),
            _spec.AttackDuration);
        _period = _spec.GetPeriod(level);
    }
}
