/// <summary>
/// 강화 구매 한 번을 처리한다. 비용을 치렀을 때만 레벨을 올리고 저장을 요청한다.
/// </summary>
public class PurchaseUpgradeUseCase
{
    private readonly UpgradeSpec _spec;
    private readonly PlayerData _playerData;

    public PurchaseUpgradeUseCase(UpgradeSpec spec, PlayerData playerData)
    {
        _spec = spec;
        _playerData = playerData;
    }

    /// <summary>
    /// 최대치이거나 경험치가 부족하면 아무것도 바꾸지 않고 false를 돌려준다.
    /// </summary>
    public bool Execute(UpgradeType type)
    {
        if (!_spec.TryGetNextCost(type, _playerData.Levels.GetLevel(type), out Experience cost))
            return false;

        if (!_playerData.Wallet.TrySpend(cost))
            return false;

        _playerData.Levels.Increase(type);
        _playerData.RequestSave(SaveTiming.Batched);
        return true;
    }
}
