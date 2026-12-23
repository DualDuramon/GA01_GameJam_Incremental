using System;
using System.Threading;
using Cysharp.Threading.Tasks;

/// <summary>
/// 입력을 검사하고 로그인한 뒤, 그 계정의 데이터까지 다 읽어야 성공을 알린다.
/// </summary>
public class LoginUseCase
{
    private readonly IAccountRepository _accountRepository;
    private readonly Func<string, PlayerData> _createPlayerData;

    /// <param name="createPlayerData">계정 ID로 아직 불러오지 않은 데이터를 만든다.</param>
    public LoginUseCase(IAccountRepository accountRepository, Func<string, PlayerData> createPlayerData)
    {
        _accountRepository = accountRepository;
        _createPlayerData = createPlayerData;
    }

    /// <summary>
    /// 데이터는 성공했을 때만 있다. 데이터를 읽지 못하면 저장소의 예외를 그대로 던진다.
    /// </summary>
    public async UniTask<(AccountResult Result, PlayerData PlayerData)> ExecuteAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        string normalizedEmail = AccountRule.NormalizeEmail(email);

        if (normalizedEmail.Length == 0 || password.Length == 0)
            return (AccountResult.EmptyField, null);

        if (!AccountRule.IsValidEmail(normalizedEmail))
            return (AccountResult.InvalidEmail, null);

        (AccountResult result, string accountId) =
            await _accountRepository.LoginAsync(normalizedEmail, password, cancellationToken);

        if (result != AccountResult.Success)
            return (result, null);

        PlayerData playerData = _createPlayerData(accountId);
        await playerData.LoadAsync(cancellationToken);
        return (AccountResult.Success, playerData);
    }
}
