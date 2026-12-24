using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 입력값으로 가입을 요청하고 결과를 알린다. 성공하면 로그인 패널로 돌아간다.
/// </summary>
public class UI_SignUpPanel : MonoBehaviour
{
    private const string ProcessingText = "가입 중...";
    private const string ConnectingText = "서버 연결 중...";
    private const string SuccessMessage = "가입되었습니다. 로그인해 주세요.";

    [SerializeField] private AccountManager _accountManager;
    [SerializeField] private UI_Login _login;
    [SerializeField] private UI_Banner _banner;

    [Header("입력")]
    [SerializeField] private TMP_InputField _emailInput;
    [SerializeField] private TMP_InputField _passwordInput;
    [SerializeField] private TMP_InputField _passwordConfirmInput;
    [SerializeField] private Button _submitButton;
    [SerializeField] private TMP_Text _submitText;

    private void Awake()
    {
        _submitButton.onClick.AddListener(() => SignUpAsync(destroyCancellationToken).Forget());
    }

    private async UniTaskVoid SignUpAsync(CancellationToken cancellationToken)
    {
        string originalText = _submitText.text;
        _login.SetLocked(true);
        _submitText.text = _accountManager.IsServerReady ? ProcessingText : ConnectingText;

        var result = AccountResult.Failed;

        try
        {
            result = await _accountManager.SignUpAsync(
                _emailInput.text,
                _passwordInput.text,
                _passwordConfirmInput.text,
                cancellationToken);
        }
        finally
        {
            // 씬이 내려가는 중이면 되돌릴 화면이 없다.
            if (!cancellationToken.IsCancellationRequested)
            {
                _submitText.text = originalText;
                _login.SetLocked(false);
            }
        }

        if (result != AccountResult.Success)
        {
            _banner.ShowFailure(result);
            return;
        }

        _login.ShowLoginPanel();
        _banner.ShowSuccess(SuccessMessage, isAutoHidden: true);
    }
}
