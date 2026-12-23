using System.Collections.Generic;
using UnityEngine.Scripting;

/// <summary>
/// 강화의 저장 형식. 종류는 순서가 바뀌어도 어긋나지 않도록 이름으로 적는다.
/// </summary>
[Preserve]
public class UpgradeSaveData
{
    public Dictionary<string, int> Levels = new();
}
