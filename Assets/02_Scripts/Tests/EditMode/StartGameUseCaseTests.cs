using System;
using NUnit.Framework;

/// <summary>
/// 다시 시작할 때 싸우다 꺼진 보스전과 너무 긴 회복이 정리되고 바로 저장을 요청하는지 확인한다.
/// </summary>
public class StartGameUseCaseTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan Duration = TimeSpan.FromSeconds(60);

    private PlayerDataFakes _fakes;
    private SaveTiming? _requestedTiming;

    [SetUp]
    public void SetUp()
    {
        _fakes = new PlayerDataFakes();
    }

    [Test]
    public void Execute_InterruptedBattle_StartsRecoveryAndSaves()
    {
        _fakes.Progress.IsInBossBattle = true;

        PlayerData data = Start(Now);

        Assert.That(data.Progress.IsInBossBattle, Is.False);
        Assert.That(data.Progress.GetRecoveryRemaining(Now), Is.EqualTo(Duration));
        Assert.That(_fakes.Progress.IsInBossBattle, Is.False);
        Assert.That(_fakes.Progress.RecoveryEndUtc, Is.EqualTo(Now + Duration));
        Assert.That(_requestedTiming, Is.EqualTo(SaveTiming.Immediate));
    }

    [Test]
    public void Execute_AgainDuringRecovery_KeepsCountingDown()
    {
        _fakes.Progress.IsInBossBattle = true;
        Start(Now);

        PlayerData data = Start(Now.AddSeconds(20));
        Assert.That(_requestedTiming, Is.Null);

        Assert.That(
            data.Progress.GetRecoveryRemaining(Now.AddSeconds(20)),
            Is.EqualTo(TimeSpan.FromSeconds(40)));
    }

    [Test]
    public void Execute_TooLongRecovery_IsShortenedAndSaved()
    {
        _fakes.Progress.RecoveryEndUtc = Now.AddDays(1);

        PlayerData data = Start(Now);

        Assert.That(data.Progress.GetRecoveryRemaining(Now), Is.EqualTo(Duration));
        Assert.That(_fakes.Progress.RecoveryEndUtc, Is.EqualTo(Now + Duration));
        Assert.That(_requestedTiming, Is.EqualTo(SaveTiming.Immediate));
    }

    [TestCase(-10)]
    [TestCase(0)]
    [TestCase(60)]
    public void Execute_NormalRecovery_IsKeptWithoutSaving(int remainingSeconds)
    {
        _fakes.Progress.RecoveryEndUtc = Now.AddSeconds(remainingSeconds);

        PlayerData data = Start(Now);

        Assert.That(
            data.Progress.GetRecoveryRemaining(Now),
            Is.EqualTo(TimeSpan.FromSeconds(Math.Max(0, remainingSeconds))));
        Assert.That(_requestedTiming, Is.Null);
    }

    [Test]
    public void Execute_NoSavedData_StartsWithoutRecovery()
    {
        _fakes.Currency.CanLoad = false;
        _fakes.Upgrade.CanLoad = false;
        _fakes.Progress.CanLoad = false;

        PlayerData data = Start(Now);

        Assert.That(data.Progress.Stage, Is.EqualTo(1));
        Assert.That(data.Progress.GetRecoveryRemaining(Now), Is.EqualTo(TimeSpan.Zero));
    }

    private PlayerData Start(DateTime utcNow)
    {
        PlayerData data = _fakes.CreateSaved();
        new StartGameUseCase(data).Execute(utcNow, Duration);
        _requestedTiming = _fakes.GetRequestedTiming(data);

        if (_requestedTiming != null)
        {
            _fakes.Save(data);
        }

        return data;
    }
}
