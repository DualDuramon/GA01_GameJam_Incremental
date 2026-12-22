using System;
using System.Globalization;

/// <summary>
/// 큰 수를 1.2K, 3.4M처럼 줄여 쓴다. 보유량과 효과는 내리고 비용은 올려,
/// 충분해 보이는데 살 수 없는 상황을 막는다. 아무리 커도 지수 표기는 쓰지 않는다.
/// </summary>
public static class NumberFormatter
{
    // 1e15부터는 double이 소수 자리를 잃는다. 나눗셈 오차가 자릿수를 바꾸지 않도록 이 비율만큼 보정한다.
    private const double LargeValueCorrection = 1e-13;

    /// <summary>
    /// 정수로 내린 뒤, 1,000 이상은 소수 첫째 자리까지 내려서 줄여 쓴다.
    /// </summary>
    public static string FormatFloor(double value)
    {
        double scaled = ScaleToUnit(Rounding.Floor(value), 1d + LargeValueCorrection, out double unit, out int tier);
        double shown = Math.Floor(scaled * 10d / unit) / 10d;

        return Join(shown, tier);
    }

    /// <summary>
    /// 정수로 올린 뒤, 1,000 이상은 소수 첫째 자리까지 올려서 줄여 쓴다.
    /// </summary>
    public static string FormatCeil(double value)
    {
        double scaled = ScaleToUnit(Rounding.Ceil(value), 1d - LargeValueCorrection, out double unit, out int tier);
        double shown = Math.Ceiling(scaled * 10d / unit) / 10d;

        // 999,999처럼 올려서 1,000이 되면 다음 단위로 넘긴다.
        if (shown >= 1000d)
        {
            shown /= 1000d;
            tier++;
        }

        return Join(shown, tier);
    }

    private static double ScaleToUnit(double value, double correction, out double unit, out int tier)
    {
        unit = 1d;
        tier = 0;

        if (value >= 1e15)
        {
            value = value / 1e15 * correction;
            tier = 5;
        }

        while (value >= unit * 1000d)
        {
            unit *= 1000d;
            tier++;
        }

        return value;
    }

    private static string Join(double shown, int tier)
    {
        return shown.ToString("0.#", CultureInfo.InvariantCulture) + GetUnitName(tier);
    }

    private static string GetUnitName(int tier)
    {
        switch (tier)
        {
            case 0: return string.Empty;
            case 1: return "K";
            case 2: return "M";
            case 3: return "B";
            case 4: return "T";
        }

        // T 다음은 aa, ab, ..., az, ba 순서다. double의 최댓값도 두 글자 안에 들어온다.
        int index = tier - 5;
        return $"{(char)('a' + index / 26)}{(char)('a' + index % 26)}";
    }
}
