using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 대기한 뒤 공격과 순간이동 중 하나를 뽑아 반복한다. 피격에는 반응하지 않는다.
/// 언제 시작하고 멈추는지는 BossBattleManager가 정한다.
/// </summary>
public class BossMonsterAI : MonoBehaviour
{
    private enum State
    {
        Stopped,
        Waiting,
        Vanished,
    }

    [SerializeField] private BossMonster _boss;

    [Tooltip("구체가 나오는 곳. 지팡이 끝이다.")]
    [SerializeField] private Transform _muzzle;
    [SerializeField] private BossProjectile _projectilePrefab;

    [Header("순간이동 이펙트")]
    [SerializeField] private GameObject _teleportEffectPrefab;
    [SerializeField, Min(0f)] private float _teleportEffectLifetime = 1.5f;

    [Header("씬")]
    [SerializeField] private BossArena _arena;
    [SerializeField] private PlayerHealth _player;
    [SerializeField] private MonsterRegistry _monsterRegistry;

    private readonly List<BossProjectile> _projectiles = new();

    private State _state = State.Stopped;
    private float _stateEndTime;
    private int _consecutiveTeleports;
    private Vector3 _destination;
    private bool _isStopRequested;

    private void Update()
    {
        if (_state == State.Stopped || Time.time < _stateEndTime)
            return;

        if (_state == State.Waiting)
        {
            ChooseAction();
        }
        else
        {
            Appear();
        }
    }

    /// <summary>
    /// 이동 범위의 가운데에 세우고 맞을 수 있게 한다. 아직 행동하지는 않는다.
    /// </summary>
    public void Prepare()
    {
        _state = State.Stopped;
        _isStopRequested = false;
        _consecutiveTeleports = 0;

        Place(_arena.Center);
        _monsterRegistry.Register(_boss);
    }

    public void Begin()
    {
        StartWaiting();
    }

    /// <summary>
    /// 날아가던 구체를 없애고 멈춘다. 사라져 있던 중이면 나타난 뒤 멈춘다.
    /// </summary>
    public void Stop()
    {
        foreach (BossProjectile projectile in _projectiles)
        {
            // 이미 터진 구체는 스스로 파괴된다.
            if (projectile != null)
            {
                projectile.Cancel();
            }
        }

        _projectiles.Clear();

        if (_state == State.Vanished)
        {
            _isStopRequested = true;
        }
        else
        {
            _state = State.Stopped;
        }
    }

    private void ChooseAction()
    {
        BossData data = _boss.Data;
        bool canTeleport = _consecutiveTeleports < data.MaxConsecutiveTeleports;

        if (canTeleport
            && Random.value >= data.AttackChance
            && _arena.TryPickPosition(transform.position, data.MinTeleportDistance, out _destination))
        {
            Vanish();
        }
        else
        {
            Attack();
        }
    }

    private void Attack()
    {
        BossData data = _boss.Data;
        _consecutiveTeleports = 0;

        BossProjectile projectile = Instantiate(_projectilePrefab, _muzzle.position, Quaternion.identity);
        projectile.Launch(_player, data.AttackDamage, data.ProjectileDuration);

        _projectiles.RemoveAll(flying => flying == null);
        _projectiles.Add(projectile);

        // 구체가 닿을 때까지 기다리지 않는다.
        StartWaiting();
    }

    private void Vanish()
    {
        _consecutiveTeleports++;

        // 피해만 무시하면 맞지 않았는데 데미지 숫자가 뜨므로 명단에서 뺀다.
        _monsterRegistry.Unregister(_boss);
        PlayTeleportEffect();
        _boss.SetVisible(false);

        _state = State.Vanished;
        _stateEndTime = Time.time + _boss.Data.VanishDuration;
    }

    private void Appear()
    {
        Place(_destination);
        PlayTeleportEffect();
        _boss.SetVisible(true);

        if (_isStopRequested)
        {
            _state = State.Stopped;
            return;
        }

        _monsterRegistry.Register(_boss);
        StartWaiting();
    }

    private void StartWaiting()
    {
        BossData data = _boss.Data;

        _state = State.Waiting;
        _stateEndTime = Time.time + Random.Range(data.MinWaitDuration, data.MaxWaitDuration);
    }

    private void Place(Vector3 position)
    {
        // 마법사는 절벽 위에 있으므로 높이 차이를 빼고 바라본다.
        Vector3 direction = _player.transform.position - position;
        direction.y = 0f;

        transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
    }

    private void PlayTeleportEffect()
    {
        GameObject effect = Instantiate(_teleportEffectPrefab, transform.position, Quaternion.identity);
        Destroy(effect, _teleportEffectLifetime);
    }
}
