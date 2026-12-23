using System;
using NUnit.Framework;

/// <summary>
/// 성장 단계의 상승과 회복 시간의 경계를 확인한다.
/// </summary>
public class PlayerProgressTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan Duration = TimeSpan.FromSeconds(60);

    private PlayerProgress _progress;

    [SetUp]
    public void SetUp()
    {
        _progress = new PlayerProgress();
    }

    [Test]
    public void StartsAtStageOne_WithoutRecovery()
    {
        Assert.That(_progress.Stage, Is.EqualTo(1));
        Assert.That(_progress.GetRecoveryRemaining(Now), Is.EqualTo(TimeSpan.Zero));
    }

    [Test]
    public void AdvanceStage_IncreasesByOne()
    {
        _progress.AdvanceStage();
        _progress.AdvanceStage();

        Assert.That(_progress.Stage, Is.EqualTo(3));
    }

    [Test]
    public void Recovery_CountsDownFromStart()
    {
        _progress.StartRecovery(Now, Duration);

        Assert.That(_progress.GetRecoveryRemaining(Now), Is.EqualTo(Duration));
        Assert.That(
            _progress.GetRecoveryRemaining(Now.AddSeconds(59)),
            Is.EqualTo(TimeSpan.FromSeconds(1)));
    }

    [Test]
    public void Recovery_EndsExactlyAtDuration()
    {
        _progress.StartRecovery(Now, Duration);

        Assert.That(
            _progress.GetRecoveryRemaining(Now + Duration - TimeSpan.FromTicks(1)),
            Is.EqualTo(TimeSpan.FromTicks(1)));
        Assert.That(_progress.GetRecoveryRemaining(Now + Duration), Is.EqualTo(TimeSpan.Zero));
        Assert.That(_progress.GetRecoveryRemaining(Now.AddHours(1)), Is.EqualTo(TimeSpan.Zero));
    }

    [Test]
    public void StartRecovery_Again_RestartsFromNewTime()
    {
        _progress.StartRecovery(Now, Duration);
        _progress.StartRecovery(Now.AddSeconds(100), Duration);

        Assert.That(_progress.GetRecoveryRemaining(Now.AddSeconds(100)), Is.EqualTo(Duration));
    }
}
