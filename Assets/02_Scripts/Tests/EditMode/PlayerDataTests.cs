using System;
using NUnit.Framework;

/// <summary>
/// 셋을 함께 불러오고 저장하는 규칙과, 얻은 재화를 저장 요청 없이도 알아채는지 확인한다.
/// </summary>
public class PlayerDataTests
{
    // 어떤 저장 간격보다도 긴 시각.
    private const double Later = 10000d;

    private PlayerDataFakes _fakes;

    [SetUp]
    public void SetUp()
    {
        _fakes = new PlayerDataFakes();
        _fakes.Currency.Experience = 12.5;
        _fakes.Currency.Jam = 3d;
        _fakes.Upgrade.DamageLevel = 4;
        _fakes.Progress.Stage = 2;
    }

    [Test]
    public void Load_AllValid_RestoresSavedValues()
    {
        PlayerData data = _fakes.CreateLoaded();

        Assert.That(data.Wallet.Experience.Amount, Is.EqualTo(12.5));
        Assert.That(data.Wallet.Jam, Is.EqualTo(3d));
        Assert.That(data.Levels.Damage, Is.EqualTo(4));
        Assert.That(data.Progress.Stage, Is.EqualTo(2));
        Assert.That(data.SaveScheduler.ShouldSend(Later), Is.False);
        Assert.That(_fakes.Store.BackUpCount, Is.EqualTo(0));
    }

    [TestCase(false, true, true)]
    [TestCase(true, false, true)]
    [TestCase(true, true, false)]
    public void Load_AnyInvalid_StartsAllFromBeginning(bool currency, bool upgrade, bool progress)
    {
        _fakes.Currency.CanLoad = currency;
        _fakes.Upgrade.CanLoad = upgrade;
        _fakes.Progress.CanLoad = progress;

        PlayerData data = _fakes.CreateLoaded();

        Assert.That(data.Wallet.Experience.Amount, Is.EqualTo(0d));
        Assert.That(data.Wallet.Jam, Is.EqualTo(0d));
        Assert.That(data.Levels.Damage, Is.EqualTo(1));
        Assert.That(data.Progress.Stage, Is.EqualTo(1));
        Assert.That(_fakes.Store.BackUpCount, Is.EqualTo(1));
    }

    [Test]
    public void Load_ReadFails_ThrowsWithoutStartingFromBeginning()
    {
        _fakes.Currency.LoadException = new InvalidOperationException();
        _fakes.Upgrade.CanLoad = false;

        Assert.Throws<InvalidOperationException>(() => _fakes.CreateLoaded());
        Assert.That(_fakes.Store.BackUpCount, Is.EqualTo(0));
        Assert.That(_fakes.Store.CommitCount, Is.EqualTo(0));
    }

    [TestCase(false, true, true)]
    [TestCase(true, false, true)]
    [TestCase(true, true, false)]
    public void Save_AnyWriteFails_DoesNotCommit(bool currency, bool upgrade, bool progress)
    {
        PlayerData data = _fakes.CreateLoaded();
        _fakes.Currency.CanSave = currency;
        _fakes.Upgrade.CanSave = upgrade;
        _fakes.Progress.CanSave = progress;

        Assert.That(_fakes.Save(data), Is.EqualTo(SaveResult.Failed));
        Assert.That(_fakes.Store.CommitCount, Is.EqualTo(0));
    }

    [Test]
    public void Gain_IsRememberedUntilSaved()
    {
        PlayerData data = _fakes.CreateLoaded();

        data.Wallet.Gain(new Experience(1d));
        Assert.That(data.SaveScheduler.ShouldSend(Later), Is.True);
        Assert.That(_fakes.Save(data), Is.EqualTo(SaveResult.Saved));
        Assert.That(data.SaveScheduler.ShouldSend(Later), Is.False);

        data.Wallet.GainJam(1d);
        Assert.That(data.SaveScheduler.ShouldSend(Later), Is.True);
        Assert.That(_fakes.Store.CommitCount, Is.EqualTo(1));
    }

    [Test]
    public void Save_CommitFails_KeepsUnsavedChanges()
    {
        PlayerData data = _fakes.CreateLoaded();
        data.Wallet.Gain(new Experience(1d));
        _fakes.Store.CommitResult = SaveResult.Failed;

        Assert.That(_fakes.Save(data), Is.EqualTo(SaveResult.Failed));
        Assert.That(data.SaveScheduler.ShouldSend(Later), Is.True);
    }

    [Test]
    public void Load_FetchFails_ThrowsWithoutStartingFromBeginning()
    {
        _fakes.Store.FetchException = new InvalidOperationException();
        _fakes.Currency.CanLoad = false;

        Assert.Throws<InvalidOperationException>(() => _fakes.CreateLoaded());
        Assert.That(_fakes.Store.BackUpCount, Is.EqualTo(0));
    }
}
