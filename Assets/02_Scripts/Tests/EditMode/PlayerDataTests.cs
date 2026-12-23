using System;
using NUnit.Framework;

/// <summary>
/// 셋을 함께 불러오고 저장하는 규칙과, 저장하지 않은 변화를 기억하는지 확인한다.
/// </summary>
public class PlayerDataTests
{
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
        Assert.That(data.HasUnsavedChanges, Is.False);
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

        Assert.That(data.Save(), Is.False);
        Assert.That(_fakes.Store.CommitCount, Is.EqualTo(0));
    }

    [Test]
    public void Gain_IsRememberedUntilSaved()
    {
        PlayerData data = _fakes.CreateLoaded();

        data.Wallet.Gain(new Experience(1d));
        Assert.That(data.HasUnsavedChanges, Is.True);
        Assert.That(data.Save(), Is.True);
        Assert.That(data.HasUnsavedChanges, Is.False);

        data.Wallet.GainJam(1d);
        Assert.That(data.HasUnsavedChanges, Is.True);
        Assert.That(_fakes.Store.CommitCount, Is.EqualTo(1));
    }

    [Test]
    public void Save_CommitFails_KeepsUnsavedChanges()
    {
        PlayerData data = _fakes.CreateLoaded();
        data.Wallet.Gain(new Experience(1d));
        _fakes.Store.CanCommit = false;

        Assert.That(data.Save(), Is.False);
        Assert.That(data.HasUnsavedChanges, Is.True);
    }
}
