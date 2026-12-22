using System;

/// <summary>
/// 경험치의 양. 0 이상의 유한한 값만 존재하며, 만든 뒤에는 바뀌지 않는다.
/// 소수까지 보관하고, 이진 소수 오차는 비교와 내림에서 흡수한다.
/// </summary>
public readonly struct Experience
{
    public static readonly Experience Zero = new(0d);

    public double Amount { get; }

    /// <summary>
    /// 화면에 보일 정수. 판단과 같은 오차를 써야 표시와 소비 가능 여부가 어긋나지 않는다.
    /// </summary>
    public double DisplayFloor => Rounding.Floor(Amount);

    public Experience(double amount)
    {
        if (amount < 0d || double.IsNaN(amount) || double.IsInfinity(amount))
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "경험치는 0 이상의 유한한 값이어야 한다.");

        Amount = amount;
    }

    public Experience Add(Experience other)
    {
        return new Experience(Amount + other.Amount);
    }

    public Experience Multiply(double factor)
    {
        if (factor < 0d)
            throw new ArgumentOutOfRangeException(nameof(factor), factor, "배율은 0 이상이어야 한다.");

        return new Experience(Amount * factor);
    }

    /// <summary>
    /// 비용이 0이면 쓸 수 없는 것으로 본다.
    /// </summary>
    public bool CanAfford(Experience cost)
    {
        return cost.Amount > 0d && cost.Amount <= Amount + Rounding.GetTolerance(Amount);
    }

    /// <summary>
    /// 충분하면 남은 값을, 부족하면 원래 값을 돌려준다. 일부만 차감하지 않는다.
    /// </summary>
    public bool TrySpend(Experience cost, out Experience remaining)
    {
        if (!CanAfford(cost))
        {
            remaining = this;
            return false;
        }

        // 오차 안에서 비용이 더 크면 음수가 되므로 0으로 맞춘다.
        remaining = new Experience(Math.Max(0d, Amount - cost.Amount));
        return true;
    }

    /// <summary>
    /// 화면에 표시할 문자열. 1,000 이상은 1.2K, 3.4M처럼 줄여 쓰고, 보유량보다 커 보이지 않게 내린다.
    /// </summary>
    public override string ToString()
    {
        return NumberFormatter.FormatFloor(Amount);
    }
}
