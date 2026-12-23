using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine.Scripting;

/// <summary>
/// 서버와 주고받는 플레이어 데이터. 하나라도 빠졌으면 읽을 때 예외가 난다.
/// 처음 값으로 채우면 다음 저장이 기존 진행을 덮어쓰기 때문이다.
/// </summary>
[Preserve]
public class ServerPlayerData
{
    [JsonProperty("currency", Required = Required.Always)] public ServerCurrency Currency;
    [JsonProperty("upgrades", Required = Required.Always)] public ServerUpgrades Upgrades;
    [JsonProperty("progress", Required = Required.Always)] public ServerProgress Progress;
}

/// <summary>
/// 불러오기의 응답. 서버 시각은 저장할 때 보내지 않는다.
/// </summary>
[Preserve]
public class ServerPlayerDataResponse : ServerPlayerData
{
    [JsonProperty("server_time", Required = Required.Always)] public DateTime ServerTime;
}

[Preserve]
public class ServerCurrency
{
    [JsonProperty("experience", Required = Required.Always)] public double Experience;
    [JsonProperty("jam", Required = Required.Always)] public double Jam;

    /// <summary>
    /// 아직 도착하지 않은 경험치까지 더한다.
    /// </summary>
    public static ServerCurrency From(Wallet wallet)
    {
        return new ServerCurrency
        {
            Experience = wallet.Experience.Add(wallet.PendingExperience).Amount,
            Jam = wallet.Jam,
        };
    }

    /// <summary>
    /// 음수이거나 유한하지 않으면 예외를 던진다.
    /// </summary>
    public Wallet ToWallet()
    {
        return new Wallet(new Experience(Experience), Jam);
    }
}

/// <summary>
/// JSON 이름은 UpgradeType의 이름과 같다. 다섯 종류가 모두 있어야 한다.
/// </summary>
[Preserve]
public class ServerUpgrades
{
    [JsonProperty(Required = Required.Always)] public int MagicStage;
    [JsonProperty(Required = Required.Always)] public int Damage;
    [JsonProperty(Required = Required.Always)] public int SpellBook;
    [JsonProperty(Required = Required.Always)] public int Archer;
    [JsonProperty(Required = Required.Always)] public int Warrior;

    public static ServerUpgrades From(UpgradeLevels levels)
    {
        return new ServerUpgrades
        {
            MagicStage = levels.MagicStage,
            Damage = levels.Damage,
            SpellBook = levels.SpellBook,
            Archer = levels.GetLevel(UpgradeType.Archer),
            Warrior = levels.GetLevel(UpgradeType.Warrior),
        };
    }

    /// <summary>
    /// 시작 레벨보다 낮거나 마법 단계가 최대치를 넘으면 예외를 던진다.
    /// </summary>
    public UpgradeLevels ToLevels(int maxMagicStage)
    {
        var levels = new Dictionary<UpgradeType, int>
        {
            { UpgradeType.MagicStage, MagicStage },
            { UpgradeType.Damage, Damage },
            { UpgradeType.SpellBook, SpellBook },
            { UpgradeType.Archer, Archer },
            { UpgradeType.Warrior, Warrior },
        };

        var startLevels = new UpgradeLevels();

        foreach (KeyValuePair<UpgradeType, int> pair in levels)
        {
            if (pair.Value < startLevels.GetLevel(pair.Key))
            {
                throw new ArgumentOutOfRangeException(pair.Key.ToString(), pair.Value, "시작 레벨보다 낮다.");
            }
        }

        if (MagicStage > maxMagicStage)
        {
            throw new ArgumentOutOfRangeException(nameof(MagicStage), MagicStage, "마법 단계가 최대치보다 높다.");
        }

        return new UpgradeLevels(levels);
    }
}

[Preserve]
public class ServerProgress
{
    [JsonProperty("stage", Required = Required.Always)] public int Stage;

    // 회복한 적이 없으면 null이다. 항목 자체는 있어야 한다.
    [JsonProperty("recovery_end_at", Required = Required.AllowNull)] public DateTime? RecoveryEndAt;
    [JsonProperty("is_in_boss_battle", Required = Required.Always)] public bool IsInBossBattle;

    public static ServerProgress From(PlayerProgress progress)
    {
        return new ServerProgress
        {
            Stage = progress.Stage,
            RecoveryEndAt = progress.RecoveryEndUtc == DateTime.MinValue ? null : progress.RecoveryEndUtc,
            IsInBossBattle = progress.IsInBossBattle,
        };
    }

    /// <summary>
    /// 성장 단계가 1보다 작으면 예외를 던진다.
    /// </summary>
    public PlayerProgress ToProgress()
    {
        return new PlayerProgress(Stage, RecoveryEndAt ?? DateTime.MinValue, IsInBossBattle);
    }
}
