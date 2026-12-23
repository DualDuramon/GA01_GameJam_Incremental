using System.Threading;
using Cysharp.Threading.Tasks;

/// <summary>
/// 성장 단계, 회복, 보스전 중 표시를 읽고 쓴다. 마지막 저장 시각은 구현이 쓸 때 찍는다.
/// </summary>
public interface IProgressRepository
{
    /// <summary>
    /// 저장된 값이 없거나 잘못되었으면 null을 돌려준다. 읽는 일 자체가 실패하면 예외를 던진다.
    /// </summary>
    UniTask<PlayerProgress> LoadAsync(CancellationToken cancellationToken);

    /// <summary>
    /// 쓰지 못했으면 false를 돌려준다.
    /// </summary>
    bool Save(PlayerProgress progress);
}
