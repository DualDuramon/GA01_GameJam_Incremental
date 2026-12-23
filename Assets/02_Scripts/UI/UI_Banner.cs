using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// 가입과 로그인의 결과를 화면 하단에 하나만 보여 준다. 표시 중에 다시 부르면 문구를 바꾸고 시간을 처음부터 센다.
/// </summary>
public class UI_Banner : MonoBehaviour
{
    [Tooltip("클릭을 막지 않도록 Blocks Raycasts를 꺼 둔다.")]
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private TMP_Text _text;

    [Header("색")]
    [SerializeField] private Color _successColor = new(1f, 0.82f, 0.4f);
    [SerializeField] private Color _failureColor = new(1f, 0.5f, 0.45f);

    [Header("연출")]
    [Tooltip("다 나타난 뒤 사라지기 시작할 때까지의 시간(초).")]
    [SerializeField, Min(0f)] private float _displayDuration = 3f;
    [SerializeField, Min(0.01f)] private float _fadeDuration = 0.15f;

    private Sequence _sequence;

    private void Awake()
    {
        _canvasGroup.alpha = 0f;
    }

    /// <param name="isAutoHidden">끄면 다음 결과가 나오거나 씬이 바뀔 때까지 남는다.</param>
    public void ShowSuccess(string message, bool isAutoHidden)
    {
        Show(message, _successColor, isAutoHidden);
    }

    public void ShowFailure(AccountResult result)
    {
        Show(GetFailureMessage(result), _failureColor, isAutoHidden: true);
    }

    public void Hide()
    {
        _sequence?.Kill();
        _canvasGroup.alpha = 0f;
    }

    private void Show(string message, Color color, bool isAutoHidden)
    {
        _sequence?.Kill();
        _text.text = message;
        _text.color = color;

        _sequence = DOTween.Sequence()
            .Append(_canvasGroup.DOFade(1f, _fadeDuration))
            .SetUpdate(true)
            .SetLink(gameObject);

        if (isAutoHidden)
        {
            _sequence
                .AppendInterval(_displayDuration)
                .Append(_canvasGroup.DOFade(0f, _fadeDuration));
        }
    }

    private static string GetFailureMessage(AccountResult result)
    {
        return result switch
        {
            AccountResult.EmptyField => "모든 칸을 입력해 주세요.",
            AccountResult.InvalidEmail => "이메일 형식이 올바르지 않습니다.",
            AccountResult.InvalidPasswordLength =>
                $"비밀번호는 {AccountRule.MinPasswordLength}자 이상 {AccountRule.MaxPasswordLength}자 이하로 입력해 주세요.",
            AccountResult.PasswordMismatch => "비밀번호가 서로 다릅니다.",
            AccountResult.EmailTaken => "이미 가입된 이메일입니다.",
            AccountResult.WrongCredentials => "이메일 또는 비밀번호가 올바르지 않습니다.",
            AccountResult.Failed => "처리하지 못했습니다. 잠시 후 다시 시도해 주세요.",
            _ => throw new ArgumentOutOfRangeException(nameof(result), result, "실패가 아니다."),
        };
    }
}
