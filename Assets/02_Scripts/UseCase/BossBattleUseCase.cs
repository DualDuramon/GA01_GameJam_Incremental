using System;

/// <summary>
/// 보스전의 시작, 승리, 패배를 진행 상황에 반영하고 그때마다 바로 저장을 요청한다.
/// </summary>
public class BossBattleUseCase
{
    private readonly PlayerData _playerData;

    public BossBattleUseCase(PlayerData playerData)
    {
        _playerData = playerData;
    }

    public void Begin()
    {
        _playerData.Progress.SetInBossBattle(true);
        _playerData.RequestSave(SaveTiming.Immediate);
    }

    /// <summary>
    /// 경험치는 구슬이 도착할 때 들어오므로 받을 경험치로 적는다. 획득 배율을 곱한 합계를 받는다.
    /// </summary>
    public void Win(Experience experience, double jam)
    {
        _playerData.Progress.SetInBossBattle(false);
        _playerData.Progress.AdvanceStage();
        _playerData.Wallet.SetPendingExperience(experience);
        _playerData.Wallet.GainJam(jam);
        _playerData.RequestSave(SaveTiming.Immediate);
    }

    public void Lose(DateTime utcNow, TimeSpan recoveryDuration)
    {
        _playerData.Progress.SetInBossBattle(false);
        _playerData.Progress.StartRecovery(utcNow, recoveryDuration);
        _playerData.RequestSave(SaveTiming.Immediate);
    }
}
