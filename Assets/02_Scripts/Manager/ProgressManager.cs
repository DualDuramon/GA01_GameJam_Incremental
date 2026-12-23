using System;
using UnityEngine;

/// <summary>
/// 성장 단계와 회복 상태의 진입점. 보스전의 시작과 승패를 받아 현재 시각과 함께 넘긴다. 게임 씬과 함께 만들어지고 사라진다.
/// </summary>
[DefaultExecutionOrder(-100)]
public class ProgressManager : MonoBehaviour
{
    private BossBattleUseCase _bossBattleUseCase;

    public static ProgressManager Instance { get; private set; }

    public PlayerProgress Progress => PlayerDataManager.Instance.Data.Progress;

    private void Awake()
    {
        Instance = this;
        _bossBattleUseCase = new BossBattleUseCase(PlayerDataManager.Instance.Data);
    }

    public void BeginBossBattle()
    {
        _bossBattleUseCase.Begin();
    }

    /// <summary>
    /// 경험치는 획득 배율을 곱한, 앞으로 구슬로 받을 합계다.
    /// </summary>
    public void WinBossBattle(Experience experience, double jam)
    {
        _bossBattleUseCase.Win(experience, jam);
    }

    public void LoseBossBattle(TimeSpan recoveryDuration)
    {
        _bossBattleUseCase.Lose(PlayerDataManager.Instance.UtcNow, recoveryDuration);
    }
}
