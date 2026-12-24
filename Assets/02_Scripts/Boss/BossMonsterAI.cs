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
        Casting,
        Vanished,
    }

    private const float CastFadeDuration = 0.05f;

    private static readonly int CastState = Animator.StringToHash("Ranged_Magic_Shoot");

    [SerializeField] private BossMonster _boss;

    [Tooltip("구체가 나오는 곳. 지팡이 끝이다.")]
    [SerializeField] private Transform _muzzle;
    [SerializeField] private BossProjectile _projectilePrefab;

    [Header("시전 동작")]
    [SerializeField] private Animator _animator;

    [Tooltip("시전 동작을 시작한 뒤 구체가 나올 때까지의 시간(초). 지팡이를 높이 든 순간에 맞춘다. 더 늦추면 지팡이가 낮아져 구체가 절벽을 뚫는다.")]
    [SerializeField, Min(0f)] private float _castDelay = 0.2f;

    [Header("시전 이펙트")]
    [Tooltip("구체가 나오는 순간 지팡이 끝에서 번쩍인다.")]
    [SerializeField] private GameObject _castEffectPrefab;
    [SerializeField, Min(0f)] private float _castEffectLifetime = 1f;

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

        switch (_state)
        {
            case State.Waiting:
                ChooseAction();
                break;
            case State.Casting:
                LaunchProjectile();
                break;
            case State.Vanished:
                Appear();
                break;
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
    /// 날아가던 구체를 없애고 멈춘다. 시전 중이면 구체를 쏘지 않고, 사라져 있던 중이면 나타난 뒤 멈춘다.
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
            StartCasting();
        }
    }

    private void StartCasting()
    {
        _consecutiveTeleports = 0;
        _animator.CrossFadeInFixedTime(CastState, CastFadeDuration, 0, 0f);

        _state = State.Casting;
        _stateEndTime = Time.time + _castDelay;
    }

    private void LaunchProjectile()
    {
        BossData data = _boss.Data;

        BossProjectile projectile = Instantiate(_projectilePrefab, _muzzle.position, Quaternion.identity);
        projectile.Launch(_player, data.AttackDamage, data.ProjectileDuration);

        // 지팡이에 붙이면 모델의 크기를 물려받고, 순간이동할 때 함께 꺼진다.
        Destroy(Instantiate(_castEffectPrefab, _muzzle.position, Quaternion.identity), _castEffectLifetime);
        SoundManager.Instance.Play(SfxType.BossMonsterAttack);

        _projectiles.RemoveAll(flying => flying == null);
        _projectiles.Add(projectile);

        // 구체가 닿을 때까지 기다리지 않는다. 시전 시간만큼 공격 주기가 늘지 않도록 대기에서 뺀다.
        StartWaiting();
        _stateEndTime -= _castDelay;
    }

    private void Vanish()
    {
        _consecutiveTeleports++;

        // 피해만 무시하면 맞지 않았는데 데미지 숫자가 뜨므로 명단에서 뺀다.
        _monsterRegistry.Unregister(_boss);
        PlayTeleportEffect();

        // 다시 나타날 때까지 이어질 만큼 길어서 한 번만 낸다.
        SoundManager.Instance.Play(SfxType.BossMonsterTeleport);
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
