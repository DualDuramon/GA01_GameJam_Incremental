using System;
using System.Threading;
using Cysharp.Threading.Tasks;

/// <summary>
/// 저장 테스트가 함께 쓰는 가짜 저장소 묶음. 디스크 대신 메모리에 두고, 읽기와 쓰기의 실패를 흉내 낸다.
/// Create로 새 PlayerData를 만들면 게임을 다시 켠 것과 같다.
/// </summary>
public sealed class PlayerDataFakes
{
    public readonly FakeCurrencyRepository Currency = new();
    public readonly FakeUpgradeRepository Upgrade = new();
    public readonly FakeProgressRepository Progress = new();
    public readonly FakeSaveStore Store = new();

    public PlayerData Create()
    {
        return new PlayerData(Currency, Upgrade, Progress, Store);
    }

    public PlayerData CreateLoaded()
    {
        PlayerData data = Create();
        data.LoadAsync(CancellationToken.None).GetAwaiter().GetResult();
        return data;
    }

    public sealed class FakeCurrencyRepository : ICurrencyRepository
    {
        public bool CanLoad = true;
        public bool CanSave = true;
        public Exception LoadException;
        public double Experience;
        public double Jam;

        public UniTask<Wallet> LoadAsync(CancellationToken cancellationToken)
        {
            if (LoadException != null)
                return UniTask.FromException<Wallet>(LoadException);

            return UniTask.FromResult(CanLoad ? new Wallet(new Experience(Experience), Jam) : null);
        }

        public bool Save(Wallet wallet)
        {
            if (!CanSave)
                return false;

            Experience = wallet.Experience.Add(wallet.PendingExperience).Amount;
            Jam = wallet.Jam;
            return true;
        }
    }

    public sealed class FakeUpgradeRepository : IUpgradeRepository
    {
        public bool CanLoad = true;
        public bool CanSave = true;
        public int DamageLevel = 1;

        public UpgradeSpec LoadSpec()
        {
            return UpgradeSpecTests.CreateSpec();
        }

        public UniTask<UpgradeLevels> LoadLevelsAsync(CancellationToken cancellationToken)
        {
            if (!CanLoad)
                return UniTask.FromResult<UpgradeLevels>(null);

            var levels = new UpgradeLevels();

            for (int level = 1; level < DamageLevel; level++)
            {
                levels.Increase(UpgradeType.Damage);
            }

            return UniTask.FromResult(levels);
        }

        public bool SaveLevels(UpgradeLevels levels)
        {
            if (!CanSave)
                return false;

            DamageLevel = levels.Damage;
            return true;
        }
    }

    public sealed class FakeProgressRepository : IProgressRepository
    {
        public bool CanLoad = true;
        public bool CanSave = true;
        public int Stage = 1;
        public DateTime RecoveryEndUtc;
        public bool IsInBossBattle;

        public UniTask<PlayerProgress> LoadAsync(CancellationToken cancellationToken)
        {
            return UniTask.FromResult(
                CanLoad ? new PlayerProgress(Stage, RecoveryEndUtc, IsInBossBattle) : null);
        }

        public bool Save(PlayerProgress progress)
        {
            if (!CanSave)
                return false;

            Stage = progress.Stage;
            RecoveryEndUtc = progress.RecoveryEndUtc;
            IsInBossBattle = progress.IsInBossBattle;
            return true;
        }
    }

    public sealed class FakeSaveStore : ISaveStore
    {
        public bool CanCommit = true;

        public int CommitCount { get; private set; }
        public int BackUpCount { get; private set; }

        public bool Commit()
        {
            CommitCount++;
            return CanCommit;
        }

        public void BackUpOriginals()
        {
            BackUpCount++;
        }
    }
}
