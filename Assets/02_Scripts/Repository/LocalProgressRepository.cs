using System;

/// <summary>
/// 진행을 이 기기에 저장한다. 마지막 저장 시각은 PC 시계로 찍는다.
/// </summary>
public class LocalProgressRepository : IProgressRepository
{
    private readonly PlayerPrefsStore _store;

    public LocalProgressRepository(PlayerPrefsStore store)
    {
        _store = store;
    }

    public bool TryLoad(out PlayerProgress progress)
    {
        progress = null;

        if (!_store.TryRead(PlayerPrefsStore.ProgressKey, out ProgressSaveData data) || data.Stage < 1)
            return false;

        progress = new PlayerProgress(data.Stage, data.RecoveryEndUtc, data.IsInBossBattle);
        return true;
    }

    public bool Save(PlayerProgress progress)
    {
        var data = new ProgressSaveData
        {
            Stage = progress.Stage,
            RecoveryEndUtc = progress.RecoveryEndUtc,
            IsInBossBattle = progress.IsInBossBattle,
            LastSavedUtc = DateTime.UtcNow,
        };

        return _store.Write(PlayerPrefsStore.ProgressKey, data);
    }
}
