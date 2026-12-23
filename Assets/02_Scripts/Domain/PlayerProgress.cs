using System;

/// <summary>
/// 성장 단계, 회복, 보스전 중 표시의 원본. 현재 시각은 밖에서 받으므로 시계를 모른다.
/// </summary>
public class PlayerProgress
{
    public int Stage { get; private set; } = 1;

    /// <summary>
    /// 회복한 적이 없으면 DateTime.MinValue다.
    /// </summary>
    public DateTime RecoveryEndUtc { get; private set; } = DateTime.MinValue;

    /// <summary>
    /// 보스와 싸우는 중이다. 켜진 채 저장되어 있으면 싸우다가 게임이 꺼진 것이다.
    /// </summary>
    public bool IsInBossBattle { get; private set; }

    public PlayerProgress()
    {
    }

    /// <summary>
    /// 저장된 값으로 시작한다.
    /// </summary>
    public PlayerProgress(int stage, DateTime recoveryEndUtc, bool isInBossBattle)
    {
        if (stage < 1)
            throw new ArgumentOutOfRangeException(nameof(stage), stage, "성장 단계는 1 이상이어야 한다.");

        Stage = stage;
        RecoveryEndUtc = recoveryEndUtc;
        IsInBossBattle = isInBossBattle;
    }

    public void AdvanceStage()
    {
        Stage++;
    }

    public void SetInBossBattle(bool isInBossBattle)
    {
        IsInBossBattle = isInBossBattle;
    }

    public void StartRecovery(DateTime utcNow, TimeSpan duration)
    {
        RecoveryEndUtc = utcNow + duration;
    }

    /// <summary>
    /// 남은 회복 시간. 끝났거나 회복 중이 아니면 0이다.
    /// </summary>
    public TimeSpan GetRecoveryRemaining(DateTime utcNow)
    {
        TimeSpan remaining = RecoveryEndUtc - utcNow;
        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }
}
