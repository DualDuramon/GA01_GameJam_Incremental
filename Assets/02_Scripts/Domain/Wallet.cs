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

    /// <summary>
    /// 받기로 정해졌지만 구슬이 아직 도착하지 않은 경험치. 저장할 때만 보유량에 더하고, 소비할 수는 없다.
    /// </summary>
    public Experience PendingExperience { get; private set; }

    public Wallet()
    {
    }

    /// <summary>
    /// 저장된 값으로 시작한다.
    /// </summary>
    public Wallet(Experience experience, double jam)
    {
        ThrowIfInvalidJam(jam);
        Experience = experience;
        Jam = jam;
    }

    public void Gain(Experience amount)
    {
        Experience = Experience.Add(amount);
        ExperienceChanged?.Invoke(Experience);
    }

    /// <summary>
    /// 앞으로 구슬로 받을 경험치의 합계를 적는다. 보유량은 바뀌지 않으므로 알리지 않는다.
    /// </summary>
    public void SetPendingExperience(Experience total)
    {
        PendingExperience = total;
    }

    /// <summary>
    /// 도착한 구슬만큼 보유량을 늘리고 받을 경험치를 줄인다. 받을 경험치가 없으면 보유량만 는다.
    /// </summary>
    public void ReceiveOrb(Experience amount)
    {
        // 남은 값이 아니라 줄기 전의 값으로 오차를 정해야, 큰 값을 여러 번 뺀 찌꺼기까지 지운다.
        double tolerance = Rounding.GetTolerance(PendingExperience.Amount);
        double remaining = PendingExperience.Amount - amount.Amount;
        PendingExperience = remaining > tolerance ? new Experience(remaining) : Experience.Zero;

        Gain(amount);
    }

    public void GainJam(double amount)
    {
        ThrowIfInvalidJam(amount);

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

    private static void ThrowIfInvalidJam(double amount)
    {
        if (amount < 0d || double.IsNaN(amount) || double.IsInfinity(amount))
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Jam은 0 이상의 유한한 값이어야 한다.");
    }
}
