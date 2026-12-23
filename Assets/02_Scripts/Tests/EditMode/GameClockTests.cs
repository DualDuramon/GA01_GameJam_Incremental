using System;
using NUnit.Framework;

/// <summary>
/// 서버 시각에 흐른 시간만 더하고, 다시 맞추면 새 시각부터 세는지 확인한다.
/// </summary>
public class GameClockTests
{
    private static readonly DateTime ServerTime = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private double _elapsed;
    private GameClock _clock;

    [SetUp]
    public void SetUp()
    {
        _elapsed = 100d;
        _clock = new GameClock(() => _elapsed);
        _clock.Sync(ServerTime);
    }

    [Test]
    public void UtcNow_AddsOnlyTimeSinceSync()
    {
        Assert.That(_clock.UtcNow, Is.EqualTo(ServerTime));

        _elapsed += 45d;

        Assert.That(_clock.UtcNow, Is.EqualTo(ServerTime.AddSeconds(45d)));
        Assert.That(_clock.UtcNow.Kind, Is.EqualTo(DateTimeKind.Utc));
    }

    [Test]
    public void Sync_Again_CountsFromNewTime()
    {
        _elapsed += 45d;
        _clock.Sync(ServerTime.AddSeconds(50d));
        _elapsed += 10d;

        Assert.That(_clock.UtcNow, Is.EqualTo(ServerTime.AddSeconds(60d)));
    }
}
