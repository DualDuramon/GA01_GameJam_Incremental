using System;

/// <summary>
/// 강화 레벨의 원본. 모두 1에서 시작하고, 내리는 방법은 없다.
/// 비용과 최대치는 모르므로 구매를 처리하는 UseCase만 레벨을 올린다.
/// </summary>
public class UpgradeLevels
{
    private const int StartLevel = 1;

    public int MagicStage { get; private set; } = StartLevel;
    public int Damage { get; private set; } = StartLevel;
    public int SpellBook { get; private set; } = StartLevel;

    public int GetLevel(UpgradeType type)
    {
        switch (type)
        {
            case UpgradeType.MagicStage: return MagicStage;
            case UpgradeType.Damage: return Damage;
            case UpgradeType.SpellBook: return SpellBook;
            default: throw new ArgumentOutOfRangeException(nameof(type), type, null);
        }
    }

    public void Increase(UpgradeType type)
    {
        switch (type)
        {
            case UpgradeType.MagicStage:
                MagicStage++;
                break;
            case UpgradeType.Damage:
                Damage++;
                break;
            case UpgradeType.SpellBook:
                SpellBook++;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(type), type, null);
        }
    }
}
