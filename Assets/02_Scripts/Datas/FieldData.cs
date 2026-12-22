using UnityEngine;

/// <summary>
/// 필드 한 판의 설정값. 실행 중에는 읽기만 한다.
/// </summary>
[CreateAssetMenu(fileName = "FieldData", menuName = "Data/Field Data")]
public class FieldData : ScriptableObject
{
    [Tooltip("필드 limit. 한 필드에 동시에 존재할 수 있는 몬스터 수의 상한이다.")]
    [SerializeField, Min(1)] private int _monsterLimit = 160;

    public int MonsterLimit => _monsterLimit;
}
