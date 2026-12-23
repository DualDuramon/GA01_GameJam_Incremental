using System.Threading;
using Cysharp.Threading.Tasks;

/// <summary>
/// 저장소들이 함께 쓰는 저장 공간. 여러 저장소가 쓴 값을 한 번에 기록한다.
/// </summary>
public interface ISaveStore
{
    /// <summary>
    /// 저장소들이 읽을 값을 준비한다. 저장소보다 먼저 부른다. 가져오지 못하면 예외를 던진다.
    /// </summary>
    UniTask FetchAsync(CancellationToken cancellationToken);

    /// <summary>
    /// 지금까지 쓴 값을 기록한다. 부른 순간의 값이 기록되며, 기다리는 동안 새로 쓴 값은 들어가지 않는다.
    /// </summary>
    UniTask<SaveResult> CommitAsync(CancellationToken cancellationToken);

    /// <summary>
    /// 읽지 못한 게임 데이터의 원본을 따로 남긴다. 원본이 없으면 아무것도 하지 않는다.
    /// </summary>
    void BackUpOriginals();
}
