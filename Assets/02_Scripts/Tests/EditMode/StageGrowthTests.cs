using NUnit.Framework;

/// <summary>
/// 적 강화 기획서 2장의 시작값으로 3장의 단계별 표가 나오는지 확인한다.
/// </summary>
public class StageGrowthTests
{
    [TestCase(1, 5d)]
    [TestCase(2, 9d)]
    [TestCase(3, 17d)]
    [TestCase(4, 30d)]
    [TestCase(5, 53d)]
    [TestCase(9, 551d)]
    [TestCase(10, 992d)]
    public void EvaluateCeil_SkeletonHp_MatchesTable(int stage, double expected)
    {
        Assert.That(StageGrowth.EvaluateCeil(5d, 1.8, stage), Is.EqualTo(expected));
    }

    [TestCase(1, 450d)]
    [TestCase(2, 900d)]
    [TestCase(3, 1800d)]
    [TestCase(4, 3600d)]
    [TestCase(5, 7200d)]
    [TestCase(9, 115200d)]
    [TestCase(10, 230400d)]
    public void EvaluateCeil_BossHp_MatchesTable(int stage, double expected)
    {
        Assert.That(StageGrowth.EvaluateCeil(450d, 2d, stage), Is.EqualTo(expected));
    }

    [TestCase(1, 12d)]
    [TestCase(2, 14d)]
    [TestCase(3, 15d)]
    [TestCase(4, 16d)]
    [TestCase(5, 18d)]
    [TestCase(9, 25d)]
    [TestCase(10, 25d)]
    public void EvaluateCeil_BossAttackDamage_StopsAtMax(int stage, double expected)
    {
        Assert.That(StageGrowth.EvaluateCeil(12d, 1.1, stage, 25d), Is.EqualTo(expected));
    }

    // 표는 4단계부터 반올림한 값이라 여기서는 반올림하기 전의 값과 비교한다.
    [TestCase(1, 1d)]
    [TestCase(2, 1.8)]
    [TestCase(3, 3.24)]
    [TestCase(4, 5.832)]
    [TestCase(5, 10.4976)]
    [TestCase(9, 110.19960576)]
    [TestCase(10, 198.359290368)]
    public void Evaluate_Experience_KeepsFraction(int stage, double expected)
    {
        Assert.That(StageGrowth.Evaluate(1d, 1.8, stage), Is.EqualTo(expected).Within(1e-9));
        Assert.That(StageGrowth.Evaluate(250d, 1.8, stage), Is.EqualTo(expected * 250d).Within(1e-6));
    }
}
