using System;

/// <summary>
/// 동료 한 명의 기획 데이터와 비용·능력치 계산. 레벨은 1부터 시작하고, 0은 아직 해금하지 않은 상태다.
/// 올림한 값에 다시 곱하지 않고 매번 레벨 1의 값부터 계산한다.
/// </summary>
[Serializable]
public class CompanionSpec
{
    public UpgradeType Type;

    // 해금 비용(Jam)과, 해금한 뒤 첫 공격까지의 시간(초).
    public double UnlockJam;
    public float FirstAttackDelay;

    // 레벨 1에서 2로 올리는 비용(경험치)과, 살 때마다 곱하는 배율.
    public double FirstCost;
    public double CostGrowth;

    public double BaseDamage;
    public double DamageGrowth;

    // 궁수에게는 원의 반경, 전사에게는 검기가 쓸고 가는 띠의 폭이다.
    public float BaseRange;
    public float RangeStep;
    public float MaxRange;

    // 공격 주기(초). 변하지 않는 동료는 배율을 1로 둔다.
    public float BasePeriod;
    public double PeriodGrowth;
    public float MinPeriod;

    // 궁수에게는 발사부터 피해까지, 전사에게는 전장을 가로지르는 데 걸리는 시간(초).
    public float AttackDuration;

    public Experience GetNextCost(int level)
    {
        return new Experience(Rounding.Ceil(FirstCost * Math.Pow(CostGrowth, level - 1)));
    }

    public double GetDamage(int level)
    {
        return Rounding.Ceil(BaseDamage * Math.Pow(DamageGrowth, level - 1));
    }

    public float GetRange(int level)
    {
        return Math.Min(MaxRange, BaseRange + RangeStep * (level - 1));
    }

    public float GetPeriod(int level)
    {
        return Math.Max(MinPeriod, (float)(BasePeriod * Math.Pow(PeriodGrowth, level - 1)));
    }
}
