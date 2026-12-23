using TMPro;
using UnityEngine;

/// <summary>
/// 지금 맵의 이름을 표시한다. 보스전에서 돌아올 때는 HUD가 꺼진 동안 맵이 바뀌므로 켜질 때도 읽는다.
/// </summary>
public class UI_FieldName : MonoBehaviour
{
    [SerializeField] private FieldManager _fieldManager;
    [SerializeField] private TMP_Text _text;

    private void OnEnable()
    {
        _fieldManager.FieldChanged += Refresh;
        Refresh(_fieldManager.CurrentFieldName);
    }

    private void OnDisable()
    {
        _fieldManager.FieldChanged -= Refresh;
    }

    private void Refresh(string fieldName)
    {
        _text.text = fieldName;
    }
}
