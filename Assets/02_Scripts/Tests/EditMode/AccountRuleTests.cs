using NUnit.Framework;

/// <summary>
/// 이메일의 정리와 형식, 비밀번호 길이의 경계를 확인한다.
/// </summary>
public class AccountRuleTests
{
    [TestCase("a@b.com", "a@b.com")]
    [TestCase("A@B.Com", "a@b.com")]
    [TestCase("  a@b.com \t", "a@b.com")]
    [TestCase("   ", "")]
    public void NormalizeEmail_TrimsAndLowers(string email, string expected)
    {
        Assert.That(AccountRule.NormalizeEmail(email), Is.EqualTo(expected));
    }

    [TestCase("a@b.com", true)]
    [TestCase("first.last+tag@mail.b.co", true)]
    [TestCase("한글@도메인.한국", true)]
    [TestCase("ab.com", false)]
    [TestCase("a@b", false)]
    [TestCase("a@b.c", false)]
    [TestCase("a@.com", false)]
    [TestCase("a@b..com", false)]
    [TestCase("a@b.com.", false)]
    [TestCase("@b.com", false)]
    [TestCase("a@b@c.com", false)]
    [TestCase("a b@c.com", false)]
    [TestCase("a@b.com\n", false)]
    public void IsValidEmail_ChecksFormatOnly(string email, bool expected)
    {
        Assert.That(AccountRule.IsValidEmail(email), Is.EqualTo(expected));
    }

    [TestCase(7, false)]
    [TestCase(8, true)]
    [TestCase(64, true)]
    [TestCase(65, false)]
    public void IsValidPasswordLength_CountsSpaces(int length, bool expected)
    {
        Assert.That(AccountRule.IsValidPasswordLength(new string(' ', length)), Is.EqualTo(expected));
    }
}
