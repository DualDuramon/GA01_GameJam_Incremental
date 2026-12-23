using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 플레이 중에 로그인이 만료되면 게임을 멈추고 로그인 화면으로 보낸다. 닫을 수 없다.
/// 꺼져 있으면 알림을 듣지 못하므로, 이 스크립트는 패널이 아니라 항상 켜져 있는 부모에 붙인다.
/// </summary>
public class UI_SessionExpiredNotice : MonoBehaviour
{
    [SerializeField] private GameExit _gameExit;
    [Tooltip("메뉴와 포탈 전환까지 덮는 캔버스.")]
    [SerializeField] private GameObject _panel;
    [SerializeField] private Button _loginButton;

    private void Awake()
    {
        _loginButton.onClick.AddListener(_gameExit.LeaveWithoutSaving);
        PlayerDataManager.Instance.SessionExpired += Show;
    }

    private void OnDestroy()
    {
        PlayerDataManager.Instance.SessionExpired -= Show;
    }

    private void Show()
    {
        // 시간은 씬이 내려갈 때 UI_GameMenu가 되돌린다.
        Time.timeScale = 0f;
        EventSystem.current.SetSelectedGameObject(null);
        _panel.SetActive(true);
    }
}
