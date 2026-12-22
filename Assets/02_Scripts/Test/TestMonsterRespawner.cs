using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

/// <summary>
/// 테스트용. 죽은 몬스터를 일정 시간 뒤 같은 자리에 되살려 명단에 다시 등록한다.
/// 다른 스크립트는 이 스크립트를 참조하지 않는다. 씬에서 빼고 파일을 지우면 제거가 끝난다.
/// </summary>
public class TestMonsterRespawner : MonoBehaviour
{
    [SerializeField] private MonsterRegistry _monsterRegistry;
    [SerializeField, Min(0f)] private float _respawnDelay = 3f;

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
        RespawnAsync(monster).Forget();
    }

    private async UniTaskVoid RespawnAsync(Monster monster)
    {
        // 대기는 꺼진 해골이 아니라 항상 켜져 있는 이 컴포넌트가 맡는다.
        await UniTask.Delay(TimeSpan.FromSeconds(_respawnDelay), cancellationToken: destroyCancellationToken);
        monster.gameObject.SetActive(true);
        _monsterRegistry.Register(monster);
    }
}
