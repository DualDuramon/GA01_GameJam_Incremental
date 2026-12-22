using UnityEngine;

/// <summary>
/// 몬스터 종류별 밸런스 수치. 실행 중에는 읽기만 한다.
/// </summary>
[CreateAssetMenu(fileName = "MonsterData", menuName = "Data/Monster Data")]
public class MonsterData : ScriptableObject
{
    [SerializeField, Min(1)] private int _maxHp = 5;
    [SerializeField, Min(0)] private int _experienceReward = 1;

    public int MaxHp => _maxHp;
    public int ExperienceReward => _experienceReward;
}
