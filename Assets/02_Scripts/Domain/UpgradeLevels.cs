using System.Collections.Generic;

/// <summary>
/// 강화 레벨의 원본. 마법은 1에서, 동료는 0에서 시작한다. 레벨 0은 잠김이라는 뜻이다.
/// 내리는 방법은 없다. 비용과 최대치는 모르므로 구매와 해금을 처리하는 UseCase만 레벨을 올린다.
/// </summary>
public class UpgradeLevels
{
    private const int StartLevel = 1;

    private readonly Dictionary<UpgradeType, int> _levels = new()
    {
        { UpgradeType.MagicStage, StartLevel },
        { UpgradeType.Damage, StartLevel },
        { UpgradeType.SpellBook, StartLevel },
    };

    public UpgradeLevels()
    {
    }

    /// <summary>
    /// 저장된 레벨로 시작한다. 들어 있지 않은 종류는 시작 레벨이 된다.
    /// </summary>
    public UpgradeLevels(IReadOnlyDictionary<UpgradeType, int> savedLevels)
    {
        foreach (KeyValuePair<UpgradeType, int> saved in savedLevels)
        {
            _levels[saved.Key] = saved.Value;
        }
    }

    public int MagicStage => GetLevel(UpgradeType.MagicStage);
    public int Damage => GetLevel(UpgradeType.Damage);
    public int SpellBook => GetLevel(UpgradeType.SpellBook);

    /// <summary>
    /// 아직 해금하지 않은 종류는 0이다.
    /// </summary>
    public int GetLevel(UpgradeType type)
    {
        return _levels.GetValueOrDefault(type);
    }

    public void Increase(UpgradeType type)
    {
        _levels[type] = GetLevel(type) + 1;
    }
}
