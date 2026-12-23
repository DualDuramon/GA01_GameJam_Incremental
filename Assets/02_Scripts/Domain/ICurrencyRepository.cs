using System.Threading;
using Cysharp.Threading.Tasks;

/// <summary>
/// 보유 재화를 읽고 쓴다.
/// </summary>
public interface ICurrencyRepository
{
    /// <summary>
    /// 저장된 값이 없거나 잘못되었으면 null을 돌려준다. 읽는 일 자체가 실패하면 예외를 던진다.
    /// </summary>
    UniTask<Wallet> LoadAsync(CancellationToken cancellationToken);

    /// <summary>
    /// 아직 도착하지 않은 경험치까지 더해 쓴다. 쓰지 못했으면 false를 돌려준다.
    /// </summary>
    bool Save(Wallet wallet);
}
