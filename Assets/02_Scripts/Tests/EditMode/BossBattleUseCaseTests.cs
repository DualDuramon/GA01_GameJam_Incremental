using System;
using NUnit.Framework;

/// <summary>
/// 보스전의 시작과 승패가 바로 저장을 요청하고 함께 저장되며, 날아오는 보스 경험치를 잃거나 두 번 받지 않는지 확인한다.
/// </summary>
public class BossBattleUseCaseTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan Duration = TimeSpan.FromSeconds(60);

    private PlayerDataFakes _fakes;
    private PlayerData _data;
    private BossBattleUseCase _useCase;

    [SetUp]
    public void SetUp()
    {
        _fakes = new PlayerDataFakes();
        _fakes.Currency.Experience = 10d;
        _data = _fakes.CreateSaved();
        _useCase = new BossBattleUseCase(_data);
    }

    [Test]
    public void Begin_SavesBattleFlag()
    {
        _useCase.Begin();

        AssertSavedImmediately();
        Assert.That(_fakes.Progress.IsInBossBattle, Is.True);
    }

    [Test]
    public void Win_SavesStageJamAndExperienceTogether()
    {
        BeginAndSave();
        _useCase.Win(new Experience(100d), 5d);

        AssertSavedImmediately();
        Assert.That(_fakes.Progress.IsInBossBattle, Is.False);
        Assert.That(_fakes.Progress.Stage, Is.EqualTo(2));
        Assert.That(_fakes.Currency.Jam, Is.EqualTo(5d));
        Assert.That(_fakes.Currency.Experience, Is.EqualTo(110d));

        // 화면의 보유량은 구슬이 도착할 때 오른다.
        Assert.That(_data.Wallet.Experience.Amount, Is.EqualTo(10d));
    }

    [Test]
    public void Win_SavedExperience_StaysSameWhileOrbsArrive()
    {
        _useCase.Begin();
        _useCase.Win(new Experience(100d), 5d);

        for (int i = 1; i <= 4; i++)
        {
            _data.Wallet.ReceiveOrb(new Experience(25d));
            _fakes.Save(_data);

            Assert.That(_data.Wallet.Experience.Amount, Is.EqualTo(10d + 25d * i));
            Assert.That(_fakes.Currency.Experience, Is.EqualTo(110d));
        }

        Assert.That(_data.Wallet.PendingExperience.Amount, Is.EqualTo(0d));
    }

    [Test]
    public void Win_ThenRestart_HasAllExperienceOnce()
    {
        _useCase.Begin();
        _useCase.Win(new Experience(100d), 5d);
        _fakes.Save(_data);
        _data.Wallet.ReceiveOrb(new Experience(25d));

        PlayerData restarted = _fakes.CreateLoaded();

        Assert.That(restarted.Wallet.Experience.Amount, Is.EqualTo(110d));
        Assert.That(restarted.Wallet.PendingExperience.Amount, Is.EqualTo(0d));
    }

    [Test]
    public void Lose_SavesRecoveryAndKeepsProgress()
    {
        BeginAndSave();
        _useCase.Lose(Now, Duration);

        AssertSavedImmediately();
        Assert.That(_fakes.Progress.IsInBossBattle, Is.False);
        Assert.That(_fakes.Progress.RecoveryEndUtc, Is.EqualTo(Now + Duration));
        Assert.That(_fakes.Progress.Stage, Is.EqualTo(1));
        Assert.That(_fakes.Currency.Experience, Is.EqualTo(10d));
    }
    private void BeginAndSave()
    {
        _useCase.Begin();
        _fakes.Save(_data);
    }

    private void AssertSavedImmediately()
    {
        Assert.That(_fakes.GetRequestedTiming(_data), Is.EqualTo(SaveTiming.Immediate));
        Assert.That(_fakes.Save(_data), Is.EqualTo(SaveResult.Saved));
    }
}
