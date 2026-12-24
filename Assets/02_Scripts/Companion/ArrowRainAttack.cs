using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 궁수의 공격. 화살비를 내릴 곳을 고르고 그쪽으로 몸을 돌려 쏜다.
/// </summary>
public class ArrowRainAttack : MonoBehaviour, ICompanionAttack
{
    [SerializeField] private MonsterSpawner _monsterSpawner;
    [SerializeField] private MonsterRegistry _monsterRegistry;
    [SerializeField] private ArrowRain _arrowRainPrefab;

    [Tooltip("표적 쪽으로 돌릴 궁수의 모습.")]
    [SerializeField] private Transform _model;
    [Tooltip("화살이 떠나는 자리. 모습과 함께 돌도록 그 자식으로 둔다.")]
    [SerializeField] private Transform _launchPoint;

    // 주기가 비행 시간보다 짧아지면 둘 이상 떠 있을 수 있다.
    private readonly List<ArrowRain> _flyingRains = new();

    public bool TryAttack(in CompanionAttackData data)
    {
        float radius = data.Range;
        bool hasTarget = CompanionTargeting.TryPick(
            _monsterSpawner.CurrentClusters,
            _monsterRegistry.Monsters,
            (monster, center) => MonsterRegistry.IsInCircle(monster, center, radius),
            out Vector3 target);

        if (!hasTarget)
            return false;

        // 절벽 아래를 보며 몸이 기울지 않도록 높이 차이는 뺀다.
        Vector3 direction = target - _model.position;
        direction.y = 0f;
        _model.rotation = Quaternion.LookRotation(direction);

        ArrowRain rain = Instantiate(_arrowRainPrefab);
        rain.Launch(data, _launchPoint.position, target, _monsterRegistry);
        SoundManager.Instance.Play(SfxType.ArrowFire);

        RemoveLandedRains();
        _flyingRains.Add(rain);
        return true;
    }

    public void Cancel()
    {
        RemoveLandedRains();

        foreach (ArrowRain rain in _flyingRains)
        {
            rain.Cancel();
        }

        _flyingRains.Clear();
    }

    // 떨어진 화살비는 잠시 꽂혀 있다가 스스로 파괴되므로 더 기억하지 않는다.
    private void RemoveLandedRains()
    {
        _flyingRains.RemoveAll(rain => rain == null || rain.HasLanded);
    }
}
