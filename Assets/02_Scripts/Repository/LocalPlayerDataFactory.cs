/// <summary>
/// 에디터에서 게임 씬을 바로 실행할 때 쓴다. 계정 ID로 로컬 저장소들을 묶어 PlayerData를 만든다. 불러오기는 만든 쪽이 한다.
/// </summary>
public class LocalPlayerDataFactory
{
    private readonly UpgradeSpecData _upgradeSpecData;

    public LocalPlayerDataFactory(UpgradeSpecData upgradeSpecData)
    {
        _upgradeSpecData = upgradeSpecData;
    }

    public PlayerData Create(string accountId)
    {
        var store = new PlayerPrefsStore(accountId);

        return new PlayerData(
            new LocalCurrencyRepository(store),
            new LocalUpgradeRepository(store, _upgradeSpecData),
            new LocalProgressRepository(store),
            store);
    }
}
