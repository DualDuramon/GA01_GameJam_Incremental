using NUnit.Framework;

/// <summary>
/// 구매 성공과 실패에서 경험치, 레벨, 저장 요청이 규칙대로 바뀌는지 확인한다.
/// </summary>
public class PurchaseUpgradeUseCaseTests
{
    private UpgradeLevels _levels;
    private Wallet _wallet;
    private FakeRepository _repository;
    private PurchaseUpgradeUseCase _useCase;

    [SetUp]
    public void SetUp()
    {
        _levels = new UpgradeLevels();
        _wallet = new Wallet();
        _repository = new FakeRepository();
        _useCase = new PurchaseUpgradeUseCase(UpgradeSpecTests.CreateSpec(), _levels, _wallet, _repository);
    }

    [TestCase(UpgradeType.MagicStage, 150d)]
    [TestCase(UpgradeType.Damage, 10d)]
    [TestCase(UpgradeType.SpellBook, 120d)]
    public void Execute_ExactCost_SpendsAndRaisesOnlyThatLevel(UpgradeType type, double cost)
    {
        _wallet.Gain(new Experience(cost));

        Assert.That(_useCase.Execute(type), Is.True);
        Assert.That(_wallet.Experience.Amount, Is.EqualTo(0d));
        AssertLevels(
            type == UpgradeType.MagicStage ? 2 : 1,
            type == UpgradeType.Damage ? 2 : 1,
            type == UpgradeType.SpellBook ? 2 : 1);
        Assert.That(_repository.SaveCount, Is.EqualTo(1));
    }

    [TestCase(UpgradeType.MagicStage, 149.9)]
    [TestCase(UpgradeType.Damage, 9.8)]
    [TestCase(UpgradeType.SpellBook, 0d)]
    public void Execute_NotEnough_ChangesNothing(UpgradeType type, double held)
    {
        _wallet.Gain(new Experience(held));

        Assert.That(_useCase.Execute(type), Is.False);
        Assert.That(_wallet.Experience.Amount, Is.EqualTo(held));
        AssertLevels(1, 1, 1);
        Assert.That(_repository.SaveCount, Is.EqualTo(0));
    }

    [Test]
    public void Execute_Repeatedly_UsesCostOfEachMoment()
    {
        // 10 + 12까지는 살 수 있고, 남은 13으로는 다음 비용 14를 치를 수 없다.
        _wallet.Gain(new Experience(35d));

        Assert.That(_useCase.Execute(UpgradeType.Damage), Is.True);
        Assert.That(_useCase.Execute(UpgradeType.Damage), Is.True);
        Assert.That(_useCase.Execute(UpgradeType.Damage), Is.False);
        Assert.That(_wallet.Experience.Amount, Is.EqualTo(13d));
        AssertLevels(1, 3, 1);
    }

    [Test]
    public void Execute_AtLastMagicStage_IsRejected()
    {
        _wallet.Gain(new Experience(62150d + 1000000d));

        for (int stage = 1; stage < 7; stage++)
        {
            Assert.That(_useCase.Execute(UpgradeType.MagicStage), Is.True);
        }

        Assert.That(_useCase.Execute(UpgradeType.MagicStage), Is.False);
        Assert.That(_wallet.Experience.Amount, Is.EqualTo(1000000d));
        AssertLevels(7, 1, 1);
        Assert.That(_repository.SaveCount, Is.EqualTo(6));
    }

    [TestCase(UpgradeType.Archer)]
    [TestCase(UpgradeType.Warrior)]
    public void Execute_LockedCompanion_IsRejected(UpgradeType type)
    {
        _wallet.Gain(new Experience(1000000d));

        Assert.That(_useCase.Execute(type), Is.False);
        Assert.That(_wallet.Experience.Amount, Is.EqualTo(1000000d));
        Assert.That(_levels.GetLevel(type), Is.EqualTo(0));
        Assert.That(_repository.SaveCount, Is.EqualTo(0));
    }

    [TestCase(UpgradeType.Archer, 150d)]
    [TestCase(UpgradeType.Warrior, 400d)]
    public void Execute_UnlockedCompanion_SpendsExperience(UpgradeType type, double cost)
    {
        _levels.Increase(type);
        _wallet.Gain(new Experience(cost));

        Assert.That(_useCase.Execute(type), Is.True);
        Assert.That(_wallet.Experience.Amount, Is.EqualTo(0d));
        Assert.That(_levels.GetLevel(type), Is.EqualTo(2));
        AssertLevels(1, 1, 1);
    }

    private void AssertLevels(int magicStage, int damage, int spellBook)
    {
        Assert.That(_levels.MagicStage, Is.EqualTo(magicStage));
        Assert.That(_levels.Damage, Is.EqualTo(damage));
        Assert.That(_levels.SpellBook, Is.EqualTo(spellBook));
    }

    /// <summary>
    /// 저장 요청 횟수만 센다. 해금 테스트도 함께 쓴다.
    /// </summary>
    public sealed class FakeRepository : IUpgradeRepository
    {
        public int SaveCount { get; private set; }

        public UpgradeSpec LoadSpec()
        {
            return UpgradeSpecTests.CreateSpec();
        }

        public UpgradeLevels LoadLevels()
        {
            return new UpgradeLevels();
        }

        public void SaveLevels(UpgradeLevels levels)
        {
            SaveCount++;
        }
    }
}
