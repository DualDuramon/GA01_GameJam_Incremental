using System;
using UnityEngine;
using UnityEngine.Pool;
using Random = UnityEngine.Random;

/// <summary>
/// 명단의 사망 알림마다 죽은 자리에서 드랍 구성대로 경험치 구슬을 날리고, 도착하거나 중단될 때 지급한다.
/// </summary>
public class ExperienceOrbSpawner : MonoBehaviour
{
    [SerializeField] private MonsterRegistry _monsterRegistry;
    [SerializeField] private PlayerExperience _playerExperience;
    [SerializeField] private ExperienceOrbData _data;
    [SerializeField] private ParticleSystem _arrivalEffect;
    [SerializeField] private Transform _target;
    [SerializeField] private Transform _cameraTransform;
    [SerializeField] private float _startHeight = 1f;
    [SerializeField] private float _targetHeight = 1.2f;

    [Tooltip("출발점을 흩뜨리는 반경. 바닥 평면에서 고른다.")]
    [SerializeField, Min(0f)] private float _startScatterRadius = 0.5f;

    [Header("풀 - 최대치는 보관 개수이며, 동시에 날아가는 수를 제한하지 않는다.")]
    [SerializeField, Min(1)] private int _smallPoolCapacity = 32;
    [SerializeField, Min(1)] private int _smallPoolMaxSize = 200;
    [SerializeField, Min(1)] private int _mediumAndLargePoolCapacity = 8;
    [SerializeField, Min(1)] private int _mediumAndLargePoolMaxSize = 50;

    private OrbKind _small;
    private OrbKind _medium;
    private OrbKind _large;

    private Vector3 TargetPosition => _target.position + Vector3.up * _targetHeight;

    private void Awake()
    {
        _small = CreateKind(_data.Small, _smallPoolCapacity, _smallPoolMaxSize);
        _medium = CreateKind(_data.Medium, _mediumAndLargePoolCapacity, _mediumAndLargePoolMaxSize);
        _large = CreateKind(_data.Large, _mediumAndLargePoolCapacity, _mediumAndLargePoolMaxSize);
    }

    private void OnEnable()
    {
        _monsterRegistry.MonsterDied += HandleMonsterDied;
    }

    private void OnDisable()
    {
        _monsterRegistry.MonsterDied -= HandleMonsterDied;
    }

    private OrbKind CreateKind(ExperienceOrbData.OrbDefinition definition, int capacity, int maxSize)
    {
        if (definition.Value < 0d)
        {
            Debug.LogWarning($"{_data.name}: 구슬 값 {definition.Value}은 음수라서 0으로 쓴다.", _data);
        }

        var value = new Experience(Math.Max(0d, definition.Value));
        var pool = new ObjectPool<ExperienceOrb>(
            () => Instantiate(definition.Prefab, transform),
            orb => orb.gameObject.SetActive(true),
            orb => orb.gameObject.SetActive(false),
            orb => Destroy(orb.gameObject),
            false,
            capacity,
            maxSize);

        // 구슬마다 람다를 새로 만들지 않도록 종류마다 한 번만 만든다.
        return new OrbKind(
            pool,
            orb =>
            {
                _playerExperience.Gain(value);
                PlayArrivalEffect();
                pool.Release(orb);
            },
            orb => HandleInterrupted(orb, value));
    }

    private void HandleMonsterDied(Monster monster)
    {
        Vector3 center = monster.transform.position + Vector3.up * _startHeight;

        Launch(_small, monster.Data.SmallOrbCount, center);
        Launch(_medium, monster.Data.MediumOrbCount, center);
        Launch(_large, monster.Data.LargeOrbCount, center);
    }

    private void Launch(OrbKind kind, int count, Vector3 center)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 offset = Random.insideUnitCircle * _startScatterRadius;

            kind.Pool.Get().Play(
                center + new Vector3(offset.x, 0f, offset.y),
                TargetPosition,
                _cameraTransform,
                kind.OnArrived,
                kind.OnInterrupted);
        }
    }

    private void HandleInterrupted(ExperienceOrb orb, Experience value)
    {
        // 씬이나 앱이 끝날 때는 이미 파괴되었을 수 있다.
        if (_playerExperience != null)
        {
            _playerExperience.Gain(value);
        }

        // 꺼지는 도중에는 SetActive를 부를 수 없어 풀에 돌려보내지 못한다.
        // 그대로 두면 스포너를 다시 켤 때 멈춘 채 다시 보이므로 파괴한다.
        Destroy(orb.gameObject);
    }

    private void PlayArrivalEffect()
    {
        // 여러 개가 연달아 도착해도 고리가 겹쳐 하얗게 뭉치지 않도록 한 번에 하나만 재생한다.
        if (_arrivalEffect.isPlaying)
            return;

        _arrivalEffect.transform.position = TargetPosition;
        _arrivalEffect.Play();
    }

    /// <summary>
    /// 구슬 한 종류의 풀과 콜백. 콜백이 그 종류의 값을 알고 있다.
    /// </summary>
    private sealed class OrbKind
    {
        public readonly ObjectPool<ExperienceOrb> Pool;
        public readonly Action<ExperienceOrb> OnArrived;
        public readonly Action<ExperienceOrb> OnInterrupted;

        public OrbKind(
            ObjectPool<ExperienceOrb> pool,
            Action<ExperienceOrb> onArrived,
            Action<ExperienceOrb> onInterrupted)
        {
            Pool = pool;
            OnArrived = onArrived;
            OnInterrupted = onInterrupted;
        }
    }
}
