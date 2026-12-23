using System;

/// <summary>
/// 보유 재화의 원본. 지급과 소비를 처리하고 바뀔 때 알린다. 획득 배율과 재화의 출처는 모른다.
/// </summary>
public class Wallet
{
    public event Action<Experience> ExperienceChanged;
    public event Action<double> JamChanged;

    public Experience Experience { get; private set; }
    public double Jam { get; private set; }

    public void Gain(Experience amount)
    {
        Experience = Experience.Add(amount);
        ExperienceChanged?.Invoke(Experience);
    }

    public void GainJam(double amount)
    {
        if (amount < 0d || double.IsNaN(amount) || double.IsInfinity(amount))
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Jam은 0 이상의 유한한 값이어야 한다.");

        Jam += amount;
        JamChanged?.Invoke(Jam);
    }

    /// <summary>
    /// 부족하면 차감하지 않고 false를 돌려준다.
    /// </summary>
    public bool TrySpend(Experience cost)
    {
        if (!Experience.TrySpend(cost, out Experience remaining))
            return false;

        Experience = remaining;
        ExperienceChanged?.Invoke(Experience);
        return true;
    }

    /// <summary>
    /// 경험치와 같은 규칙이다. 비용이 0이면 쓸 수 없는 것으로 본다.
    /// </summary>
    public bool CanAffordJam(double cost)
    {
        return cost > 0d && cost <= Jam + Rounding.GetTolerance(Jam);
    }

    /// <summary>
    /// 부족하면 차감하지 않고 false를 돌려준다.
    /// </summary>
    public bool TrySpendJam(double cost)
    {
        if (!CanAffordJam(cost))
            return false;

        // 오차 안에서 비용이 더 크면 음수가 되므로 0으로 맞춘다.
        Jam = Math.Max(0d, Jam - cost);
        JamChanged?.Invoke(Jam);
        return true;
    }
}
