using NUnit.Framework;

/// <summary>
/// 기획서 2장의 시작값으로 4장의 비용과 효과 표가 나오는지 확인한다.
/// </summary>
public class UpgradeSpecTests
{
    private UpgradeSpec _spec;

    /// <summary>
    /// 기획서 2장의 임시 시작값. 구매 테스트도 함께 쓴다.
    /// </summary>
    public static UpgradeSpec CreateSpec()
    {
        return new UpgradeSpec
        {
            MagicStages = new[]
            {
                CreateStage("단발 운석", 4d, 3.2f, 0.9f, 0d),
                CreateStage("단발 운석", 4d, 3.2f, 0.6f, 150d),
                CreateStage("단발 운석", 4d, 4.2f, 0.6f, 500d),
                CreateStage("3발 매직미사일", 6d, 4.2f, 0.6f, 1500d),
                CreateStage("3발 매직미사일", 6d, 4.2f, 0.4f, 5000d),
                CreateStage("3발 매직미사일", 6d, 5.2f, 0.4f, 15000d),
                CreateStage("메테오", 14d, 5.8f, 0.4f, 40000d),
            },
            Damage = new RepeatUpgradeSpec { FirstCost = 10d, CostGrowth = 1.18, EffectGrowth = 1.22 },
            SpellBook = new RepeatUpgradeSpec { FirstCost = 120d, CostGrowth = 1.9, EffectGrowth = 1.25 },
            Companions = new[]
            {
                new CompanionSpec
                {
                    Type = UpgradeType.Archer,
                    UnlockJam = 5d,
                    FirstAttackDelay = 1f,
                    FirstCost = 150d,
                    CostGrowth = 1.25,
                    BaseDamage = 8d,
                    DamageGrowth = 1.22,
                    BaseRange = 3f,
                    RangeStep = 0.1f,
                    MaxRange = 6f,
                    BasePeriod = 3f,
                    PeriodGrowth = 0.97,
                    MinPeriod = 1f,
                    AttackDuration = 1.5f,
                },
                new CompanionSpec
                {
                    Type = UpgradeType.Warrior,
                    UnlockJam = 10d,
                    FirstAttackDelay = 3f,
                    FirstCost = 400d,
                    CostGrowth = 1.25,
                    BaseDamage = 60d,
                    DamageGrowth = 1.22,
                    BaseRange = 8f,
                    RangeStep = 0.3f,
                    MaxRange = 16f,
                    BasePeriod = 60f,
                    PeriodGrowth = 1d,
                    MinPeriod = 60f,
                    AttackDuration = 1.5f,
                },
            },
        };
    }

    [SetUp]
    public void SetUp()
    {
        _spec = CreateSpec();
    }

    [TestCase(1, 10d, 4d, 6d, 14d)]
    [TestCase(2, 12d, 5d, 8d, 18d)]
    [TestCase(3, 14d, 6d, 9d, 21d)]
    [TestCase(4, 17d, 8d, 11d, 26d)]
    [TestCase(5, 20d, 9d, 14d, 32d)]
    [TestCase(6, 23d, 11d, 17d, 38d)]
    public void Damage_MatchesSpecTable(int level, double cost, double single, double missile, double meteor)
    {
        Assert.That(GetCost(UpgradeType.Damage, level), Is.EqualTo(cost));

        double[] expectedByStage = { single, single, single, missile, missile, missile, meteor };
        for (int stage = 1; stage <= expectedByStage.Length; stage++)
        {
            Assert.That(_spec.GetDamage(stage, level), Is.EqualTo(expectedByStage[stage - 1]));
        }
    }

    [TestCase(1, 120d, 1d)]
    [TestCase(2, 228d, 1.25)]
    [TestCase(3, 434d, 1.5625)]
    public void SpellBook_MatchesSpec(int level, double cost, double multiplier)
    {
        Assert.That(GetCost(UpgradeType.SpellBook, level), Is.EqualTo(cost));
        Assert.That(_spec.GetExperienceMultiplier(level), Is.EqualTo(multiplier).Within(1e-12));
    }

    [Test]
    public void MagicStage_CostsMatchSpec_AndSumTo62150()
    {
        double[] expected = { 150d, 500d, 1500d, 5000d, 15000d, 40000d };
        double total = 0d;

        for (int stage = 1; stage < 7; stage++)
        {
            double cost = GetCost(UpgradeType.MagicStage, stage);
            Assert.That(cost, Is.EqualTo(expected[stage - 1]));
            total += cost;
        }

        Assert.That(total, Is.EqualTo(62150d));
    }

    [Test]
    public void OnlyMagicStage_HasMaxLevel()
    {
        Assert.That(_spec.IsMaxLevel(UpgradeType.MagicStage, 6), Is.False);
        Assert.That(_spec.IsMaxLevel(UpgradeType.MagicStage, 7), Is.True);
        Assert.That(_spec.TryGetNextCost(UpgradeType.MagicStage, 7, out _), Is.False);

        Assert.That(_spec.IsMaxLevel(UpgradeType.Damage, 1000), Is.False);
        Assert.That(_spec.IsMaxLevel(UpgradeType.SpellBook, 1000), Is.False);
    }

    [Test]
    public void ExactInteger_IsNotRoundedUp_ByBinaryError()
    {
        // 100 × 1.1은 정확히 110이지만 double로는 110보다 조금 크다.
        _spec.Damage = new RepeatUpgradeSpec { FirstCost = 100d, CostGrowth = 1.1, EffectGrowth = 1.1 };
        _spec.MagicStages[0].BaseDamage = 100d;

        Assert.That(100d * 1.1, Is.GreaterThan(110d));
        Assert.That(GetCost(UpgradeType.Damage, 2), Is.EqualTo(110d));
        Assert.That(_spec.GetDamage(1, 2), Is.EqualTo(110d));
    }

    [Test]
    public void Damage_KeepsGrowing_BeyondIntRange()
    {
        double previous = 0d;

        for (int level = 1; level <= 1000; level++)
        {
            double damage = _spec.GetDamage(7, level);
            Assert.That(damage, Is.GreaterThan(previous));
            previous = damage;
        }

        Assert.That(previous, Is.GreaterThan((double)int.MaxValue));
        Assert.That(double.IsInfinity(previous), Is.False);
    }

    private static MagicStageSpec CreateStage(string name, double damage, float radius, float cooldown, double cost)
    {
        return new MagicStageSpec
        {
            Name = name,
            BaseDamage = damage,
            Radius = radius,
            Cooldown = cooldown,
            FallDuration = 0.5f,
            Cost = cost,
        };
    }

    private double GetCost(UpgradeType type, int level)
    {
        Assert.That(_spec.TryGetNextCost(type, level, out Experience cost), Is.True);
        return cost.Amount;
    }
}
