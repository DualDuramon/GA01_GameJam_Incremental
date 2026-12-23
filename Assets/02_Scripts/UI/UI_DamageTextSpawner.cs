using System;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// 몬스터 명단과 마법사의 피격 알림마다 맞은 쪽의 머리 위에 데미지 숫자를 띄운다.
/// 숫자는 몬스터와 분리해 두므로, 마지막 일격으로 몬스터가 사라져도 끝까지 보인다.
/// </summary>
public class UI_DamageTextSpawner : MonoBehaviour
{
    [SerializeField] private MonsterRegistry _monsterRegistry;
    [SerializeField] private PlayerHealth _playerHealth;
    [SerializeField] private UI_DamageText _prefab;
    [SerializeField] private Transform _cameraTransform;
    [SerializeField, Min(1)] private int _defaultCapacity = 32;
    [SerializeField, Min(1)] private int _maxSize = 200;

    private ObjectPool<UI_DamageText> _pool;
    private Action<UI_DamageText> _release;

    private void Awake()
    {
        _pool = new ObjectPool<UI_DamageText>(
            () => Instantiate(_prefab, transform),
            text => text.gameObject.SetActive(true),
            text => text.gameObject.SetActive(false),
            text => Destroy(text.gameObject),
            false,
            _defaultCapacity,
            _maxSize);
        _release = text => _pool.Release(text);
    }

    private void OnEnable()
    {
        _monsterRegistry.MonsterDamaged += HandleMonsterDamaged;
        _playerHealth.Damaged += HandlePlayerDamaged;
    }

    private void OnDisable()
    {
        _monsterRegistry.MonsterDamaged -= HandleMonsterDamaged;
        _playerHealth.Damaged -= HandlePlayerDamaged;
    }

    private void HandleMonsterDamaged(IDamageable monster, double damage)
    {
        Spawn(damage, monster.DamageTextPosition);
    }

    private void HandlePlayerDamaged(double damage)
    {
        Spawn(damage, _playerHealth.DamageTextPosition);
    }

    private void Spawn(double damage, Vector3 position)
    {
        _pool.Get().Play(damage, position, _cameraTransform.rotation, _release);
    }
}
