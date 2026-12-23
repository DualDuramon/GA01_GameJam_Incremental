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
    private PurchaseUpgradeUseCaseTests.FakeRepository _repository;
    private UnlockCompanionUseCase _useCase;

    [SetUp]
    public void SetUp()
    {
        _levels = new UpgradeLevels();
        _wallet = new Wallet();
        _repository = new PurchaseUpgradeUseCaseTests.FakeRepository();
        _useCase = new UnlockCompanionUseCase(UpgradeSpecTests.CreateSpec(), _levels, _wallet, _repository);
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
        Assert.That(_repository.SaveCount, Is.EqualTo(1));
    }

    [TestCase(UpgradeType.Archer, 0d)]
    [TestCase(UpgradeType.Archer, 4.9)]
    [TestCase(UpgradeType.Warrior, 9d)]
    public void Execute_NotEnoughJam_ChangesNothing(UpgradeType type, double held)
    {
        GainJam(held);

        Assert.That(_useCase.Execute(type), Is.False);
        AssertUnchanged(type, 0, held, 0);
    }

    [Test]
    public void Execute_Twice_SpendsOnlyOnce()
    {
        GainJam(20d);
        Assert.That(_useCase.Execute(UpgradeType.Archer), Is.True);
        _notifiedJam.Clear();

        Assert.That(_useCase.Execute(UpgradeType.Archer), Is.False);
        AssertUnchanged(UpgradeType.Archer, 1, 15d, 1);
    }

    [TestCase(UpgradeType.MagicStage)]
    [TestCase(UpgradeType.Damage)]
    [TestCase(UpgradeType.SpellBook)]
    public void Execute_NotCompanion_ChangesNothing(UpgradeType type)
    {
        GainJam(100d);

        Assert.That(_useCase.Execute(type), Is.False);
        AssertUnchanged(type, 1, 100d, 0);
    }

    private void GainJam(double amount)
    {
        _wallet.GainJam(amount);
        _wallet.JamChanged += jam => _notifiedJam.Add(jam);
    }

    private void AssertUnchanged(UpgradeType type, int level, double jam, int saveCount)
    {
        Assert.That(_levels.GetLevel(type), Is.EqualTo(level));
        Assert.That(_wallet.Jam, Is.EqualTo(jam));
        Assert.That(_notifiedJam, Is.Empty);
        Assert.That(_repository.SaveCount, Is.EqualTo(saveCount));
    }
}
