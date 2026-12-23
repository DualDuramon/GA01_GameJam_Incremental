using System.Collections.Generic;
using NUnit.Framework;

/// <summary>
/// 해금 성공과 실패에서 Jam, 레벨, 저장 요청이 규칙대로 바뀌는지 확인한다.
/// </summary>
public class UnlockCompanionUseCaseTests
{
    private UpgradeLevels _levels;
    private Wallet _wallet;
    private List<double> _notifiedJam;
    private PlayerDataFakes _fakes;
    private PlayerData _data;
    private UnlockCompanionUseCase _useCase;

    [SetUp]
    public void SetUp()
    {
        _fakes = new PlayerDataFakes();
        _data = _fakes.CreateSaved();
        _levels = _data.Levels;
        _wallet = _data.Wallet;
        _useCase = new UnlockCompanionUseCase(_data.Spec, _data);
        _notifiedJam = new List<double>();
    }

    [Test]
    public void Companions_StartLocked()
    {
        Assert.That(_levels.GetLevel(UpgradeType.Archer), Is.EqualTo(0));
        Assert.That(_levels.GetLevel(UpgradeType.Warrior), Is.EqualTo(0));
    }

    [TestCase(UpgradeType.Archer, UpgradeType.Warrior, 5d)]
    [TestCase(UpgradeType.Warrior, UpgradeType.Archer, 10d)]
    public void Execute_ExactJam_UnlocksOnlyThatCompanion(UpgradeType type, UpgradeType other, double cost)
    {
        GainJam(cost);

        Assert.That(_useCase.Execute(type), Is.True);
        Assert.That(_levels.GetLevel(type), Is.EqualTo(1));
        Assert.That(_levels.GetLevel(other), Is.EqualTo(0));
        Assert.That(_wallet.Jam, Is.EqualTo(0d));
        Assert.That(_notifiedJam, Is.EqualTo(new[] { 0d }));
        Assert.That(_fakes.GetRequestedTiming(_data), Is.EqualTo(SaveTiming.Batched));
    }

    [TestCase(UpgradeType.Archer, 0d)]
    [TestCase(UpgradeType.Archer, 4.9)]
    [TestCase(UpgradeType.Warrior, 9d)]
    public void Execute_NotEnoughJam_ChangesNothing(UpgradeType type, double held)
    {
        GainJam(held);

        Assert.That(_useCase.Execute(type), Is.False);
        AssertUnchanged(type, 0, held);
    }

    [Test]
    public void Execute_Twice_SpendsOnlyOnce()
    {
        GainJam(20d);
        Assert.That(_useCase.Execute(UpgradeType.Archer), Is.True);
        _fakes.Save(_data);
        _notifiedJam.Clear();

        Assert.That(_useCase.Execute(UpgradeType.Archer), Is.False);
        AssertUnchanged(UpgradeType.Archer, 1, 15d);
    }

    [TestCase(UpgradeType.MagicStage)]
    [TestCase(UpgradeType.Damage)]
    [TestCase(UpgradeType.SpellBook)]
    public void Execute_NotCompanion_ChangesNothing(UpgradeType type)
    {
        GainJam(100d);

        Assert.That(_useCase.Execute(type), Is.False);
        AssertUnchanged(type, 1, 100d);
    }

    private void GainJam(double amount)
    {
        _wallet.GainJam(amount);
        _wallet.JamChanged += jam => _notifiedJam.Add(jam);
    }

    private void AssertUnchanged(UpgradeType type, int level, double jam)
    {
        Assert.That(_levels.GetLevel(type), Is.EqualTo(level));
        Assert.That(_wallet.Jam, Is.EqualTo(jam));
        Assert.That(_notifiedJam, Is.Empty);
        Assert.That(_fakes.GetRequestedTiming(_data), Is.Null);
    }
}
