using System.Threading;
using Cysharp.Threading.Tasks;

/// <summary>
/// 강화 기획 데이터와 플레이어의 레벨을 읽고 쓴다.
/// </summary>
public interface IUpgradeRepository
{
    UpgradeSpec LoadSpec();

    /// <summary>
    /// 저장된 값이 없거나 잘못되었으면 null을 돌려준다. 읽는 일 자체가 실패하면 예외를 던진다.
    /// </summary>
    UniTask<UpgradeLevels> LoadLevelsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// 쓰지 못했으면 false를 돌려준다.
    /// </summary>
    bool SaveLevels(UpgradeLevels levels);
}
