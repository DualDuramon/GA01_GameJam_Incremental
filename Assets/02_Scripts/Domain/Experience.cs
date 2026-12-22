using System;
using System.Globalization;

/// <summary>
/// 경험치의 양. 0 이상의 유한한 값만 존재하며, 만든 뒤에는 바뀌지 않는다.
/// 소수까지 보관하고, 이진 소수 오차는 비교와 내림에서 흡수한다.
/// </summary>
public readonly struct Experience
{
    // 보유량에 대한 비율이다. 1.1을 열 번 더한 값으로 11을 쓸 수 있게 한다.
    private const double RelativeTolerance = 1e-12;

    // 상한이 없으면 1조부터는 실제보다 1 이상 많게 판단하고 표시한다.
    private const double MaxTolerance = 1e-3;

    public static readonly Experience Zero = new(0d);

    public double Amount { get; }

    /// <summary>
    /// 화면에 보일 정수. 판단과 같은 오차를 써야 표시와 소비 가능 여부가 어긋나지 않는다.
    /// </summary>
    public double DisplayFloor => Math.Floor(Amount + Tolerance);

    private double Tolerance => Math.Min(MaxTolerance, RelativeTolerance * Math.Max(1d, Amount));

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
        return cost.Amount > 0d && cost.Amount <= Amount + Tolerance;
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
        double value = DisplayFloor;
        double unit = 1d;
        int tier = 0;

        // 1e15부터는 double이 소수 자리를 잃는다. 1e24 같은 값이 나눗셈 오차로 999.9가 되지 않게 조금 올려 준다.
        if (value >= 1e15)
        {
            value = value / 1e15 * (1d + 1e-13);
            tier = 5;
        }

        while (value >= unit * 1000d)
        {
            unit *= 1000d;
            tier++;
        }

        double shown = Math.Floor(value * 10d / unit) / 10d;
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
