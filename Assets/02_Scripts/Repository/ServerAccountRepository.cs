using System.Threading;
using Cysharp.Threading.Tasks;

/// <summary>
/// 서버에 가입과 로그인을 요청한다. 게임이 구분하지 않는 실패는 예외를 그대로 던진다.
/// </summary>
public class ServerAccountRepository : IAccountRepository
{
    private readonly ServerClient _client;

    public ServerAccountRepository(ServerClient client)
    {
        _client = client;
    }

    public async UniTask<AccountResult> SignUpAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        try
        {
            await _client.WaitUntilReadyAsync(cancellationToken);

            await _client.PostAsync<SignUpResponse>(
                "/auth/signup",
                new AccountRequest { Email = email, Password = password },
                cancellationToken);

            return AccountResult.Success;
        }
        catch (ServerException exception) when (TryGetResult(exception.Code, out AccountResult result))
        {
            return result;
        }
    }

    /// <summary>
    /// 받은 토큰은 ServerClient에 넣어, 이어서 데이터를 불러올 때 쓴다.
    /// </summary>
    public async UniTask<(AccountResult Result, string AccountId)> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        try
        {
            await _client.WaitUntilReadyAsync(cancellationToken);

            LoginResponse response = await _client.PostAsync<LoginResponse>(
                "/auth/login",
                new AccountRequest { Email = email, Password = password },
                cancellationToken);

            _client.SetTokens(response);
            return (AccountResult.Success, response.AccountId);
        }
        catch (ServerException exception) when (TryGetResult(exception.Code, out AccountResult result))
        {
            return (result, null);
        }
    }

    private static bool TryGetResult(string code, out AccountResult result)
    {
        result = code switch
        {
            ServerErrorCode.EmptyField => AccountResult.EmptyField,
            ServerErrorCode.InvalidEmail => AccountResult.InvalidEmail,
            ServerErrorCode.InvalidPasswordLength => AccountResult.InvalidPasswordLength,
            ServerErrorCode.EmailTaken => AccountResult.EmailTaken,
            ServerErrorCode.InvalidCredentials => AccountResult.WrongCredentials,
            _ => AccountResult.Failed,
        };

        return result != AccountResult.Failed;
    }
}
