using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 입력값으로 로그인을 요청하고 결과를 알린다. 성공하면 잠근 채로 잠시 뒤 게임을 시작한다.
/// </summary>
public class UI_LoginPanel : MonoBehaviour
{
    private const string GameSceneName = "GameScene";
    private const string ProcessingText = "로그인 중...";
    private const string ConnectingText = "서버 연결 중...";
    private const string SuccessMessage = "로그인되었습니다.";

    [SerializeField] private AccountManager _accountManager;
    [SerializeField] private UI_Login _login;
    [SerializeField] private UI_Banner _banner;
    [SerializeField] private SceneFader _sceneFader;

    [Header("입력")]
    [SerializeField] private TMP_InputField _emailInput;
    [SerializeField] private TMP_InputField _passwordInput;
    [SerializeField] private Button _submitButton;
    [SerializeField] private TMP_Text _submitText;

    [Header("연출")]
    [Tooltip("성공 배너를 보여 준 뒤 게임으로 넘어가기까지의 시간(초).")]
    [SerializeField, Min(0f)] private float _startDelay = 1f;

    private void Awake()
    {
        _submitButton.onClick.AddListener(() => LoginAsync(destroyCancellationToken).Forget());
    }

    private async UniTaskVoid LoginAsync(CancellationToken cancellationToken)
    {
        string originalText = _submitText.text;
        _login.SetLocked(true);
        _submitText.text = _accountManager.IsServerReady ? ProcessingText : ConnectingText;

        var result = AccountResult.Failed;

        try
        {
            result = await _accountManager.LoginAsync(
                _emailInput.text,
                _passwordInput.text,
                cancellationToken);
        }
        finally
        {
            // 씬이 내려가는 중이면 되돌릴 화면이 없다.
            if (!cancellationToken.IsCancellationRequested)
            {
                _submitText.text = originalText;
                _login.SetLocked(result == AccountResult.Success);
            }
        }

        if (result != AccountResult.Success)
        {
            _banner.ShowFailure(result);
            return;
        }

        _banner.ShowSuccess(SuccessMessage, isAutoHidden: false);
        await UniTask.Delay(TimeSpan.FromSeconds(_startDelay), cancellationToken: cancellationToken);
        _sceneFader.LoadScene(GameSceneName);
    }
}
