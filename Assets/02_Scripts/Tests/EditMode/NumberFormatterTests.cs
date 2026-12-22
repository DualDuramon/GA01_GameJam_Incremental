using System;
using NUnit.Framework;

/// <summary>
/// 줄여 쓰기의 내림과 올림, 단위 경계를 확인한다.
/// </summary>
public class NumberFormatterTests
{
    [TestCase(0d, "0")]
    [TestCase(4d, "4")]
    [TestCase(156.25, "156")]
    [TestCase(1250d, "1.2K")]
    [TestCase(999999d, "999.9K")]
    [TestCase(1e15, "1aa")]
    [TestCase(1e18, "1ab")]
    [TestCase(1e24, "1ad")]
    public void FormatFloor_RoundsDown(double value, string expected)
    {
        Assert.That(NumberFormatter.FormatFloor(value), Is.EqualTo(expected));
    }

    [TestCase(0d, "0")]
    [TestCase(10d, "10")]
    [TestCase(11.8, "12")]
    [TestCase(999d, "999")]
    [TestCase(999.5, "1K")]
    [TestCase(1000d, "1K")]
    [TestCase(1001d, "1.1K")]
    [TestCase(1299d, "1.3K")]
    [TestCase(999900d, "999.9K")]
    [TestCase(999901d, "1M")]
    [TestCase(999999d, "1M")]
    [TestCase(999999999d, "1B")]
    [TestCase(999999999999d, "1T")]
    [TestCase(999999999999999d, "1aa")]
    [TestCase(1e15, "1aa")]
    [TestCase(1.01e15, "1.1aa")]
    [TestCase(9.999e17, "999.9aa")]
    [TestCase(9.9991e17, "1ab")]
    [TestCase(1e18, "1ab")]
    [TestCase(1e24, "1ad")]
    [TestCase(1e90, "1az")]
    [TestCase(1e93, "1ba")]
    [TestCase(1e300, "1dr")]
    [TestCase(double.MaxValue, "179.8dt")]
    public void FormatCeil_RoundsUp_AndCarriesToNextUnit(double value, string expected)
    {
        Assert.That(NumberFormatter.FormatCeil(value), Is.EqualTo(expected));
    }

    [Test]
    public void EveryTenth_IsExact_InBothDirections()
    {
        // 마지막 두 단위는 큰 수의 오차 보정을 거친다.
        string[] units = { "K", "M", "B", "T", "aa", "ab" };
        double tenthOfUnit = 100d;

        foreach (string unit in units)
        {
            AssertEveryTenth(NumberFormatter.FormatFloor, unit, tenthOfUnit);
            AssertEveryTenth(NumberFormatter.FormatCeil, unit, tenthOfUnit);
            tenthOfUnit *= 1000d;
        }
    }

    [TestCase(1e24)]
    [TestCase(1e90)]
    [TestCase(1e300)]
    public void LargeUnitBoundary_IsSame_InBothDirections(double value)
    {
        Assert.That(NumberFormatter.FormatCeil(value), Is.EqualTo(NumberFormatter.FormatFloor(value)));
    }

    private static void AssertEveryTenth(Func<double, string> format, string unit, double tenthOfUnit)
    {
        for (int tenths = 10; tenths < 10000; tenths++)
        {
            string expected = tenths % 10 == 0 ? $"{tenths / 10}{unit}" : $"{tenths / 10}.{tenths % 10}{unit}";
            Assert.That(format(tenths * tenthOfUnit), Is.EqualTo(expected));
        }
    }
}
