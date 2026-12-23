using System.Threading;
using Cysharp.Threading.Tasks;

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

    public UniTask<Wallet> LoadAsync(CancellationToken cancellationToken)
    {
        if (!_store.TryRead(_store.CurrencyKey, out CurrencySaveData data)
            || !IsValid(data.Experience)
            || !IsValid(data.Jam))
        {
            return UniTask.FromResult<Wallet>(null);
        }

        return UniTask.FromResult(new Wallet(new Experience(data.Experience), data.Jam));
    }

    public bool Save(Wallet wallet)
    {
        var data = new CurrencySaveData
        {
            Experience = wallet.Experience.Add(wallet.PendingExperience).Amount,
            Jam = wallet.Jam,
        };

        return _store.Write(_store.CurrencyKey, data);
    }

    private static bool IsValid(double amount)
    {
        return amount >= 0d && !double.IsInfinity(amount);
    }
}
