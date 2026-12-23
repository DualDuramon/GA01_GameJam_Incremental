using System;
using UnityEngine.Scripting;

/// <summary>
/// 진행의 저장 형식. 시각은 모두 UTC다. 저장값에 없는 항목은 여기 적힌 처음 값이 된다.
/// </summary>
[Preserve]
public class ProgressSaveData
{
    public int Stage = 1;
    public DateTime RecoveryEndUtc;
    public bool IsInBossBattle;

    // 나중에 오프라인 수입을 계산할 기준이다. 지금은 읽는 곳이 없다.
    public DateTime LastSavedUtc;
}
