using System.Threading;
using Cysharp.Threading.Tasks;

/// <summary>
/// 입력을 순서대로 검사해 처음 걸린 것을 알리고, 모두 통과하면 계정을 등록한다. 가입만으로 로그인되지는 않는다.
/// </summary>
public class SignUpUseCase
{
    private readonly IAccountRepository _accountRepository;

    public SignUpUseCase(IAccountRepository accountRepository)
    {
        _accountRepository = accountRepository;
    }

    public async UniTask<AccountResult> ExecuteAsync(
        string email,
        string password,
        string passwordConfirm,
        CancellationToken cancellationToken)
    {
        string normalizedEmail = AccountRule.NormalizeEmail(email);

        if (normalizedEmail.Length == 0 || password.Length == 0 || passwordConfirm.Length == 0)
            return AccountResult.EmptyField;

        if (!AccountRule.IsValidEmail(normalizedEmail))
            return AccountResult.InvalidEmail;

        if (!AccountRule.IsValidPasswordLength(password))
            return AccountResult.InvalidPasswordLength;

        if (password != passwordConfirm)
            return AccountResult.PasswordMismatch;

        return await _accountRepository.SignUpAsync(normalizedEmail, password, cancellationToken);
    }
}
