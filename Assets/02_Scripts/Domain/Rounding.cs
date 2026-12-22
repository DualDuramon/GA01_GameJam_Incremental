using System;

/// <summary>
/// 이진 소수 오차를 흡수하는 내림과 올림. 정확한 결과가 정수인데 오차 때문에 1 달라지는 일을 막는다.
/// </summary>
public static class Rounding
{
    // 값에 대한 비율이다. 1.1을 열 번 더한 값으로 11을 쓸 수 있게 한다.
    private const double RelativeTolerance = 1e-12;

    // 상한이 없으면 1조부터는 실제보다 1 이상 많게 판단하고 표시한다.
    private const double MaxTolerance = 1e-3;

    /// <summary>
    /// 이 값을 다룰 때 같은 값으로 볼 오차.
    /// </summary>
    public static double GetTolerance(double value)
    {
        return Math.Min(MaxTolerance, RelativeTolerance * Math.Max(1d, value));
    }

    public static double Floor(double value)
    {
        return Math.Floor(value + GetTolerance(value));
    }

    public static double Ceil(double value)
    {
        return Math.Ceiling(value - GetTolerance(value));
    }
}
