using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// 가장 많이 맞는 자리를 고른다. 무엇이 맞는지는 공격마다 다르므로 판정식을 받는다.
/// </summary>
public static class CompanionTargeting
{
    /// <summary>
    /// 군집의 가운데 중에서 고른다. 거기서 아무도 맞지 않거나 군집이 없으면 살아 있는 적의 위치 중에서 고른다.
    /// 적이 없으면 false를 돌려준다.
    /// </summary>
    public static bool TryPick(
        IReadOnlyList<MonsterCluster> clusters,
        IReadOnlyList<IDamageable> monsters,
        Func<IDamageable, Vector3, bool> isHit,
        out Vector3 target)
    {
        target = default;

        // 적을 기다리는 동안 매 프레임 불리므로 먼저 거른다.
        if (monsters.Count == 0)
            return false;

        var candidates = new List<Vector3>();
        foreach (MonsterCluster cluster in clusters)
        {
            candidates.Add(cluster.transform.position);
        }

        if (TryPickMostHits(candidates, monsters, isHit, out target))
            return true;

        candidates.Clear();
        foreach (IDamageable monster in monsters)
        {
            candidates.Add(monster.Position);
        }

        return TryPickMostHits(candidates, monsters, isHit, out target);
    }

    private static bool TryPickMostHits(
        List<Vector3> candidates,
        IReadOnlyList<IDamageable> monsters,
        Func<IDamageable, Vector3, bool> isHit,
        out Vector3 target)
    {
        target = default;
        int bestCount = 0;
        int tieCount = 0;

        foreach (Vector3 candidate in candidates)
        {
            int count = 0;
            foreach (IDamageable monster in monsters)
            {
                if (isHit(monster, candidate))
                {
                    count++;
                }
            }

            if (count == 0 || count < bestCount)
                continue;

            if (count > bestCount)
            {
                bestCount = count;
                tieCount = 0;
            }

            // n번째로 나온 같은 수를 1/n 확률로 고르면 모두 같은 확률로 뽑힌다.
            tieCount++;
            if (Random.Range(0, tieCount) == 0)
            {
                target = candidate;
            }
        }

        return bestCount > 0;
    }
}
