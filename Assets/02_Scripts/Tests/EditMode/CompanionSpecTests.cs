using NUnit.Framework;

/// <summary>
/// 동료 기획서 2장의 계산 예시와 한계에 닿는 레벨을 확인한다.
/// </summary>
public class CompanionSpecTests
{
    private const float Tolerance = 0.005f;

    private UpgradeSpec _spec;

    [SetUp]
    public void SetUp()
    {
        _spec = UpgradeSpecTests.CreateSpec();
    }

    [TestCase(1, 150d, 8d, 3f, 3f)]
    [TestCase(2, 188d, 10d, 3.1f, 2.91f)]
    [TestCase(3, 235d, 12d, 3.2f, 2.82f)]
    [TestCase(4, 293d, 15d, 3.3f, 2.74f)]
    [TestCase(5, 367d, 18d, 3.4f, 2.66f)]
    public void Archer_MatchesSpecTable(int level, double cost, double damage, float radius, float period)
    {
        AssertStats(UpgradeType.Archer, level, cost, damage, radius, period);
    }

    [TestCase(1, 400d, 60d, 8f)]
    [TestCase(2, 500d, 74d, 8.3f)]
    [TestCase(3, 625d, 90d, 8.6f)]
    [TestCase(4, 782d, 109d, 8.9f)]
    [TestCase(5, 977d, 133d, 9.2f)]
    public void Warrior_MatchesSpecTable_AndPeriodStays(int level, double cost, double damage, float width)
    {
        AssertStats(UpgradeType.Warrior, level, cost, damage, width, 60f);
    }

    [TestCase(UpgradeType.Archer, 31, 6f)]
    [TestCase(UpgradeType.Warrior, 28, 16f)]
    public void Range_StopsAtMax_FromThatLevel(UpgradeType type, int level, float max)
    {
        CompanionSpec companion = GetCompanion(type);

        Assert.That(companion.GetRange(level - 1), Is.LessThan(max - Tolerance));
        Assert.That(companion.GetRange(level), Is.EqualTo(max).Within(1e-4f));
        Assert.That(companion.GetRange(level + 100), Is.EqualTo(max));
    }

    [Test]
    public void ArcherPeriod_StopsAtMin_FromLevel38()
    {
        CompanionSpec companion = GetCompanion(UpgradeType.Archer);

        Assert.That(companion.GetPeriod(37), Is.GreaterThan(1f));
        Assert.That(companion.GetPeriod(38), Is.EqualTo(1f));
        Assert.That(companion.GetPeriod(1000), Is.EqualTo(1f));
    }

    [TestCase(UpgradeType.Archer)]
    [TestCase(UpgradeType.Warrior)]
    public void DamageAndCost_KeepGrowing_WithoutMaxLevel(UpgradeType type)
    {
        CompanionSpec companion = GetCompanion(type);

        for (int level = 1; level < 1000; level++)
        {
            Assert.That(companion.GetDamage(level + 1), Is.GreaterThan(companion.GetDamage(level)));
            Assert.That(companion.GetNextCost(level + 1).Amount, Is.GreaterThan(companion.GetNextCost(level).Amount));
        }

        Assert.That(_spec.IsMaxLevel(type, 1000), Is.False);
    }

    [Test]
    public void LockedCompanion_HasNoExperienceCost()
    {
        Assert.That(_spec.TryGetNextCost(UpgradeType.Archer, 0, out _), Is.False);
        Assert.That(_spec.TryGetNextCost(UpgradeType.Warrior, 0, out _), Is.False);
    }

    private void AssertStats(UpgradeType type, int level, double cost, double damage, float range, float period)
    {
        Assert.That(_spec.TryGetNextCost(type, level, out Experience nextCost), Is.True);
        Assert.That(nextCost.Amount, Is.EqualTo(cost));

        CompanionSpec companion = GetCompanion(type);
        Assert.That(companion.GetDamage(level), Is.EqualTo(damage));
        Assert.That(companion.GetRange(level), Is.EqualTo(range).Within(1e-4f));
        Assert.That(companion.GetPeriod(level), Is.EqualTo(period).Within(Tolerance));
    }

    private CompanionSpec GetCompanion(UpgradeType type)
    {
        Assert.That(_spec.TryGetCompanion(type, out CompanionSpec companion), Is.True);
        return companion;
    }
}
