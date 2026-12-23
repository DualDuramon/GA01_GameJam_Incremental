using System;
using System.Threading;
using Cysharp.Threading.Tasks;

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

    public UniTask<PlayerProgress> LoadAsync(CancellationToken cancellationToken)
    {
        if (!_store.TryRead(_store.ProgressKey, out ProgressSaveData data) || data.Stage < 1)
            return UniTask.FromResult<PlayerProgress>(null);

        return UniTask.FromResult(
            new PlayerProgress(data.Stage, data.RecoveryEndUtc, data.IsInBossBattle));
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

        return _store.Write(_store.ProgressKey, data);
    }
}
