using System;

/// <summary>
/// 성장 단계와 회복의 원본. 현재 시각은 밖에서 받으므로 시계를 모른다.
/// </summary>
public class PlayerProgress
{
    private DateTime _recoveryEndUtc = DateTime.MinValue;

    public int Stage { get; private set; } = 1;

    public void AdvanceStage()
    {
        Stage++;
    }

    public void StartRecovery(DateTime utcNow, TimeSpan duration)
    {
        _recoveryEndUtc = utcNow + duration;
    }

    /// <summary>
    /// 남은 회복 시간. 끝났거나 회복 중이 아니면 0이다.
    /// </summary>
    public TimeSpan GetRecoveryRemaining(DateTime utcNow)
    {
        TimeSpan remaining = _recoveryEndUtc - utcNow;
        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }
}
