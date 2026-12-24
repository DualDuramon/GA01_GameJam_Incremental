using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// 해골을 필드 limit만큼 만들어 보관하고, 필드를 시작할 때와 일정 시간마다 군집에 놓는다. 추가로 소환할 때는 마법진을 띄운다.
/// 언제 채우고 비우는지는 FieldManager가 정하며, 필드 전환은 모른다.
/// </summary>
public class MonsterSpawner : MonoBehaviour
{
    private const int MaxPositionAttempts = 20;

    [SerializeField] private FieldData _data;
    [SerializeField] private MonsterRegistry _monsterRegistry;
    [SerializeField] private Monster _monsterPrefab;

    [Tooltip("같은 군집의 해골과 띄울 최소 간격. 중심끼리 잰다.")]
    [SerializeField, Min(0f)] private float _minSpacing = 1.2f;

    [Header("소환 마법진")]
    [SerializeField] private GameObject _magicCirclePrefab;
    [Tooltip("프리팹의 원래 크기에 곱하는 배율. 군집 영역을 덮도록 맞춘다.")]
    [SerializeField, Min(0f)] private float _magicCircleScale = 1.3f;
    [Tooltip("마법진을 파괴하기까지의 시간(초).")]
    [SerializeField, Min(0f)] private float _magicCircleLifetime = 4f;

    private readonly List<Monster> _monsters = new();
    private readonly List<Monster> _neighbors = new();

    // 수명이 소환 간격보다 길면 둘 이상 떠 있을 수 있다.
    private readonly List<GameObject> _magicCircles = new();

    private bool _isSpawning;
    private float _nextSpawnTime;

    /// <summary>
    /// 다음 소환까지의 시간을 새로 세기 시작했다. 값은 걸리는 시간(초)이다.
    /// </summary>
    public event Action<float> CountdownStarted;
    public event Action CountdownStopped;

    /// <summary>
    /// 지금 맵의 군집. 필드를 채우기 전과 보스전에서는 비어 있다. 맵마다 달라지므로 보관하지 말고 쓸 때마다 읽는다.
    /// </summary>
    public IReadOnlyList<MonsterCluster> CurrentClusters { get; private set; } = Array.Empty<MonsterCluster>();

    private void Awake()
    {
        // 켜진 곳에 만들면 NavMeshAgent가 엉뚱한 자리에서 바로 켜진다.
        var storage = new GameObject("MonsterStorage");
        storage.SetActive(false);
        storage.transform.SetParent(transform);

        for (int i = 0; i < _data.MonsterLimit; i++)
        {
            Monster monster = Instantiate(_monsterPrefab, storage.transform);

            // 부모가 꺼져 있어도 자신은 켜진 상태다. 직접 꺼야 쓸 수 있는 해골로 찾을 수 있다.
            monster.gameObject.SetActive(false);
            _monsters.Add(monster);
        }
    }

    private void Update()
    {
        // 해골이 없으면 곧 소탕 전환이 시작되므로 새로 소환하지 않는다.
        if (!_isSpawning || Time.time < _nextSpawnTime || _monsterRegistry.AliveCount == 0)
            return;

        SpawnGroup();
        StartCountdown();
    }

    /// <summary>
    /// 시작 수만큼 군집에 하나씩 돌아가며 놓는다. 군집은 켜져 있어야 한다.
    /// </summary>
    public void Fill(IReadOnlyList<MonsterCluster> clusters)
    {
        CurrentClusters = clusters;

        for (int i = 0; i < _data.StartMonsterCount; i++)
        {
            Place(clusters[i % clusters.Count]);
        }
    }

    public void Clear()
    {
        foreach (Monster monster in _monsters)
        {
            monster.gameObject.SetActive(false);
        }

        // 남겨 두면 밝아진 새 맵에 이전 필드의 마법진이 보인다. 이미 수명이 끝난 것은 무시된다.
        foreach (GameObject magicCircle in _magicCircles)
        {
            Destroy(magicCircle);
        }

        _magicCircles.Clear();
        CurrentClusters = Array.Empty<MonsterCluster>();
        _monsterRegistry.Clear();
    }

    public void StartSpawning()
    {
        _isSpawning = true;
        StartCountdown();
    }

    public void StopSpawning()
    {
        _isSpawning = false;
        CountdownStopped?.Invoke();
    }

    private void StartCountdown()
    {
        _nextSpawnTime = Time.time + _data.SpawnInterval;
        CountdownStarted?.Invoke(_data.SpawnInterval);
    }

    private void SpawnGroup()
    {
        int count = Mathf.Min(_data.SpawnCount, _data.MonsterLimit - _monsterRegistry.AliveCount);

        if (count <= 0)
            return;

        MonsterCluster cluster = CurrentClusters[Random.Range(0, CurrentClusters.Count)];

        for (int i = 0; i < count; i++)
        {
            Place(cluster);
        }

        ShowMagicCircle(cluster.transform.position);
        SoundManager.Instance.Play(SfxType.MonsterSpawn);
    }

    private void ShowMagicCircle(Vector3 position)
    {
        GameObject magicCircle = Instantiate(_magicCirclePrefab, position, Quaternion.identity);
        magicCircle.transform.localScale *= _magicCircleScale;
        Destroy(magicCircle, _magicCircleLifetime);

        _magicCircles.RemoveAll(circle => circle == null);
        _magicCircles.Add(magicCircle);
    }

    private void Place(MonsterCluster cluster)
    {
        Monster monster = _monsters.Find(candidate => !candidate.gameObject.activeSelf);

        if (monster == null)
        {
            monster = FindOldestCorpse();
        }

        // 플레이 중에 필드 limit을 늘리면 만들어 둔 수가 모자랄 수 있다.
        if (monster == null)
            return;

        // 켜진 NavMeshAgent는 위치만 바꾸면 제대로 옮겨지지 않으므로 꺼진 채로 옮긴다.
        // 시체를 다시 쓸 때도 한 번 꺼야 켜지면서 이전 상태가 지워진다.
        monster.gameObject.SetActive(false);
        monster.transform.SetParent(cluster.transform);
        monster.transform.SetPositionAndRotation(
            PickPosition(cluster),
            Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));

        monster.gameObject.SetActive(true);
        _monsterRegistry.Register(monster);
    }

    private Monster FindOldestCorpse()
    {
        Monster oldest = null;

        foreach (Monster monster in _monsters)
        {
            if (monster.IsDead && (oldest == null || monster.DeathTime < oldest.DeathTime))
            {
                oldest = monster;
            }
        }

        return oldest;
    }

    /// <summary>
    /// 걸을 수 있고 겹치지 않는 자리를 고른다. 없으면 겹치는 자리, 그것도 없으면 군집의 가운데를 쓴다.
    /// </summary>
    private Vector3 PickPosition(MonsterCluster cluster)
    {
        Vector3 center = cluster.transform.position;
        Vector3 fallback = center;

        // 군집끼리는 떨어져 있어 같은 군집만 비교하면 된다. 꺼진 해골은 찾지 않는다.
        cluster.GetComponentsInChildren(_neighbors);

        for (int i = 0; i < MaxPositionAttempts; i++)
        {
            Vector2 offset = Random.insideUnitCircle * cluster.Radius;
            Vector3 candidate = center + new Vector3(offset.x, 0f, offset.y);

            if (!cluster.TryGetWalkablePoint(candidate, out Vector3 point))
                continue;

            if (!IsOverlapping(point))
                return point;

            fallback = point;
        }

        return fallback;
    }

    private bool IsOverlapping(Vector3 position)
    {
        foreach (Monster neighbor in _neighbors)
        {
            // 곧 사라질 시체는 자리를 막지 않는다.
            if (neighbor.IsDead)
                continue;

            float dx = neighbor.Position.x - position.x;
            float dz = neighbor.Position.z - position.z;

            if (dx * dx + dz * dz < _minSpacing * _minSpacing)
                return true;
        }

        return false;
    }
}
