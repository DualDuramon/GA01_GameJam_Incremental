/// <summary>
/// 강화 기획 데이터와 플레이어의 레벨을 읽고 쓴다.
/// </summary>
public interface IUpgradeRepository
{
    UpgradeSpec LoadSpec();
    UpgradeLevels LoadLevels();
    void SaveLevels(UpgradeLevels levels);
}
