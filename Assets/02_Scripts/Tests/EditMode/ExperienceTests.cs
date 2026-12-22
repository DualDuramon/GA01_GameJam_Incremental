using System;
using NUnit.Framework;

/// <summary>
/// 경험치 값 객체의 규칙과 경계값을 확인한다.
/// </summary>
public class ExperienceTests
{
    [Test]
    public void Zero_And_Default_AreZero()
    {
        Assert.That(Experience.Zero.Amount, Is.EqualTo(0d));
        Assert.That(default(Experience).Amount, Is.EqualTo(0d));
    }

    [TestCase(-0.001)]
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(double.NegativeInfinity)]
    public void Constructor_InvalidAmount_Throws(double amount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Experience(amount));
    }

    [Test]
    public void Add_KeepsFraction_AndDoesNotChangeOriginal()
    {
        var original = new Experience(1.25);

        Experience sum = original.Add(new Experience(2.5));

        Assert.That(sum.Amount, Is.EqualTo(3.75));
        Assert.That(original.Amount, Is.EqualTo(1.25));
    }

    [Test]
    public void Multiply_AppliesFactor()
    {
        Assert.That(new Experience(1d).Multiply(1.25).Amount, Is.EqualTo(1.25));
        Assert.That(new Experience(1d).Multiply(0d).Amount, Is.EqualTo(0d));
    }

    [TestCase(-1d)]
    [TestCase(double.NaN)]
    public void Multiply_InvalidFactor_Throws(double factor)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Experience(1d).Multiply(factor));
    }

    [Test]
    public void TrySpend_Enough_SubtractsCost()
    {
        AssertSpend(12.5, 10d, true, 2.5);
    }

    [Test]
    public void TrySpend_ExactAmount_LeavesZero()
    {
        AssertSpend(10d, 10d, true, 0d);
    }

    [TestCase(9.8, 10d)]
    [TestCase(3.75, 4d)]
    [TestCase(0d, 10d)]
    public void TrySpend_NotEnough_RejectsWithoutPartialSpend(double held, double cost)
    {
        AssertSpend(held, cost, false, held);
    }

    [Test]
    public void TrySpend_ZeroCost_IsRejected()
    {
        AssertSpend(10d, 0d, false, 10d);
        AssertSpend(0d, 0d, false, 0d);
    }

    [Test]
    public void NegativeCost_CannotBeCreated()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Experience(10d).CanAfford(new Experience(-1d)));
    }

    [Test]
    public void BinaryFractionError_IsAbsorbed()
    {
        Experience held = Experience.Zero;
        for (int i = 0; i < 10; i++)
        {
            held = held.Add(new Experience(1.1));
        }

        // 오차 처리가 정말 필요한 값인지 먼저 확인한다.
        Assert.That(held.Amount, Is.LessThan(11d));

        Assert.That(held.DisplayFloor, Is.EqualTo(11d));
        AssertSpend(held.Amount, 11d, true, 0d);
    }

    [TestCase(1.25, 1d)]
    [TestCase(9.8, 9d)]
    [TestCase(9.999999, 9d)]
    [TestCase(9.9999999999999, 10d)]
    [TestCase(1e11, 1e11)]
    public void DisplayFloor_RoundsDown_WithinTolerance(double amount, double expected)
    {
        Assert.That(new Experience(amount).DisplayFloor, Is.EqualTo(expected));
    }

    [TestCase(1e12)]
    [TestCase(1e15)]
    [TestCase(1e20)]
    public void DisplayFloor_LargeInteger_IsUnchanged(double amount)
    {
        Assert.That(new Experience(amount).DisplayFloor, Is.EqualTo(amount));
    }

    [TestCase(1e12)]
    [TestCase(1e15)]
    public void Tolerance_IsCapped_ForLargeAmount(double held)
    {
        AssertSpend(held, held + 1d, false, held);
    }

    [TestCase(0d, "0")]
    [TestCase(1.25, "1")]
    [TestCase(999.9, "999")]
    [TestCase(1000d, "1K")]
    [TestCase(1299d, "1.2K")]
    [TestCase(999999d, "999.9K")]
    [TestCase(1e6, "1M")]
    [TestCase(3450000d, "3.4M")]
    [TestCase(1e9, "1B")]
    [TestCase(1e12, "1T")]
    [TestCase(999999999999999d, "999.9T")]
    [TestCase(1e15, "1aa")]
    [TestCase(1e18, "1ab")]
    [TestCase(1e24, "1ad")]
    [TestCase(1e90, "1az")]
    [TestCase(1e93, "1ba")]
    [TestCase(1e300, "1dr")]
    [TestCase(double.MaxValue, "179.7dt")]
    public void ToString_AbbreviatesAndRoundsDown(double amount, string expected)
    {
        Assert.That(new Experience(amount).ToString(), Is.EqualTo(expected));
    }

    [Test]
    public void ToString_EveryTenth_IsExact_InEveryNamedUnit()
    {
        string[] units = { "K", "M", "B", "T" };
        double tenthOfUnit = 100d;

        foreach (string unit in units)
        {
            for (int tenths = 10; tenths < 10000; tenths++)
            {
                string expected = tenths % 10 == 0 ? $"{tenths / 10}{unit}" : $"{tenths / 10}.{tenths % 10}{unit}";
                Assert.That(new Experience(tenths * tenthOfUnit).ToString(), Is.EqualTo(expected));
            }

            tenthOfUnit *= 1000d;
        }
    }

    [TestCase(9.8, 10d)]
    [TestCase(9.9999999999999, 10d)]
    [TestCase(1e12, 1e12 + 1d)]
    [TestCase(1e15, 1e15 + 1000d)]
    public void Display_And_Spend_UseSameTolerance(double held, double integerCost)
    {
        var experience = new Experience(held);

        bool looksEnough = experience.DisplayFloor >= integerCost;

        Assert.That(experience.CanAfford(new Experience(integerCost)), Is.EqualTo(looksEnough));
    }

    private static void AssertSpend(double held, double cost, bool expectedResult, double expectedRemaining)
    {
        var experience = new Experience(held);
        var costExperience = new Experience(cost);

        bool isSpent = experience.TrySpend(costExperience, out Experience remaining);

        Assert.That(isSpent, Is.EqualTo(expectedResult));
        Assert.That(experience.CanAfford(costExperience), Is.EqualTo(expectedResult));
        Assert.That(remaining.Amount, Is.EqualTo(expectedRemaining));
    }
}
