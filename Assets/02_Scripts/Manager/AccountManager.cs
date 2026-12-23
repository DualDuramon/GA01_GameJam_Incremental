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

    private SignUpUseCase _signUpUseCase;
    private LoginUseCase _loginUseCase;

    private void Awake()
    {
        LoginSession.PlayerData = null;

        var accountRepository = new LocalAccountRepository(new PlayerPrefsStore());
        _signUpUseCase = new SignUpUseCase(accountRepository);
        _loginUseCase = new LoginUseCase(
            accountRepository,
            new LocalPlayerDataFactory(_upgradeSpecData).Create);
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
            return result;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Debug.LogException(exception, this);
            return AccountResult.Failed;
        }
    }
}
