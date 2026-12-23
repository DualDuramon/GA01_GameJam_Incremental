using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 나가기의 결과를 알리는 화면. 웹에서는 게임이 창을 닫을 수 없으므로 직접 닫도록 알리고, 저장하지 못했으면 그렇다고 알린다.
/// 여기서 타이틀로 가면 다시 저장하지 않는다.
/// </summary>
public class UI_QuitNotice : MonoBehaviour
{
    [SerializeField] private GameExit _gameExit;
    [SerializeField] private TMP_Text _messageText;
    [SerializeField] private Button _titleButton;

    private void Awake()
    {
        _titleButton.onClick.AddListener(_gameExit.LeaveWithoutSaving);
    }

    public void Show(bool isSaved)
    {
        _messageText.text = isSaved
            ? "저장되었습니다. 창을 닫아도 됩니다."
            : "저장하지 못했습니다.";
        gameObject.SetActive(true);
    }
}
