using System;
using UnityEngine;

/// <summary>
/// 보스 한 종류의 밸런스 수치. 실행 중에는 읽기만 한다.
/// </summary>
[CreateAssetMenu(fileName = "BossData", menuName = "Data/Boss Data")]
public class BossData : ScriptableObject
{
    [Header("능력치")]
    [Tooltip("성장 단계 1의 HP.")]
    [SerializeField] private double _maxHp = 450d;

    [Tooltip("성장 단계가 오를 때마다 HP에 곱하는 배율.")]
    [SerializeField] private double _hpGrowth = 2d;

    [Tooltip("성장 단계 1의 공격력.")]
    [SerializeField] private double _attackDamage = 12d;

    [Tooltip("성장 단계가 오를 때마다 공격력에 곱하는 배율.")]
    [SerializeField] private double _attackDamageGrowth = 1.1;

    [Tooltip("공격력의 상한. 마법사의 HP는 오르지 않으므로, 없으면 언젠가 한 방에 쓰러진다.")]
    [SerializeField] private double _maxAttackDamage = 25d;

    [Header("행동 - 대기와 추첨")]
    [SerializeField, Min(0f)] private float _minWaitDuration = 1f;
    [SerializeField, Min(0f)] private float _maxWaitDuration = 2f;

    [Tooltip("대기가 끝날 때 공격할 확률. 나머지는 순간이동이다.")]
    [SerializeField, Range(0f, 1f)] private float _attackChance = 0.5f;

    [Header("행동 - 공격")]
    [Tooltip("구체가 마법사에게 닿을 때까지 걸리는 시간.")]
    [SerializeField, Min(0.05f)] private float _projectileDuration = 0.6f;

    [Header("행동 - 순간이동")]
    [Tooltip("이 횟수만큼 연속으로 순간이동하면 추첨 없이 공격한다.")]
    [SerializeField, Min(0)] private int _maxConsecutiveTeleports = 2;

    [Tooltip("사라졌다가 다시 나타날 때까지 걸리는 시간.")]
    [SerializeField, Min(0f)] private float _vanishDuration = 0.3f;

    [Tooltip("지금 자리에서 이보다 가까운 곳으로는 순간이동하지 않는다.")]
    [SerializeField, Min(0f)] private float _minTeleportDistance = 6f;

    [Header("보상")]
    [SerializeField, Min(0)] private int _smallOrbCount = 10;
    [SerializeField, Min(0)] private int _mediumOrbCount = 4;
    [SerializeField, Min(0)] private int _largeOrbCount = 2;
    [SerializeField] private double _jam = 5d;

    public float MinWaitDuration => _minWaitDuration;
    public float MaxWaitDuration => _maxWaitDuration;
    public float AttackChance => _attackChance;

    public float ProjectileDuration => _projectileDuration;

    public int MaxConsecutiveTeleports => _maxConsecutiveTeleports;
    public float VanishDuration => _vanishDuration;
    public float MinTeleportDistance => _minTeleportDistance;

    public int SmallOrbCount => _smallOrbCount;
    public int MediumOrbCount => _mediumOrbCount;
    public int LargeOrbCount => _largeOrbCount;
    public double Jam => _jam;

    public double GetMaxHp(int stage)
    {
        return StageGrowth.EvaluateCeil(_maxHp, _hpGrowth, stage);
    }

    public double GetAttackDamage(int stage)
    {
        return StageGrowth.EvaluateCeil(_attackDamage, _attackDamageGrowth, stage, _maxAttackDamage);
    }

    private void OnValidate()
    {
        _maxHp = Math.Max(1d, _maxHp);
        _hpGrowth = Math.Max(1d, _hpGrowth);
        _attackDamage = Math.Max(0d, _attackDamage);
        _attackDamageGrowth = Math.Max(1d, _attackDamageGrowth);
        _maxAttackDamage = Math.Max(_attackDamage, _maxAttackDamage);
        _maxWaitDuration = Mathf.Max(_minWaitDuration, _maxWaitDuration);
        _jam = Math.Max(0d, _jam);
    }
}
