using UnityEngine;

/// <summary>
/// 에디터에서 게임 씬을 바로 실행할 때 쓰는 강화 기획 데이터. 실행 중에는 읽기만 한다.
/// 로그인한 게임은 서버에서 받은 값을 쓰므로, 여기를 고쳐도 바뀌지 않는다.
/// </summary>
[CreateAssetMenu(fileName = "UpgradeSpecData", menuName = "Data/Upgrade Spec Data")]
public class UpgradeSpecData : ScriptableObject
{
    [SerializeField] private UpgradeSpec _spec;

    public UpgradeSpec Spec => _spec;
}
