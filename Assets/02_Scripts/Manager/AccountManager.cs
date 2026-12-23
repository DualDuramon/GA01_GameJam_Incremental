using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

/// <summary>
/// 로그인 씬에서 가입과 로그인을 맡는다. 로그인에 성공하면 그 계정의 데이터를 LoginSession에 담는다.
/// 이 씬이 열리면 로그아웃된 것으로 본다.
/// </summary>
public class AccountManager : MonoBehaviour
{
    [SerializeField] private UpgradeSpecData _upgradeSpecData;
    [Tooltip("서버 주소. 공개할 때는 https 주소로 바꾼다.")]
    [SerializeField] private string _serverUrl = "http://127.0.0.1:8000";

    private SignUpUseCase _signUpUseCase;
    private LoginUseCase _loginUseCase;
    private GameClock _clock;

    private void Awake()
    {
        LoginSession.PlayerData = null;
        LoginSession.Clock = null;

        // 서버 시각에는 데이터를 불러올 때 맞춘다.
        _clock = new GameClock(() => Time.realtimeSinceStartupAsDouble);

        // 이전 계정의 토큰이 남지 않도록 이 씬이 열릴 때마다 새로 만든다.
        var client = new ServerClient(_serverUrl);
        var accountRepository = new ServerAccountRepository(client);
        _signUpUseCase = new SignUpUseCase(accountRepository);

        // 계정은 토큰으로 구분하므로 계정 ID를 쓰지 않는다.
        _loginUseCase = new LoginUseCase(
            accountRepository,
            _ => CreatePlayerData(new ServerPlayerDataRepository(client, _clock, _upgradeSpecData)));
    }

    /// <summary>
    /// 예외는 로그에 남기고 Failed로 바꾼다. 취소만 그대로 던진다.
    /// </summary>
    public async UniTask<AccountResult> SignUpAsync(
        string email,
        string password,
        string passwordConfirm,
        CancellationToken cancellationToken)
    {
        try
        {
            return await _signUpUseCase.ExecuteAsync(email, password, passwordConfirm, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Debug.LogException(exception, this);
            return AccountResult.Failed;
        }
    }

    /// <summary>
    /// 데이터까지 다 읽은 뒤에 성공을 돌려준다. 예외는 로그에 남기고 Failed로 바꾼다. 취소만 그대로 던진다.
    /// </summary>
    public async UniTask<AccountResult> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        try
        {
            (AccountResult result, PlayerData playerData) =
                await _loginUseCase.ExecuteAsync(email, password, cancellationToken);

            LoginSession.PlayerData = playerData;
            LoginSession.Clock = _clock;
            return result;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Debug.LogException(exception, this);
            return AccountResult.Failed;
        }
    }
    /// <summary>
    /// 저장소 하나가 재화, 강화, 진행을 모두 맡아 요청 하나로 주고받는다.
    /// </summary>
    private static PlayerData CreatePlayerData(ServerPlayerDataRepository repository)
    {
        return new PlayerData(repository, repository, repository, repository);
    }
}
