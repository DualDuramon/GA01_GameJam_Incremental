using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;

/// <summary>
/// 가입을 정해진 순서로 검사해 처음 걸린 것만 알리고, 통과한 입력만 저장소에 넘기는지 확인한다.
/// </summary>
public class SignUpUseCaseTests
{
    private const string Email = "a@b.com";
    private const string Password = "password";

    private FakeAccountRepository _repository;

    [SetUp]
    public void SetUp()
    {
        _repository = new FakeAccountRepository();
    }

    // 뒤의 규칙까지 함께 어긴 입력이다. 앞의 것이 나와야 한다.
    [TestCase("", "short", "other", AccountResult.EmptyField)]
    [TestCase("   ", Password, Password, AccountResult.EmptyField)]
    [TestCase("wrong", "", "other", AccountResult.EmptyField)]
    [TestCase("wrong", "short", "", AccountResult.EmptyField)]
    [TestCase("wrong", "short", "other", AccountResult.InvalidEmail)]
    [TestCase(Email, "short", "other", AccountResult.InvalidPasswordLength)]
    [TestCase(Email, Password, "Password", AccountResult.PasswordMismatch)]
    [TestCase(Email, Password, "password ", AccountResult.PasswordMismatch)]
    public void Execute_Invalid_ReturnsFirstProblem(
        string email,
        string password,
        string passwordConfirm,
        AccountResult expected)
    {
        _repository.Result = AccountResult.EmailTaken;

        Assert.That(SignUp(email, password, passwordConfirm), Is.EqualTo(expected));
        Assert.That(_repository.CallCount, Is.EqualTo(0));
    }

    [TestCase(AccountResult.Success)]
    [TestCase(AccountResult.EmailTaken)]
    [TestCase(AccountResult.Failed)]
    public void Execute_Valid_ReturnsRepositoryResult(AccountResult result)
    {
        _repository.Result = result;

        Assert.That(SignUp(Email, Password, Password), Is.EqualTo(result));
        Assert.That(_repository.CallCount, Is.EqualTo(1));
    }

    [Test]
    public void Execute_NormalizesEmail_AndKeepsPassword()
    {
        SignUp(" A@b.com ", "        ", "        ");

        Assert.That(_repository.LastEmail, Is.EqualTo(Email));
        Assert.That(_repository.LastPassword, Is.EqualTo("        "));
    }

    private AccountResult SignUp(string email, string password, string passwordConfirm)
    {
        return new SignUpUseCase(_repository)
            .ExecuteAsync(email, password, passwordConfirm, CancellationToken.None)
            .GetAwaiter()
            .GetResult();
    }

    private sealed class FakeAccountRepository : IAccountRepository
    {
        public AccountResult Result = AccountResult.Success;

        public int CallCount { get; private set; }
        public string LastEmail { get; private set; }
        public string LastPassword { get; private set; }

        public UniTask<AccountResult> SignUpAsync(
            string email,
            string password,
            CancellationToken cancellationToken)
        {
            CallCount++;
            LastEmail = email;
            LastPassword = password;
            return UniTask.FromResult(Result);
        }

        public UniTask<(AccountResult Result, string AccountId)> LoginAsync(
            string email,
            string password,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }
    }
}
