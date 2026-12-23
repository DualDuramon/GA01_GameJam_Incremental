using System;

/// <summary>
/// 서버 시각에 그 뒤로 흐른 시간을 더해 지금 시각을 구한다. PC 시계를 바꿔도 달라지지 않는다.
/// </summary>
public class GameClock
{
    private readonly Func<double> _getElapsedSeconds;

    private DateTime _syncedUtc;
    private double _syncedSeconds;

    /// <param name="getElapsedSeconds">멈추거나 되돌아가지 않는 경과 시간(초).</param>
    public GameClock(Func<double> getElapsedSeconds)
    {
        _getElapsedSeconds = getElapsedSeconds;
    }

    /// <summary>
    /// 한 번은 맞춘 뒤에 읽어야 한다.
    /// </summary>
    public DateTime UtcNow => _syncedUtc.AddSeconds(_getElapsedSeconds() - _syncedSeconds);

    public void Sync(DateTime utcNow)
    {
        _syncedUtc = utcNow;
        _syncedSeconds = _getElapsedSeconds();
    }
}
