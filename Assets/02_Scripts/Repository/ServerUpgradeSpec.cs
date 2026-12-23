using System;
using Newtonsoft.Json;
using UnityEngine.Scripting;

/// <summary>
/// 서버에서 받는 강화 기획 데이터. 하나라도 빠졌으면 읽을 때, 값이 이상하면 바꿀 때 예외가 난다.
/// 다른 수치로 대신하면 서버와 다른 수치로 플레이한 결과가 저장되기 때문이다.
/// </summary>
[Preserve]
public class ServerUpgradeSpec
{
    [JsonProperty("magic_stages", Required = Required.Always)] public ServerMagicStage[] MagicStages;
    [JsonProperty("damage", Required = Required.Always)] public ServerRepeatUpgrade Damage;
    [JsonProperty("spell_book", Required = Required.Always)] public ServerRepeatUpgrade SpellBook;
    [JsonProperty("companions", Required = Required.Always)] public ServerCompanion[] Companions;

    /// <summary>
    /// 마법 단계가 1부터 이어지지 않거나, 두 동료가 하나씩 있지 않거나, 수치가 범위를 벗어나면 예외를 던진다.
    /// </summary>
    public UpgradeSpec ToSpec()
    {
        if (MagicStages.Length == 0)
        {
            throw new ArgumentException("마법 단계가 비어 있다.");
        }

        for (int i = 0; i < MagicStages.Length; i++)
        {
            if (MagicStages[i].Stage != i + 1)
            {
                throw new ArgumentException($"마법 단계가 1부터 이어지지 않는다. {i + 1}번째={MagicStages[i].Stage}");
            }
        }

        CompanionSpec[] companions = Array.ConvertAll(Companions, companion => companion.ToSpec());

        // 모르는 종류는 바꿀 때 걸리므로, 둘이면서 서로 다르면 하나씩 있는 것이다.
        if (companions.Length != 2 || companions[0].Type == companions[1].Type)
        {
            throw new ArgumentException("궁수와 전사가 하나씩 있지 않다.");
        }

        return new UpgradeSpec
        {
            MagicStages = Array.ConvertAll(MagicStages, stage => stage.ToSpec()),
            Damage = Damage.ToSpec(),
            SpellBook = SpellBook.ToSpec(),
            Companions = companions,
        };
    }

    /// <summary>
    /// 0보다 큰 유한한 수가 아니면 예외를 던진다. float로 담으며 넘치거나 0이 된 값도 걸린다.
    /// </summary>
    public static void RequirePositive(double value, string name)
    {
        if (!(value > 0d) || double.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(name, value, "0보다 큰 유한한 값이어야 한다.");
        }
    }

    /// <summary>
    /// 0 이상의 유한한 수가 아니면 예외를 던진다.
    /// </summary>
    public static void RequireNotNegative(double value, string name)
    {
        if (!(value >= 0d) || double.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(name, value, "0 이상의 유한한 값이어야 한다.");
        }
    }
}

[Preserve]
public class ServerMagicStage
{
    [JsonProperty("stage", Required = Required.Always)] public int Stage;
    [JsonProperty("name", Required = Required.Always)] public string Name;
    [JsonProperty("base_damage", Required = Required.Always)] public double BaseDamage;
    [JsonProperty("radius", Required = Required.Always)] public float Radius;
    [JsonProperty("cooldown", Required = Required.Always)] public float Cooldown;
    [JsonProperty("fall_duration", Required = Required.Always)] public float FallDuration;
    [JsonProperty("cost", Required = Required.Always)] public double Cost;

    public MagicStageSpec ToSpec()
    {
        ServerUpgradeSpec.RequirePositive(BaseDamage, nameof(BaseDamage));
        ServerUpgradeSpec.RequirePositive(Radius, nameof(Radius));
        ServerUpgradeSpec.RequirePositive(Cooldown, nameof(Cooldown));
        ServerUpgradeSpec.RequirePositive(FallDuration, nameof(FallDuration));
        ServerUpgradeSpec.RequireNotNegative(Cost, nameof(Cost));

        return new MagicStageSpec
        {
            Name = Name,
            BaseDamage = BaseDamage,
            Radius = Radius,
            Cooldown = Cooldown,
            FallDuration = FallDuration,
            Cost = Cost,
        };
    }
}

[Preserve]
public class ServerRepeatUpgrade
{
    [JsonProperty("first_cost", Required = Required.Always)] public double FirstCost;
    [JsonProperty("cost_growth", Required = Required.Always)] public double CostGrowth;
    [JsonProperty("effect_growth", Required = Required.Always)] public double EffectGrowth;

    public RepeatUpgradeSpec ToSpec()
    {
        ServerUpgradeSpec.RequireNotNegative(FirstCost, nameof(FirstCost));
        ServerUpgradeSpec.RequirePositive(CostGrowth, nameof(CostGrowth));
        ServerUpgradeSpec.RequirePositive(EffectGrowth, nameof(EffectGrowth));

        return new RepeatUpgradeSpec
        {
            FirstCost = FirstCost,
            CostGrowth = CostGrowth,
            EffectGrowth = EffectGrowth,
        };
    }
}

[Preserve]
public class ServerCompanion
{
    [JsonProperty("type", Required = Required.Always)] public string Type;
    [JsonProperty("unlock_jam", Required = Required.Always)] public double UnlockJam;
    [JsonProperty("first_attack_delay", Required = Required.Always)] public float FirstAttackDelay;
    [JsonProperty("first_cost", Required = Required.Always)] public double FirstCost;
    [JsonProperty("cost_growth", Required = Required.Always)] public double CostGrowth;
    [JsonProperty("base_damage", Required = Required.Always)] public double BaseDamage;
    [JsonProperty("damage_growth", Required = Required.Always)] public double DamageGrowth;
    [JsonProperty("base_range", Required = Required.Always)] public float BaseRange;
    [JsonProperty("range_step", Required = Required.Always)] public float RangeStep;
    [JsonProperty("max_range", Required = Required.Always)] public float MaxRange;
    [JsonProperty("base_period", Required = Required.Always)] public float BasePeriod;
    [JsonProperty("period_growth", Required = Required.Always)] public double PeriodGrowth;
    [JsonProperty("min_period", Required = Required.Always)] public float MinPeriod;
    [JsonProperty("attack_duration", Required = Required.Always)] public float AttackDuration;

    public CompanionSpec ToSpec()
    {
        ServerUpgradeSpec.RequireNotNegative(UnlockJam, nameof(UnlockJam));
        ServerUpgradeSpec.RequireNotNegative(FirstAttackDelay, nameof(FirstAttackDelay));
        ServerUpgradeSpec.RequireNotNegative(FirstCost, nameof(FirstCost));
        ServerUpgradeSpec.RequirePositive(CostGrowth, nameof(CostGrowth));
        ServerUpgradeSpec.RequirePositive(BaseDamage, nameof(BaseDamage));
        ServerUpgradeSpec.RequirePositive(DamageGrowth, nameof(DamageGrowth));
        ServerUpgradeSpec.RequirePositive(BaseRange, nameof(BaseRange));
        ServerUpgradeSpec.RequireNotNegative(RangeStep, nameof(RangeStep));
        ServerUpgradeSpec.RequirePositive(MaxRange, nameof(MaxRange));
        ServerUpgradeSpec.RequirePositive(BasePeriod, nameof(BasePeriod));
        ServerUpgradeSpec.RequirePositive(PeriodGrowth, nameof(PeriodGrowth));
        ServerUpgradeSpec.RequirePositive(MinPeriod, nameof(MinPeriod));
        ServerUpgradeSpec.RequirePositive(AttackDuration, nameof(AttackDuration));

        return new CompanionSpec
        {
            // Enum.Parse는 "3" 같은 숫자나 동료가 아닌 종류도 받으므로 직접 고른다.
            Type = Type switch
            {
                "Archer" => UpgradeType.Archer,
                "Warrior" => UpgradeType.Warrior,
                _ => throw new ArgumentException($"모르는 동료다. type={Type}"),
            },
            UnlockJam = UnlockJam,
            FirstAttackDelay = FirstAttackDelay,
            FirstCost = FirstCost,
            CostGrowth = CostGrowth,
            BaseDamage = BaseDamage,
            DamageGrowth = DamageGrowth,
            BaseRange = BaseRange,
            RangeStep = RangeStep,
            MaxRange = MaxRange,
            BasePeriod = BasePeriod,
            PeriodGrowth = PeriodGrowth,
            MinPeriod = MinPeriod,
            AttackDuration = AttackDuration,
        };
    }
}
