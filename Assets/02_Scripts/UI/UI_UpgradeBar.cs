using UnityEngine;

/// <summary>
/// 강화 바 전체를 잠근다. 카드마다 버튼 상태를 따로 정하므로 카드를 건드리지 않고 묶음째 막는다.
/// </summary>
public class UI_UpgradeBar : MonoBehaviour
{
    [SerializeField] private CanvasGroup _canvasGroup;

    [Tooltip("바를 어둡게 덮고 잠긴 이유를 알려 주는 표시.")]
    [SerializeField] private GameObject _lockedOverlay;

    public void SetLocked(bool isLocked)
    {
        // blocksRaycasts는 켜 둔다. 끄면 강화 바를 누른 클릭이 전장으로 넘어간다.
        _canvasGroup.interactable = !isLocked;
        _lockedOverlay.SetActive(isLocked);
    }
}
