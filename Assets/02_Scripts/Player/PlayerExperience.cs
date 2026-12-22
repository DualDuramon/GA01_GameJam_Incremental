using System;
using UnityEngine;

/// <summary>
/// 누적 경험치를 관리한다. 명단의 사망 알림마다 그 몬스터의 처치 경험치를 더한다.
/// 누가 처치했는지는 상관하지 않는다.
/// </summary>
public class PlayerExperience : MonoBehaviour
{
    [SerializeField] private MonsterRegistry _monsterRegistry;

    public event Action<int> Changed;

    public int Experience { get; private set; }

    private void OnEnable()
    {
        _monsterRegistry.MonsterDied += HandleMonsterDied;
    }

    private void OnDisable()
    {
        _monsterRegistry.MonsterDied -= HandleMonsterDied;
    }

    private void HandleMonsterDied(Monster monster)
    {
        Experience += monster.ExperienceReward;
        Changed?.Invoke(Experience);
    }
}
