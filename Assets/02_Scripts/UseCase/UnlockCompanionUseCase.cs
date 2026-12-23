/// <summary>
/// Jam으로 동료를 해금하는 일 한 번을 처리한다. 비용을 치렀을 때만 레벨을 0에서 1로 올리고 저장을 요청한다.
/// </summary>
public class UnlockCompanionUseCase
{
    private const int LockedLevel = 0;

    private readonly UpgradeSpec _spec;
    private readonly UpgradeLevels _levels;
    private readonly Wallet _wallet;
    private readonly IUpgradeRepository _repository;

    public UnlockCompanionUseCase(
        UpgradeSpec spec,
        UpgradeLevels levels,
        Wallet wallet,
        IUpgradeRepository repository)
    {
        _spec = spec;
        _levels = levels;
        _wallet = wallet;
        _repository = repository;
    }

    /// <summary>
    /// 동료가 아니거나, 이미 해금했거나, Jam이 부족하면 아무것도 바꾸지 않고 false를 돌려준다.
    /// </summary>
    public bool Execute(UpgradeType type)
    {
        if (!_spec.TryGetCompanion(type, out CompanionSpec companion) || _levels.GetLevel(type) != LockedLevel)
            return false;

        if (!_wallet.TrySpendJam(companion.UnlockJam))
            return false;

        _levels.Increase(type);
        _repository.SaveLevels(_levels);
        return true;
    }
}
