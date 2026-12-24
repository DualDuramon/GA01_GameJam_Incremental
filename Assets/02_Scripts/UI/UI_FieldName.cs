using TMPro;
using UnityEngine;

/// <summary>
/// 지금 맵의 이름과 성장 단계를 "초원 01" 형식으로 표시한다.
/// 보스전에서 돌아올 때는 HUD가 꺼진 동안 맵과 단계가 바뀌므로 켜질 때도 읽는다.
/// </summary>
public class UI_FieldName : MonoBehaviour
{
    [SerializeField] private FieldManager _fieldManager;
    [SerializeField] private TMP_Text _text;

    private void OnEnable()
    {
        _fieldManager.FieldChanged += Refresh;

        // 처음 켜질 때는 아직 맵을 고르기 전이다. 고르는 순간 알림을 받는다.
        if (_fieldManager.CurrentFieldName == null)
        {
            _text.text = string.Empty;
        }
        else
        {
            Refresh(_fieldManager.CurrentFieldName);
        }
    }

    private void OnDisable()
    {
        _fieldManager.FieldChanged -= Refresh;
    }

    private void Refresh(string fieldName)
    {
        _text.text = $"{fieldName} {ProgressManager.Instance.Progress.Stage:00}";
    }
}
