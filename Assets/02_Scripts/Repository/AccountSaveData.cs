using System;
using UnityEngine.Scripting;

/// <summary>
/// 계정의 저장 형식. 비밀번호를 입력한 그대로 담으므로 저장소 밖으로 내보내거나 로그에 남기지 않는다.
/// </summary>
[Preserve]
public class AccountSaveData
{
    public string AccountId;
    public string Password;
    public DateTime CreatedUtc;
}
