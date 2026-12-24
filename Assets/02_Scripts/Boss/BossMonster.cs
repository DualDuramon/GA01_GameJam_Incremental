using System;
using UnityEngine;

/// <summary>
/// 보스의 HP와 피격을 관리한다. 행동은 BossMonsterAI가 맡는다.
/// 죽으면 처치 이펙트를 남기고 꺼지며, 다음 보스전을 시작할 때 Revive로 되살린다.
/// </summary>
public class BossMonster : MonoBehaviour, IDamageable, IExperienceDropper, IHealth
{
    [SerializeField] private BossData _data;
    [SerializeField] private GameObject _model;

    [Tooltip("범위 판정에 쓰는 몸통 반경. 지팡이처럼 튀어나온 부분은 제외한다.")]
    [SerializeField, Min(0f)] private float _bodyRadius = 1.2f;

    [Tooltip("데미지 숫자를 띄울 높이. 발밑에서 잰다.")]
    [SerializeField] private float _damageTextHeight = 6.4f;

    [Header("처치 이펙트")]
    [SerializeField] private GameObject _deathEffectPrefab;
    [SerializeField, Min(0f)] private float _deathEffectHeight = 2f;
    [SerializeField, Min(0f)] private float _deathEffectLifetime = 3f;

    public event Action<double> Damaged;

    public BossData Data => _data;
    public double CurrentHp { get; private set; }
    public double MaxHp { get; private set; }
    public double AttackDamage { get; private set; }
    public bool IsDead => CurrentHp <= 0d;

    public Vector3 Position => transform.position;
    public float BodyRadius => _bodyRadius;
    public Vector3 DamageTextPosition => transform.position + Vector3.up * _damageTextHeight;

    public int SmallOrbCount => _data.SmallOrbCount;
    public int MediumOrbCount => _data.MediumOrbCount;
    public int LargeOrbCount => _data.LargeOrbCount;

    /// <summary>
    /// 지금 성장 단계의 능력치로 HP를 가득 채워 켠다.
    /// </summary>
    public void Revive()
    {
        int stage = ProgressManager.Instance.Progress.Stage;
        MaxHp = _data.GetMaxHp(stage);
        AttackDamage = _data.GetAttackDamage(stage);
        CurrentHp = MaxHp;
        gameObject.SetActive(true);
        SetVisible(true);
    }

    /// <summary>
    /// 모델만 숨긴다. 오브젝트까지 끄면 BossMonsterAI가 멈춰 다시 나타나지 못한다.
    /// </summary>
    public void SetVisible(bool isVisible)
    {
        _model.SetActive(isVisible);
    }

    /// <summary>
    /// 피해를 받는다. 이번 피해로 죽었으면 true를 돌려준다.
    /// 이미 죽은 보스는 피해를 무시한다.
    /// </summary>
    public bool TakeDamage(double damage)
    {
        if (IsDead)
            return false;

        CurrentHp -= damage;
        Damaged?.Invoke(damage);

        if (!IsDead)
            return false;

        Vector3 effectPosition = transform.position + Vector3.up * _deathEffectHeight;
        Destroy(Instantiate(_deathEffectPrefab, effectPosition, Quaternion.identity), _deathEffectLifetime);
        gameObject.SetActive(false);
        return true;
    }
}
