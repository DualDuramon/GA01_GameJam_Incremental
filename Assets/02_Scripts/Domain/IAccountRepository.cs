using System.Threading;
using Cysharp.Threading.Tasks;

/// <summary>
/// 가입과 로그인을 요청한다. 이메일은 AccountRule로 정리한 뒤 넘긴다. 저장된 비밀번호는 돌려주지 않는다.
/// </summary>
public interface IAccountRepository
{
    /// <summary>
    /// Success, EmailTaken, Failed 중 하나를 돌려준다.
    /// </summary>
    UniTask<AccountResult> SignUpAsync(string email, string password, CancellationToken cancellationToken);

    /// <summary>
    /// Success, WrongCredentials, Failed 중 하나를 돌려준다. 계정 ID는 성공했을 때만 있다.
    /// </summary>
    UniTask<(AccountResult Result, string AccountId)> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken);
}
