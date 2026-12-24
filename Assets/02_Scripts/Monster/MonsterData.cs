using System;
using UnityEngine;

/// <summary>
/// 몬스터 종류별 밸런스 수치. 실행 중에는 읽기만 한다.
/// </summary>
[CreateAssetMenu(fileName = "MonsterData", menuName = "Data/Monster Data")]
public class MonsterData : ScriptableObject
{
    [Tooltip("성장 단계 1의 HP.")]
    [SerializeField] private double _maxHp = 5d;

    [Tooltip("성장 단계가 오를 때마다 HP에 곱하는 배율.")]
    [SerializeField] private double _hpGrowth = 1.8;

    [Header("드랍 - 경험치 구슬 개수")]
    [SerializeField, Min(0)] private int _smallOrbCount = 1;
    [SerializeField, Min(0)] private int _mediumOrbCount;
    [SerializeField, Min(0)] private int _largeOrbCount;

    [Header("배회 - 대기")]
    [SerializeField, Min(0f)] private float _minWaitDuration = 1f;
    [SerializeField, Min(0f)] private float _maxWaitDuration = 3f;

    [Tooltip("이 횟수만큼 연속으로 대기하면 추첨 없이 움직인다.")]
    [SerializeField, Min(1)] private int _maxConsecutiveWaits = 3;

    [Tooltip("대기가 끝날 때마다 움직일 확률.")]
    [SerializeField, Range(0f, 1f)] private float _moveChance = 0.5f;

    [Header("배회 - 이동")]
    [SerializeField, Min(0f)] private float _minMoveDistance = 1f;
    [SerializeField, Min(0f)] private float _maxMoveDistance = 4f;

    [Tooltip("초당 이동 거리.")]
    [SerializeField, Min(0f)] private float _moveSpeed = 1.5f;

    [Tooltip("초당 회전 각도.")]
    [SerializeField, Min(0f)] private float _turnSpeed = 360f;

    [Tooltip("이 시간 안에 도착하지 못하면 그 자리에 멈춘다.")]
    [SerializeField, Min(0f)] private float _moveTimeout = 5f;

    public int SmallOrbCount => _smallOrbCount;
    public int MediumOrbCount => _mediumOrbCount;
    public int LargeOrbCount => _largeOrbCount;

    public float MinWaitDuration => _minWaitDuration;
    public float MaxWaitDuration => _maxWaitDuration;
    public int MaxConsecutiveWaits => _maxConsecutiveWaits;
    public float MoveChance => _moveChance;

    public float MinMoveDistance => _minMoveDistance;
    public float MaxMoveDistance => _maxMoveDistance;
    public float MoveSpeed => _moveSpeed;
    public float TurnSpeed => _turnSpeed;
    public float MoveTimeout => _moveTimeout;

    public double GetMaxHp(int stage)
    {
        return StageGrowth.EvaluateCeil(_maxHp, _hpGrowth, stage);
    }

    private void OnValidate()
    {
        _maxHp = Math.Max(1d, _maxHp);
        _hpGrowth = Math.Max(1d, _hpGrowth);
        _maxWaitDuration = Mathf.Max(_minWaitDuration, _maxWaitDuration);
        _maxMoveDistance = Mathf.Max(_minMoveDistance, _maxMoveDistance);
    }
}
