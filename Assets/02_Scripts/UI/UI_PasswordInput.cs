using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 비밀번호 칸의 보기 아이콘. 누를 때마다 보이기와 가리기를 바꾸고, 패널이 꺼지면 다시 가린다.
/// </summary>
public class UI_PasswordInput : MonoBehaviour
{
    [SerializeField] private TMP_InputField _input;
    [SerializeField] private Button _showButton;

    private void Awake()
    {
        _showButton.onClick.AddListener(
            () => SetVisible(_input.contentType == TMP_InputField.ContentType.Password));
    }

    private void OnDisable()
    {
        SetVisible(false);
    }

    private void SetVisible(bool isVisible)
    {
        _input.contentType = isVisible
            ? TMP_InputField.ContentType.Standard
            : TMP_InputField.ContentType.Password;

        // 종류만 바꾸면 이미 그려진 글자는 그대로 남는다.
        _input.ForceLabelUpdate();
    }
}
