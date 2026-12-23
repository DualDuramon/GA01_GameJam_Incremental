using System;
using UnityEngine;

/// <summary>
/// 보스의 종류와 관계없는 보스전 수치. 실행 중에는 읽기만 한다.
/// </summary>
[CreateAssetMenu(fileName = "BossBattleData", menuName = "Data/Boss Battle Data")]
public class BossBattleData : ScriptableObject
{
    [SerializeField] private double _playerMaxHp = 100d;

    [Tooltip("패배한 뒤 다시 도전할 수 있을 때까지 걸리는 시간(초).")]
    [SerializeField, Min(0f)] private float _recoveryDuration = 60f;

    public double PlayerMaxHp => _playerMaxHp;
    public float RecoveryDuration => _recoveryDuration;

    private void OnValidate()
    {
        _playerMaxHp = Math.Max(1d, _playerMaxHp);
    }
}
