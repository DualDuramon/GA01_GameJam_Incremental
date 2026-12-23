using System.Threading;
using Cysharp.Threading.Tasks;

/// <summary>
/// 플레이어의 재화, 강화, 진행을 묶어 불러오고 함께 저장한다. 언제 보낼지는 SaveScheduler가 정한다.
/// </summary>
public class PlayerData
{
    private readonly ICurrencyRepository _currencyRepository;
    private readonly IUpgradeRepository _upgradeRepository;
    private readonly IProgressRepository _progressRepository;
    private readonly ISaveStore _saveStore;

    public UpgradeSpec Spec { get; private set; }
    public Wallet Wallet { get; private set; }
    public UpgradeLevels Levels { get; private set; }
    public PlayerProgress Progress { get; private set; }

    /// <summary>
    /// 저장을 보내는 쪽이 지금 보낼지 묻고 결과를 알려 준다.
    /// </summary>
    public SaveScheduler SaveScheduler { get; } = new();

    public PlayerData(
        ICurrencyRepository currencyRepository,
        IUpgradeRepository upgradeRepository,
        IProgressRepository progressRepository,
        ISaveStore saveStore)
    {
        _currencyRepository = currencyRepository;
        _upgradeRepository = upgradeRepository;
        _progressRepository = progressRepository;
        _saveStore = saveStore;
    }

    /// <summary>
    /// 하나라도 없거나 손상되었으면 원본을 남기고 모두 처음 상태로 시작한다. 한 번만 부른다.
    /// 저장소가 던진 예외는 그대로 던진다. 처음 상태로 시작하면 남아 있는 진행을 덮어쓰기 때문이다.
    /// </summary>
    public async UniTask LoadAsync(CancellationToken cancellationToken)
    {
        await _saveStore.FetchAsync(cancellationToken);

        Wallet wallet = await _currencyRepository.LoadAsync(cancellationToken);
        UpgradeLevels levels = await _upgradeRepository.LoadLevelsAsync(cancellationToken);
        PlayerProgress progress = await _progressRepository.LoadAsync(cancellationToken);

        Spec = _upgradeRepository.LoadSpec();

        if (wallet != null && levels != null && progress != null)
        {
            Wallet = wallet;
            Levels = levels;
            Progress = progress;
        }
        else
        {
            _saveStore.BackUpOriginals();
            Wallet = new Wallet();
            Levels = new UpgradeLevels();
            Progress = new PlayerProgress();
        }

        Wallet.ExperienceChanged += _ => SaveScheduler.MarkChanged();
        Wallet.JamChanged += _ => SaveScheduler.MarkChanged();
    }

    /// <summary>
    /// 요청만 남기고 바로 끝난다. 아직 저장된 것이 아니다.
    /// </summary>
    public void RequestSave(SaveTiming timing)
    {
        SaveScheduler.Request(timing);
    }

    /// <summary>
    /// 부른 순간의 값을 보낸다. 셋을 모두 썼을 때만 기록한다.
    /// </summary>
    public async UniTask<SaveResult> SaveAsync(CancellationToken cancellationToken)
    {
        bool isWritten = _currencyRepository.Save(Wallet)
            && _upgradeRepository.SaveLevels(Levels)
            && _progressRepository.Save(Progress);

        return isWritten ? await _saveStore.CommitAsync(cancellationToken) : SaveResult.Failed;
    }
}
