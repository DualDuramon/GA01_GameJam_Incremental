/// <summary>
/// 재화를 이 기기에 저장한다.
/// </summary>
public class LocalCurrencyRepository : ICurrencyRepository
{
    private readonly PlayerPrefsStore _store;

    public LocalCurrencyRepository(PlayerPrefsStore store)
    {
        _store = store;
    }

    public bool TryLoad(out Wallet wallet)
    {
        wallet = null;

        if (!_store.TryRead(PlayerPrefsStore.CurrencyKey, out CurrencySaveData data))
            return false;

        if (!IsValid(data.Experience) || !IsValid(data.Jam))
            return false;

        wallet = new Wallet(new Experience(data.Experience), data.Jam);
        return true;
    }

    public bool Save(Wallet wallet)
    {
        var data = new CurrencySaveData
        {
            Experience = wallet.Experience.Add(wallet.PendingExperience).Amount,
            Jam = wallet.Jam,
        };

        return _store.Write(PlayerPrefsStore.CurrencyKey, data);
    }

    private static bool IsValid(double amount)
    {
        return amount >= 0d && !double.IsInfinity(amount);
    }
}
