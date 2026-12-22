using System;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// 명단의 사망 알림마다 죽은 자리에서 경험치 알갱이를 하나 날려 보낸다.
/// 연출만 맡는다. 경험치는 PlayerExperience가 처치 즉시 더한다.
/// </summary>
public class ExperienceOrbSpawner : MonoBehaviour
{
    [SerializeField] private MonsterRegistry _monsterRegistry;
    [SerializeField] private ExperienceOrb _prefab;
    [SerializeField] private ParticleSystem _arrivalEffect;
    [SerializeField] private Transform _target;
    [SerializeField] private Transform _cameraTransform;
    [SerializeField] private float _startHeight = 1f;
    [SerializeField] private float _targetHeight = 1.2f;
    [SerializeField, Min(1)] private int _defaultCapacity = 32;
    [SerializeField, Min(1)] private int _maxSize = 200;

    private ObjectPool<ExperienceOrb> _pool;
    private Action<ExperienceOrb> _release;
    private Action _playArrivalEffect;

    private Vector3 TargetPosition => _target.position + Vector3.up * _targetHeight;

    private void Awake()
    {
        _pool = new ObjectPool<ExperienceOrb>(
            () => Instantiate(_prefab, transform),
            orb => orb.gameObject.SetActive(true),
            orb => orb.gameObject.SetActive(false),
            orb => Destroy(orb.gameObject),
            false,
            _defaultCapacity,
            _maxSize);
        _release = orb => _pool.Release(orb);
        _playArrivalEffect = PlayArrivalEffect;
    }

    private void OnEnable()
    {
        _monsterRegistry.MonsterDied += HandleMonsterDied;
    }

    private void OnDisable()
    {
        _monsterRegistry.MonsterDied -= HandleMonsterDied;
    }

    private void HandleMonsterDied(Monster monster)
    {
        Vector3 start = monster.transform.position + Vector3.up * _startHeight;
        _pool.Get().Play(
            start,
            TargetPosition,
            _cameraTransform,
            _playArrivalEffect,
            _release);
    }

    private void PlayArrivalEffect()
    {
        // 여러 개가 연달아 도착해도 고리가 겹쳐 하얗게 뭉치지 않도록 한 번에 하나만 재생한다.
        if (_arrivalEffect.isPlaying)
            return;

        _arrivalEffect.transform.position = TargetPosition;
        _arrivalEffect.Play();
    }
}
