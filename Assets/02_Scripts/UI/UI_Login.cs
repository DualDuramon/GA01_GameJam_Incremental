using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 로그인 화면의 패널 전환, 처리 중 잠금, 설정 버튼, 키보드를 맡는다. 가입과 로그인의 흐름은 각 패널이 맡는다.
/// </summary>
public class UI_Login : MonoBehaviour
{
    [SerializeField] private Button _settingsButton;
    [SerializeField] private UI_OptionPanel _optionPanel;
    [SerializeField] private UI_Banner _banner;
    [Tooltip("처리 중에 화면 전체를 잠근다.")]
    [SerializeField] private CanvasGroup _canvasGroup;

    [Header("패널")]
    [SerializeField] private Panel _loginPanel;
    [SerializeField] private Panel _signUpPanel;
    [Tooltip("로그인 패널의 회원가입 버튼.")]
    [SerializeField] private Button _openSignUpButton;
    [Tooltip("회원가입 패널의 로그인으로 돌아가기 버튼.")]
    [SerializeField] private Button _backToLoginButton;

    private Panel _currentPanel;

    private void Awake()
    {
        _settingsButton.onClick.AddListener(_optionPanel.Open);
        _openSignUpButton.onClick.AddListener(() => SwitchByPlayer(_signUpPanel));
        _backToLoginButton.onClick.AddListener(() => SwitchByPlayer(_loginPanel));

        Show(_loginPanel);
    }

    private void Start()
    {
        SoundManager.Instance.PlayBgm(BgmType.Login);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !_canvasGroup.interactable || _optionPanel.IsOpen)
            return;

        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
        {
            _currentPanel.SubmitButton.onClick.Invoke();
        }
        else if (keyboard.tabKey.wasPressedThisFrame)
        {
            SelectNextInput();
        }
    }

    /// <summary>
    /// 두 패널의 입력창을 비우고 로그인 패널을 보인다. 배너는 그대로 둔다.
    /// </summary>
    public void ShowLoginPanel()
    {
        Show(_loginPanel);
    }

    public void SetLocked(bool isLocked)
    {
        if (isLocked)
        {
            // 잠그기만 하면 이미 선택된 입력창은 글자를 계속 받는다.
            EventSystem.current.SetSelectedGameObject(null);
        }

        _canvasGroup.interactable = !isLocked;
    }

    private void SwitchByPlayer(Panel panel)
    {
        _banner.Hide();
        Show(panel);
    }

    private void Show(Panel panel)
    {
        ClearInputs(_loginPanel);
        ClearInputs(_signUpPanel);

        _loginPanel.Root.SetActive(panel == _loginPanel);
        _signUpPanel.Root.SetActive(panel == _signUpPanel);
        _currentPanel = panel;
    }

    private void ClearInputs(Panel panel)
    {
        foreach (TMP_InputField input in panel.Inputs)
        {
            input.text = string.Empty;
        }
    }

    private void SelectNextInput()
    {
        TMP_InputField[] inputs = _currentPanel.Inputs;
        GameObject selected = EventSystem.current.currentSelectedGameObject;

        // 선택된 입력창이 없으면 -1이므로 첫 칸이 된다.
        int index = Array.FindIndex(inputs, input => input.gameObject == selected);
        inputs[(index + 1) % inputs.Length].Select();
    }

    [Serializable]
    private class Panel
    {
        public GameObject Root;
        [Tooltip("Tab으로 이동할 순서대로 넣는다.")]
        public TMP_InputField[] Inputs;
        [Tooltip("Enter가 대신 누를 금색 버튼.")]
        public Button SubmitButton;
    }
}
