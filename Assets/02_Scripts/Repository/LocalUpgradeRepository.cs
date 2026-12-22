/// <summary>
/// 서버가 생기기 전까지 쓰는 로컬 구현. 기획 데이터는 에셋에서 읽고, 레벨은 항상 처음 상태로 돌려준다.
/// </summary>
public class LocalUpgradeRepository : IUpgradeRepository
{
    private readonly UpgradeSpecData _specData;

    public LocalUpgradeRepository(UpgradeSpecData specData)
    {
        _specData = specData;
    }

    public UpgradeSpec LoadSpec()
    {
        return _specData.Spec;
    }

    public UpgradeLevels LoadLevels()
    {
        return new UpgradeLevels();
    }

    public void SaveLevels(UpgradeLevels levels)
    {
        // 게임을 다시 시작하면 처음 상태로 돌아가는 것이 지금 규칙이라 저장하지 않는다.
        // 저장은 서버 구현이 맡는다.
    }
}
