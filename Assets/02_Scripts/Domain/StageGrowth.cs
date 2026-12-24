using System;

/// <summary>
/// 성장 단계에 따라 커지는 적의 수치를 계산한다. 올림한 이전 단계의 값에 곱하지 않고 매번 1단계 값부터 계산한다.
/// </summary>
public static class StageGrowth
{
    /// <summary>
    /// 소수까지 유지한 값. 경험치에 쓴다.
    /// </summary>
    public static double Evaluate(double baseValue, double growth, int stage)
    {
        return baseValue * Math.Pow(growth, stage - 1);
    }

    /// <summary>
    /// 올림한 정수. HP와 공격력에 쓴다. 올림한 값이 max를 넘으면 max를 돌려준다.
    /// </summary>
    public static double EvaluateCeil(
        double baseValue,
        double growth,
        int stage,
        double max = double.PositiveInfinity)
    {
        return Math.Min(max, Rounding.Ceil(Evaluate(baseValue, growth, stage)));
    }
}
