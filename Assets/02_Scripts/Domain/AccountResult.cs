/// <summary>
/// 가입과 로그인의 결과.
/// </summary>
public enum AccountResult
{
    Success,
    EmptyField,
    InvalidEmail,

    // 아래 셋은 가입에서만 나온다.
    InvalidPasswordLength,
    PasswordMismatch,
    EmailTaken,

    /// <summary>
    /// 없는 이메일이거나 비밀번호가 틀렸다. 둘 중 무엇인지는 알려 주지 않는다.
    /// </summary>
    WrongCredentials,

    /// <summary>
    /// 계정 정보나 데이터를 읽거나 쓰지 못했다.
    /// </summary>
    Failed,
}
