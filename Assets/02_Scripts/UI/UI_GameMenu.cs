using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 게임 화면의 메뉴. 열려 있는 동안 게임을 멈춘다.
/// 패널만 껐다 켜고 이 스크립트는 항상 켜 두어야, 씬이 내려갈 때 멈춘 시간이 돌아온다.
/// </summary>
public class UI_GameMenu : MonoBehaviour
{
    [SerializeField] private GameExit _gameExit;
    [SerializeField] private BossBattleManager _bossBattleManager;
    [SerializeField] private UI_OptionPanel _optionPanel;
    [SerializeField] private UI_QuitNotice _quitNotice;

    [Header("화면")]
    [Tooltip("뒤를 덮는 어두운 이미지까지 포함한 메뉴 전체.")]
    [SerializeField] private GameObject _panel;
    [Tooltip("열릴 때 커지는 창.")]
    [SerializeField] private Transform _window;
    [Tooltip("보스전 중에 나가면 패배로 처리된다는 경고.")]
    [SerializeField] private GameObject _defeatWarning;

    [Header("버튼")]
    [Tooltip("HUD 우측 상단의 톱니 버튼.")]
    [SerializeField] private Button _openButton;
    [SerializeField] private Button _closeButton;
    [SerializeField] private Button _titleButton;
    [SerializeField] private Button _optionButton;
    [SerializeField] private Button _quitButton;

    [Header("연출")]
    [SerializeField, Range(0.1f, 1f)] private float _openScale = 0.9f;
    [SerializeField, Min(0.01f)] private float _openDuration = 0.15f;

    private void Awake()
    {
        _openButton.onClick.AddListener(Open);
        _closeButton.onClick.AddListener(Close);
        _titleButton.onClick.AddListener(_gameExit.ReturnToTitle);
        _optionButton.onClick.AddListener(_optionPanel.Open);
        _quitButton.onClick.AddListener(Quit);
    }

    private void OnDestroy()
    {
        // 종료 안내와 나가는 페이드 동안에는 멈춰 두었다가, 씬이 내려갈 때 되돌린다.
        Time.timeScale = 1f;
    }

    private void Open()
    {
        Time.timeScale = 0f;

        // 방금 누른 강화 카드가 선택된 채 남으면 스페이스나 엔터로 구매된다.
        EventSystem.current.SetSelectedGameObject(null);

        _defeatWarning.SetActive(_bossBattleManager.IsFighting);
        _panel.SetActive(true);

        _window.localScale = Vector3.one * _openScale;
        _window.DOScale(1f, _openDuration)
            .SetEase(Ease.OutBack)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    private void Close()
    {
        _panel.SetActive(false);
        Time.timeScale = 1f;
    }

    private void Quit()
    {
        bool isSaved = _gameExit.Quit();

        // 안내 뒤로 메뉴가 비치지 않게 숨긴다. 게임으로 돌아가는 것이 아니므로 시간은 멈춰 둔다.
        _panel.SetActive(false);
        _quitNotice.Show(isSaved);
    }
}
