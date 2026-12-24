using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// 지금 어떤 맵이고 사냥 중인지를 관리한다. 해골을 모두 잡으면 무작위로 고른 다음 맵으로 전환한다.
/// 보스전은 모르며, 보스전 쪽에서 맵 교체를 요청한다.
/// </summary>
public class FieldManager : MonoBehaviour
{
    [Tooltip("무작위로 고를 맵. 두 개 이상 넣는다.")]
    [SerializeField] private Field[] _fields;
    [SerializeField] private MonsterSpawner _monsterSpawner;
    [SerializeField] private MonsterRegistry _monsterRegistry;
    [SerializeField] private StageTransition _transition;

    [Header("플레이어")]
    [SerializeField] private PlayerNormalAttack _playerAttack;
    [SerializeField] private CompanionManager _companionManager;
    [SerializeField] private ExperienceOrbSpawner _orbSpawner;

    private Field _currentField;

    public event Action<string> FieldChanged;

    /// <summary>
    /// 전환 중과 보스전 중에는 false다.
    /// </summary>
    public bool IsHunting { get; private set; }

    // 첫 맵은 Start에서 고르므로 그 전에는 비어 있다.
    public string CurrentFieldName => _currentField?.Name;

    private void Start()
    {
        foreach (Field field in _fields)
        {
            field.FindClusters();
            field.Root.SetActive(false);
        }

        ChangeField(true);
        StartHunting();
        SoundManager.Instance.PlayBgm(BgmType.InGame);
    }

    private void Update()
    {
        // 보스전과 맵 교체로도 명단이 비므로 사냥 중일 때만 소탕으로 본다.
        if (IsHunting && _monsterRegistry.AliveCount == 0)
        {
            MoveToNextFieldAsync(destroyCancellationToken).Forget();
        }
    }

    public void StartHunting()
    {
        IsHunting = true;
        _monsterSpawner.StartSpawning();
    }

    public void StopHunting()
    {
        IsHunting = false;
        _monsterSpawner.StopSpawning();
    }

    /// <summary>
    /// 지금 맵을 뺀 무작위 맵으로 바꾼다. 화면이 완전히 어두울 때만 부른다.
    /// </summary>
    public void ChangeField(bool withMonsters)
    {
        // 해골은 군집의 자식이다. 맵을 먼저 끄면 켜진 채로 숨어, 다음에 그 맵을 켤 때 다시 나타난다.
        _monsterSpawner.Clear();
        _currentField?.Root.SetActive(false);

        Field[] candidates = Array.FindAll(_fields, field => field != _currentField);
        _currentField = candidates[Random.Range(0, candidates.Length)];
        _currentField.Root.SetActive(true);
        _companionManager.CompleteSummons();

        if (withMonsters)
        {
            _monsterSpawner.Fill(_currentField.Clusters);
        }

        FieldChanged?.Invoke(_currentField.Name);
    }

    private async UniTaskVoid MoveToNextFieldAsync(CancellationToken cancellationToken)
    {
        StopHunting();
        _playerAttack.SetLocked(true);
        _companionManager.SetLocked(true);

        await _transition.PlayAsync(EnterNextField, cancellationToken);

        _playerAttack.SetLocked(false);
        _companionManager.SetLocked(false);
        StartHunting();
    }

    private void EnterNextField()
    {
        // 포탈이 열린 동안 도착하지 못한 구슬도 경험치를 잃지 않는다.
        _orbSpawner.CollectFlyingOrbs();
        ChangeField(true);
    }

    [Serializable]
    private class Field
    {
        [SerializeField] private GameObject _root;

        [Tooltip("HUD에 표시할 이름.")]
        [SerializeField] private string _name;

        public GameObject Root => _root;
        public string Name => _name;
        public MonsterCluster[] Clusters { get; private set; }

        public void FindClusters()
        {
            Clusters = _root.GetComponentsInChildren<MonsterCluster>(true);
        }
    }
}
