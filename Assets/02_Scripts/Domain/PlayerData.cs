using System.Threading;
using Cysharp.Threading.Tasks;

/// <summary>
/// 플레이어의 재화, 강화, 진행을 묶어 불러오고 함께 저장한다. 언제 저장하는지는 모른다.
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
    /// 재화가 바뀐 뒤 아직 저장하지 않았다. 저장에 실패해도 남아 있어 다음에 다시 저장한다.
    /// </summary>
    public bool HasUnsavedChanges { get; private set; }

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

        Wallet.ExperienceChanged += _ => HasUnsavedChanges = true;
        Wallet.JamChanged += _ => HasUnsavedChanges = true;
    }

    /// <summary>
    /// 셋을 모두 썼을 때만 기록한다. 저장하지 못했으면 false를 돌려준다.
    /// </summary>
    public bool Save()
    {
        bool isSaved = _currencyRepository.Save(Wallet)
            && _upgradeRepository.SaveLevels(Levels)
            && _progressRepository.Save(Progress)
            && _saveStore.Commit();

        HasUnsavedChanges = !isSaved;
        return isSaved;
    }
}
