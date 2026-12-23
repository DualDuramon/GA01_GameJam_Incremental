using UnityEngine;

/// <summary>
/// 필드 한 판의 설정값. 실행 중에는 읽기만 한다.
/// </summary>
[CreateAssetMenu(fileName = "FieldData", menuName = "Data/Field Data")]
public class FieldData : ScriptableObject
{
    [Tooltip("필드 limit. 한 필드에 동시에 존재할 수 있는 몬스터 수의 상한이다. 플레이 중에 늘리면 다시 시작해야 적용된다.")]
    [SerializeField, Min(1)] private int _monsterLimit = 160;

    [Tooltip("필드를 시작할 때 놓는 해골 수. 필드 limit을 넘을 수 없다.")]
    [SerializeField, Min(1)] private int _startMonsterCount = 150;

    [Header("추가 소환")]
    [Tooltip("추가로 소환하는 간격(초).")]
    [SerializeField, Min(1f)] private float _spawnInterval = 20f;

    [Tooltip("한 번에 소환하는 수. 필드 limit까지 남은 자리가 이보다 적으면 남은 만큼만 소환한다.")]
    [SerializeField, Min(1)] private int _spawnCount = 5;

    public int MonsterLimit => _monsterLimit;
    public int StartMonsterCount => _startMonsterCount;
    public float SpawnInterval => _spawnInterval;
    public int SpawnCount => _spawnCount;

    private void OnValidate()
    {
        _startMonsterCount = Mathf.Min(_startMonsterCount, _monsterLimit);
    }
}
