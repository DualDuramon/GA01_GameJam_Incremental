using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// 테스트용. 죽은 몬스터를 일정 시간 뒤 자기 군집 안의 무작위 위치에 되살려 명단에 다시 등록한다.
/// 필드가 꺼지면 부활 대기를 모두 취소하고, 다시 켜지면 자기 아래의 몬스터를 전부 새로 놓아 새 필드를 대신한다.
/// 다른 스크립트는 이 스크립트를 참조하지 않는다. 씬에서 빼고 파일을 지우면 제거가 끝난다.
/// </summary>
public class TestMonsterRespawner : MonoBehaviour
{
    private const int MaxPositionAttempts = 20;

    [SerializeField] private MonsterRegistry _monsterRegistry;
    [SerializeField, Min(0f)] private float _respawnDelay = 3f;

    private CancellationTokenSource _cancellation;
    private bool _hasBeenEnabled;

    private void OnEnable()
    {
        _cancellation = new CancellationTokenSource();
        _monsterRegistry.MonsterDied += HandleMonsterDied;

        // 게임을 시작할 때는 씬에 배치한 자리를 그대로 쓴다.
        if (_hasBeenEnabled)
        {
            RefillAsync(_cancellation.Token).Forget();
        }

        _hasBeenEnabled = true;
    }

    private void OnDisable()
    {
        _monsterRegistry.MonsterDied -= HandleMonsterDied;

        _cancellation.Cancel();
        _cancellation.Dispose();
        _cancellation = null;
    }

    private void HandleMonsterDied(IDamageable target)
    {
        // 보스는 되살리지 않는다.
        if (target is Monster monster)
        {
            RespawnAsync(monster, _cancellation.Token).Forget();
        }
    }

    private async UniTaskVoid RespawnAsync(Monster monster, CancellationToken cancellationToken)
    {
        // 대기는 꺼진 해골이 아니라 이 컴포넌트가 맡는다.
        await UniTask.Delay(TimeSpan.FromSeconds(_respawnDelay), cancellationToken: cancellationToken);

        Respawn(monster);
    }

    private async UniTaskVoid RefillAsync(CancellationToken cancellationToken)
    {
        // 부모가 켜지는 도중에는 자식을 껐다 켤 수 없으므로 다음 프레임에 한다.
        await UniTask.NextFrame(cancellationToken);

        foreach (Monster monster in GetComponentsInChildren<Monster>(true))
        {
            // 켜진 NavMeshAgent는 위치만 바꾸면 제대로 옮겨지지 않는다. 다시 켤 때 HP도 가득 찬다.
            monster.gameObject.SetActive(false);
            Respawn(monster);
        }
    }

    private void Respawn(Monster monster)
    {
        // 자리를 찾지 못하면 죽은 자리에 그대로 나타난다.
        if (TryPickPosition(monster, out Vector3 position))
        {
            monster.transform.position = position;
        }

        monster.gameObject.SetActive(true);
        _monsterRegistry.Register(monster);
    }

    private bool TryPickPosition(Monster monster, out Vector3 position)
    {
        position = default;

        // 몬스터가 꺼져 있으므로 비활성 오브젝트도 포함해 찾는다.
        MonsterCluster cluster = monster.GetComponentInParent<MonsterCluster>(true);

        if (cluster == null)
            return false;

        // 꺼져 있는 몬스터는 찾지 않으므로 살아 있는 몬스터만 비교한다.
        Monster[] aliveMonsters = FindObjectsByType<Monster>(FindObjectsSortMode.None);

        for (int i = 0; i < MaxPositionAttempts; i++)
        {
            Vector2 offset = Random.insideUnitCircle * cluster.Radius;
            Vector3 candidate = cluster.transform.position + new Vector3(offset.x, 0f, offset.y);

            if (cluster.TryGetWalkablePoint(candidate, out position)
                && !IsOverlapping(monster, position, aliveMonsters))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsOverlapping(Monster monster, Vector3 position, Monster[] others)
    {
        foreach (Monster other in others)
        {
            float dx = other.transform.position.x - position.x;
            float dz = other.transform.position.z - position.z;
            float minDistance = monster.BodyRadius + other.BodyRadius;

            if (dx * dx + dz * dz < minDistance * minDistance)
                return true;
        }

        return false;
    }
}
