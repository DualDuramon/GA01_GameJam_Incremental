using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

/// <summary>
/// 에디터의 테스트 데이터에 쓰는 로컬 구현. 기획 데이터는 에셋에서 읽고, 레벨은 이 기기에 저장한다.
/// </summary>
public class LocalUpgradeRepository : IUpgradeRepository
{
    private static readonly UpgradeType[] Types = (UpgradeType[])Enum.GetValues(typeof(UpgradeType));

    private readonly PlayerPrefsStore _store;
    private readonly UpgradeSpecData _specData;

    public LocalUpgradeRepository(PlayerPrefsStore store, UpgradeSpecData specData)
    {
        _store = store;
        _specData = specData;
    }

    public UpgradeSpec LoadSpec()
    {
        return _specData.Spec;
    }

    public UniTask<UpgradeLevels> LoadLevelsAsync(CancellationToken cancellationToken)
    {
        if (!_store.TryRead(_store.UpgradeKey, out UpgradeSaveData data) || data.Levels == null)
            return UniTask.FromResult<UpgradeLevels>(null);

        var startLevels = new UpgradeLevels();
        var savedLevels = new Dictionary<UpgradeType, int>();

        // 아는 종류만 찾는다. 모르는 이름은 무시하고, 없는 종류는 시작 레벨로 남는다.
        foreach (UpgradeType type in Types)
        {
            if (!data.Levels.TryGetValue(type.ToString(), out int level))
                continue;

            // 레벨은 내려가지 않으므로 시작 레벨이 가장 작은 값이다.
            bool isTooLow = level < startLevels.GetLevel(type);
            bool isTooHigh = type == UpgradeType.MagicStage && level > LoadSpec().MagicStages.Length;

            if (isTooLow || isTooHigh)
                return UniTask.FromResult<UpgradeLevels>(null);

            savedLevels.Add(type, level);
        }

        return UniTask.FromResult(new UpgradeLevels(savedLevels));
    }

    public bool SaveLevels(UpgradeLevels levels)
    {
        var data = new UpgradeSaveData();

        foreach (UpgradeType type in Types)
        {
            data.Levels.Add(type.ToString(), levels.GetLevel(type));
        }

        return _store.Write(_store.UpgradeKey, data);
    }
}
