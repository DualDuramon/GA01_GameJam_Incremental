using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 살아 있는 몬스터 명단. 해골과 보스를 함께 다룬다. 원형 범위 피해를 적용하고, 피격과 사망, 마릿수 변화를 바깥에 알린다.
/// 누가 공격했는지, 경험치나 UI는 모른다.
/// </summary>
public class MonsterRegistry : MonoBehaviour
{
    private readonly List<IDamageable> _monsters = new();

    public event Action<IDamageable, double> MonsterDamaged;
    public event Action<IDamageable> MonsterDied;
    public event Action<int> AliveCountChanged;

    public int AliveCount => _monsters.Count;

    private void Awake()
    {
        // 씬에 놓인 몬스터는 시작할 때 등록한다. 나중에 생성하는 몬스터는 생성한 쪽이 등록한다.
        foreach (Monster monster in FindObjectsByType<Monster>(FindObjectsSortMode.None))
        {
            Register(monster);
        }
    }

    public void Register(IDamageable monster)
    {
        if (_monsters.Contains(monster))
            return;

        _monsters.Add(monster);
        AliveCountChanged?.Invoke(AliveCount);
    }

    /// <summary>
    /// 살아 있지만 맞지 않게 할 때 뺀다. 사망으로 알리지 않는다.
    /// </summary>
    public void Unregister(IDamageable monster)
    {
        if (!_monsters.Remove(monster))
            return;

        AliveCountChanged?.Invoke(AliveCount);
    }

    /// <summary>
    /// 필드를 떠날 때 모두 뺀다. 사망으로 알리지 않는다.
    /// </summary>
    public void Clear()
    {
        _monsters.Clear();
        AliveCountChanged?.Invoke(AliveCount);
    }

    /// <summary>
    /// 바닥 평면 거리로 판정한다. 몸통 둘레가 원에 조금이라도 닿으면 명중이다.
    /// </summary>
    public void ApplyCircleDamage(Vector3 center, float radius, double damage)
    {
        // 판정 도중 죽은 몬스터를 명단에서 빼므로 뒤에서부터 돈다.
        for (int i = _monsters.Count - 1; i >= 0; i--)
        {
            IDamageable monster = _monsters[i];

            Vector3 position = monster.Position;
            float dx = position.x - center.x;
            float dz = position.z - center.z;
            float hitDistance = radius + monster.BodyRadius;

            if (dx * dx + dz * dz > hitDistance * hitDistance)
                continue;

            bool isKilled = monster.TakeDamage(damage);
            MonsterDamaged?.Invoke(monster, damage);

            if (isKilled)
            {
                _monsters.RemoveAt(i);
                MonsterDied?.Invoke(monster);
                AliveCountChanged?.Invoke(AliveCount);
            }
        }
    }
}
