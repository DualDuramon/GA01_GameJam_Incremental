using UnityEngine;

/// <summary>
/// 자식으로 둔 동료들을 묶어 함께 멈추고 움직인다. 언제 멈추는지는 모른다.
/// </summary>
public class CompanionManager : MonoBehaviour
{
    private Companion[] _companions;

    private void Awake()
    {
        _companions = GetComponentsInChildren<Companion>(true);
    }

    /// <summary>
    /// 잠그면 대기 시간을 멈추고 진행 중인 공격을 없앤다. 해금하지 않은 동료도 잠금 상태를 기억한다.
    /// </summary>
    public void SetLocked(bool isLocked)
    {
        foreach (Companion companion in _companions)
        {
            companion.SetLocked(isLocked);
        }
    }
}
