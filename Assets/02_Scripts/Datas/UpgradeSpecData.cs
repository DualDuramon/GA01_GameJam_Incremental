using UnityEngine;

/// <summary>
/// 서버에서 받기 전까지 쓰는 강화 기획 데이터의 임시 값. 실행 중에는 읽기만 한다.
/// </summary>
[CreateAssetMenu(fileName = "UpgradeSpecData", menuName = "Data/Upgrade Spec Data")]
public class UpgradeSpecData : ScriptableObject
{
    [SerializeField] private UpgradeSpec _spec;

    public UpgradeSpec Spec => _spec;
}
