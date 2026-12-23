using System;

/// <summary>
/// 강화 기획 데이터와 비용·효과 계산. 에셋에 저장하고 서버 응답에서 옮겨 담도록 필드를 public으로 연다.
/// 실행 중에는 값을 바꾸지 않는다.
/// </summary>
[Serializable]
public class UpgradeSpec
{
    // 1단계부터 순서대로 담는다. 목록의 길이가 마법의 최대 단계다.
    public MagicStageSpec[] MagicStages;
    public RepeatUpgradeSpec Damage;
    public RepeatUpgradeSpec SpellBook;
    public CompanionSpec[] Companions;

    /// <summary>
    /// 최대치가 있는 강화는 마법 단계뿐이다.
    /// </summary>
    public bool IsMaxLevel(UpgradeType type, int level)
    {
        return type == UpgradeType.MagicStage && level >= MagicStages.Length;
    }

    /// <summary>
    /// 현재 레벨에서 다음 레벨로 올라가는 비용. 최대치이거나 해금하지 않은 동료이면 false를 돌려준다.
    /// </summary>
    public bool TryGetNextCost(UpgradeType type, int level, out Experience cost)
    {
        cost = Experience.Zero;

        if (IsMaxLevel(type, level))
            return false;

        switch (type)
        {
            case UpgradeType.MagicStage:
                cost = new Experience(GetMagicStage(level + 1).Cost);
                break;
            case UpgradeType.Damage:
                cost = Damage.GetNextCost(level);
                break;
            case UpgradeType.SpellBook:
                cost = SpellBook.GetNextCost(level);
                break;
            default:
                if (!TryGetCompanion(type, out CompanionSpec companion))
                    throw new ArgumentOutOfRangeException(nameof(type), type, null);

                // 레벨 0은 경험치가 아니라 Jam으로 해금한다.
                if (level == 0)
                    return false;

                cost = companion.GetNextCost(level);
                break;
        }

        return true;
    }

    /// <summary>
    /// 동료가 아닌 종류이면 false를 돌려준다.
    /// </summary>
    public bool TryGetCompanion(UpgradeType type, out CompanionSpec companion)
    {
        companion = Array.Find(Companions, candidate => candidate.Type == type);
        return companion != null;
    }

    public MagicStageSpec GetMagicStage(int stage)
    {
        return MagicStages[stage - 1];
    }

    /// <summary>
    /// 피해량 강화까지 적용한 실제 피해. 올림한 정수다.
    /// </summary>
    public double GetDamage(int stage, int damageLevel)
    {
        return Rounding.Ceil(GetMagicStage(stage).BaseDamage * Damage.GetEffect(damageLevel));
    }

    public double GetExperienceMultiplier(int spellBookLevel)
    {
        return SpellBook.GetEffect(spellBookLevel);
    }
}

/// <summary>
/// 마법 한 단계의 스펙. 단계가 오르면 이전 값에 더하지 않고 이 값으로 교체한다.
/// </summary>
[Serializable]
public class MagicStageSpec
{
    public string Name;
    public double BaseDamage;
    public float Radius;
    public float Cooldown;
    public float FallDuration;

    // 바로 앞 단계에서 이 단계로 올라가는 비용. 1단계는 쓰지 않는다.
    public double Cost;
}

/// <summary>
/// 상한 없이 반복해서 사는 강화의 스펙. 효과는 1에서 시작하는 배율이다.
/// </summary>
[Serializable]
public class RepeatUpgradeSpec
{
    public double FirstCost;
    public double CostGrowth;
    public double EffectGrowth;

    /// <summary>
    /// 올림한 이전 비용에 곱하지 않고 매번 첫 비용부터 계산한다.
    /// </summary>
    public Experience GetNextCost(int level)
    {
        return new Experience(Rounding.Ceil(FirstCost * Math.Pow(CostGrowth, level - 1)));
    }

    public double GetEffect(int level)
    {
        return Math.Pow(EffectGrowth, level - 1);
    }
}
