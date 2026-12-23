using System;
using System.Threading;
using Cysharp.Threading.Tasks;

/// <summary>
/// 계정을 이 기기에 저장하고 비밀번호를 비교한다. 데이터를 나누는 용도이며 보안을 보장하지 않는다.
/// </summary>
public class LocalAccountRepository : IAccountRepository
{
    private const string KeyPrefix = "Account.";

    private readonly PlayerPrefsStore _store;

    public LocalAccountRepository(PlayerPrefsStore store)
    {
        _store = store;
    }

    public UniTask<AccountResult> SignUpAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        string key = KeyPrefix + email;

        // 읽지 못한 계정도 이미 있는 것이다. 덮어쓰지 않는다.
        if (_store.HasKey(key))
            return UniTask.FromResult(TryReadAccount(key, out _) ? AccountResult.EmailTaken : AccountResult.Failed);

        var account = new AccountSaveData
        {
            AccountId = Guid.NewGuid().ToString(),
            Password = password,
            CreatedUtc = DateTime.UtcNow,
        };

        if (_store.Write(key, account) && _store.Commit())
            return UniTask.FromResult(AccountResult.Success);

        // 남겨 두면 다음 저장이 등록에 실패한 계정까지 함께 기록한다.
        _store.Delete(key);
        return UniTask.FromResult(AccountResult.Failed);
    }

    public UniTask<(AccountResult Result, string AccountId)> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        string key = KeyPrefix + email;

        if (!_store.HasKey(key))
            return UniTask.FromResult((AccountResult.WrongCredentials, (string)null));

        if (!TryReadAccount(key, out AccountSaveData account))
            return UniTask.FromResult((AccountResult.Failed, (string)null));

        if (account.Password != password)
            return UniTask.FromResult((AccountResult.WrongCredentials, (string)null));

        return UniTask.FromResult((AccountResult.Success, account.AccountId));
    }

    private bool TryReadAccount(string key, out AccountSaveData account)
    {
        return _store.TryRead(key, out account)
            && !string.IsNullOrEmpty(account.AccountId)
            && !string.IsNullOrEmpty(account.Password);
    }
}
