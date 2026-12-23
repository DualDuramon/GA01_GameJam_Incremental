using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 자기 군집 안에서 대기와 이동을 반복한다. 피격에는 반응하지 않는다.
/// 활성화될 때마다 대기부터 새로 시작하므로 게임 시작과 재등장을 같은 코드로 처리한다.
/// </summary>
[RequireComponent(typeof(Monster), typeof(NavMeshAgent))]
public class MonsterMovement : MonoBehaviour
{
    private enum State
    {
        Waiting,
        Moving,
        Stopped,
    }

    private const int MaxDestinationAttempts = 20;

    private Monster _monster;
    private NavMeshAgent _agent;
    private MonsterCluster _cluster;

    private State _state;
    private int _consecutiveWaits;

    // 대기 중에는 대기가 끝나는 시각, 이동 중에는 이동을 포기하는 시각이다.
    private float _stateEndTime;

    private void Awake()
    {
        _monster = GetComponent<Monster>();
        _agent = GetComponent<NavMeshAgent>();
    }

    private void OnEnable()
    {
        // 죽을 때 꺼 두었다. 새 자리로 옮겨진 뒤에 켜야 그 자리에서 시작한다.
        _agent.enabled = true;

        // 다시 켜질 때 다른 군집으로 옮겨져 있을 수 있다.
        _cluster = GetComponentInParent<MonsterCluster>();
        _consecutiveWaits = 0;
        StartWaiting();
    }

    private void Start()
    {
        // 활성화 도중에는 부모를 바꿀 수 없는 경우가 있어 임시 군집은 Start에서 만든다.
        if (_cluster == null)
        {
            Debug.LogWarning($"{name}: 소속된 군집이 없어 현재 위치에 임시 군집을 만든다.", this);

            var clusterObject = new GameObject($"MonsterCluster (임시, {name})");
            clusterObject.transform.position = transform.position;
            _cluster = clusterObject.AddComponent<MonsterCluster>();
            transform.SetParent(clusterObject.transform);
        }
    }

    private void Update()
    {
        if (_state == State.Waiting)
        {
            UpdateWaiting();
        }
        else if (_state == State.Moving)
        {
            UpdateMoving();
        }
    }

    /// <summary>
    /// 그 자리에 멈추고 다른 몬스터의 길도 막지 않는다. 다시 활성화될 때까지 움직이지 않는다.
    /// </summary>
    public void Stop()
    {
        _state = State.Stopped;
        _agent.enabled = false;
    }

    private void UpdateWaiting()
    {
        if (Time.time < _stateEndTime)
            return;

        MonsterData data = _monster.Data;

        if (_consecutiveWaits >= data.MaxConsecutiveWaits || Random.value < data.MoveChance)
        {
            StartMoving();
        }
        else
        {
            StartWaiting();
        }
    }

    private void UpdateMoving()
    {
        // 경로를 계산하는 동안에는 남은 거리를 믿을 수 없으므로 도착으로 보지 않는다.
        bool hasArrived = !_agent.pathPending
            && _agent.remainingDistance <= _agent.stoppingDistance;

        if (!hasArrived && Time.time < _stateEndTime)
            return;

        // 경로만 지우면 남은 속도로 미끄러지므로 속도도 없앤다.
        _agent.ResetPath();
        _agent.velocity = Vector3.zero;

        StartWaiting();
    }

    private void StartWaiting()
    {
        MonsterData data = _monster.Data;

        // 대기 중에 밀려도 몸을 돌리지 않는다.
        _agent.updateRotation = false;

        _state = State.Waiting;
        _consecutiveWaits++;
        _stateEndTime = Time.time + Random.Range(data.MinWaitDuration, data.MaxWaitDuration);
    }

    private void StartMoving()
    {
        MonsterData data = _monster.Data;

        // 목적지를 찾지 못해도 이동을 시도한 것이므로 횟수를 되돌린다.
        _consecutiveWaits = 0;
        _agent.speed = data.MoveSpeed;
        _agent.angularSpeed = data.TurnSpeed;

        if (!TryPickDestination(out Vector3 destination) || !_agent.SetDestination(destination))
        {
            StartWaiting();
            return;
        }

        _agent.updateRotation = true;
        _state = State.Moving;
        _stateEndTime = Time.time + data.MoveTimeout;
    }

    private bool TryPickDestination(out Vector3 destination)
    {
        MonsterData data = _monster.Data;

        for (int i = 0; i < MaxDestinationAttempts; i++)
        {
            Quaternion direction = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            float distance = Random.Range(data.MinMoveDistance, data.MaxMoveDistance);
            Vector3 candidate = transform.position + direction * Vector3.forward * distance;

            if (_cluster.TryGetWalkablePoint(candidate, out destination))
                return true;
        }

        destination = default;
        return false;
    }
}
