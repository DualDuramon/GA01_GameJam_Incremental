using System.Text.RegularExpressions;

/// <summary>
/// 이메일과 비밀번호의 입력 규칙.
/// </summary>
public static class AccountRule
{
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 64;

    // 이름@도메인.xx 형식만 본다. 실제로 있는 주소인지는 확인하지 않는다.
    private static readonly Regex EmailPattern = new(@"^[^@\s]+@([^@\s.]+\.)+[^@\s.]{2,}\z");

    /// <summary>
    /// 앞뒤 공백을 빼고 소문자로 바꾼다. 같은 계정인지는 이 결과로 비교한다.
    /// </summary>
    public static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }

    public static bool IsValidEmail(string normalizedEmail)
    {
        return EmailPattern.IsMatch(normalizedEmail);
    }

    public static bool IsValidPasswordLength(string password)
    {
        return password.Length >= MinPasswordLength && password.Length <= MaxPasswordLength;
    }
}
