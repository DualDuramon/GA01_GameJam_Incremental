using System;

/// <summary>
/// 게임을 시작할 때 싸우다 꺼진 보스전과 너무 긴 회복을 정리한다. 데이터는 이미 불러온 뒤여야 한다.
/// </summary>
public class StartGameUseCase
{
    private readonly PlayerData _playerData;

    public StartGameUseCase(PlayerData playerData)
    {
        _playerData = playerData;
    }

    public void Execute(DateTime utcNow, TimeSpan recoveryDuration)
    {
        PlayerProgress progress = _playerData.Progress;

        // 시계를 뒤로 돌리면 남은 회복이 규칙보다 길어진다.
        bool isRecoveryTooLong = progress.GetRecoveryRemaining(utcNow) > recoveryDuration;

        if (!progress.IsInBossBattle && !isRecoveryTooLong)
            return;

        progress.SetInBossBattle(false);
        progress.StartRecovery(utcNow, recoveryDuration);

        // 바로 저장하지 않으면 다시 들어올 때마다 회복을 처음부터 센다.
        _playerData.RequestSave(SaveTiming.Immediate);
    }
}
