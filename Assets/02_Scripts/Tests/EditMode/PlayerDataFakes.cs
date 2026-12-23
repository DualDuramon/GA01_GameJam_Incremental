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

    // 저장끼리 영향을 주지 않도록 넉넉히 띄운다.
    private const double SaveGap = 100d;

    private double _lastSaveTime;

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

    /// <summary>
    /// 저장까지 마쳐 남은 요청이 없는 상태로 만든다. 이 뒤의 요청이 얼마나 급한지 볼 수 있다.
    /// </summary>
    public PlayerData CreateSaved()
    {
        PlayerData data = CreateLoaded();
        data.RequestSave(SaveTiming.Batched);
        Save(data);
        return data;
    }

    /// <summary>
    /// 저장할 때가 되어 보낸 것과 같다.
    /// </summary>
    public SaveResult Save(PlayerData data)
    {
        _lastSaveTime += SaveGap;
        data.SaveScheduler.OnSendStarted(_lastSaveTime);
        SaveResult result = data.SaveAsync(CancellationToken.None).GetAwaiter().GetResult();
        data.SaveScheduler.OnSendFinished(result, _lastSaveTime);
        return result;
    }

    /// <summary>
    /// CreateSaved로 만든 뒤 남은 저장 요청. 요청이 없으면 null이다. 묶음 저장을 보낸 직후라야 구분할 수 있다.
    /// </summary>
    public SaveTiming? GetRequestedTiming(PlayerData data)
    {
        if (data.SaveScheduler.ShouldSend(_lastSaveTime + 0.5))
            return SaveTiming.Immediate;

        return data.SaveScheduler.ShouldSend(_lastSaveTime + 1d) ? SaveTiming.Batched : null;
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
        public SaveResult CommitResult = SaveResult.Saved;
        public Exception FetchException;

        public int CommitCount { get; private set; }
        public int BackUpCount { get; private set; }

        public UniTask FetchAsync(CancellationToken cancellationToken)
        {
            return FetchException != null ? UniTask.FromException(FetchException) : UniTask.CompletedTask;
        }

        public UniTask<SaveResult> CommitAsync(CancellationToken cancellationToken)
        {
            CommitCount++;
            return UniTask.FromResult(CommitResult);
        }

        public void BackUpOriginals()
        {
            BackUpCount++;
        }
    }
}
