using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;

/// <summary>
/// 로그인의 검사 순서와, 데이터까지 다 읽은 뒤에만 성공하는지 확인한다.
/// </summary>
public class LoginUseCaseTests
{
    private const string Email = "a@b.com";
    private const string Password = "password";
    private const string AccountId = "id-1";

    private FakeAccountRepository _repository;
    private PlayerDataFakes _fakes;
    private string _createdAccountId;

    [SetUp]
    public void SetUp()
    {
        _repository = new FakeAccountRepository();
        _fakes = new PlayerDataFakes();
        _createdAccountId = null;
    }

    [TestCase("", "", AccountResult.EmptyField)]
    [TestCase("wrong", "", AccountResult.EmptyField)]
    [TestCase("   ", Password, AccountResult.EmptyField)]
    [TestCase("wrong", Password, AccountResult.InvalidEmail)]
    public void Execute_Invalid_ReturnsFirstProblem(string email, string password, AccountResult expected)
    {
        (AccountResult result, PlayerData playerData) = Login(email, password);

        Assert.That(result, Is.EqualTo(expected));
        Assert.That(playerData, Is.Null);
        Assert.That(_repository.CallCount, Is.EqualTo(0));
    }

    [Test]
    public void Execute_ShortPassword_IsNotRejectedByLength()
    {
        Login(Email, "short");

        Assert.That(_repository.CallCount, Is.EqualTo(1));
    }

    [TestCase(AccountResult.WrongCredentials)]
    [TestCase(AccountResult.Failed)]
    public void Execute_LoginRejected_DoesNotLoadData(AccountResult rejected)
    {
        _repository.Result = rejected;

        (AccountResult result, PlayerData playerData) = Login(Email, Password);

        Assert.That(result, Is.EqualTo(rejected));
        Assert.That(playerData, Is.Null);
        Assert.That(_createdAccountId, Is.Null);
    }

    [Test]
    public void Execute_Success_ReturnsLoadedDataOfThatAccount()
    {
        _fakes.Currency.Experience = 12.5;

        (AccountResult result, PlayerData playerData) = Login(" A@b.com ", Password);

        Assert.That(result, Is.EqualTo(AccountResult.Success));
        Assert.That(_repository.LastEmail, Is.EqualTo(Email));
        Assert.That(_createdAccountId, Is.EqualTo(AccountId));
        Assert.That(playerData.Wallet.Experience.Amount, Is.EqualTo(12.5));
    }

    [Test]
    public void Execute_DamagedData_SucceedsFromBeginning()
    {
        _fakes.Progress.CanLoad = false;

        (AccountResult result, PlayerData playerData) = Login(Email, Password);

        Assert.That(result, Is.EqualTo(AccountResult.Success));
        Assert.That(playerData.Progress.Stage, Is.EqualTo(1));
        Assert.That(_fakes.Store.BackUpCount, Is.EqualTo(1));
    }

    [Test]
    public void Execute_DataReadFails_Throws()
    {
        _fakes.Currency.LoadException = new InvalidOperationException();

        Assert.Throws<InvalidOperationException>(() => Login(Email, Password));
        Assert.That(_fakes.Store.BackUpCount, Is.EqualTo(0));
    }

    [Test]
    public void Execute_Canceled_ThrowsCancellation()
    {
        _fakes.Currency.LoadException = new OperationCanceledException();

        Assert.Throws<OperationCanceledException>(() => Login(Email, Password));
        Assert.That(_fakes.Store.BackUpCount, Is.EqualTo(0));
    }

    private (AccountResult Result, PlayerData PlayerData) Login(string email, string password)
    {
        return new LoginUseCase(_repository, CreatePlayerData)
            .ExecuteAsync(email, password, CancellationToken.None)
            .GetAwaiter()
            .GetResult();
    }

    private PlayerData CreatePlayerData(string accountId)
    {
        _createdAccountId = accountId;
        return _fakes.Create();
    }

    private sealed class FakeAccountRepository : IAccountRepository
    {
        public AccountResult Result = AccountResult.Success;

        public int CallCount { get; private set; }
        public string LastEmail { get; private set; }

        public UniTask<AccountResult> SignUpAsync(
            string email,
            string password,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public UniTask<(AccountResult Result, string AccountId)> LoginAsync(
            string email,
            string password,
            CancellationToken cancellationToken)
        {
            CallCount++;
            LastEmail = email;
            return UniTask.FromResult((Result, Result == AccountResult.Success ? AccountId : null));
        }
    }
}
