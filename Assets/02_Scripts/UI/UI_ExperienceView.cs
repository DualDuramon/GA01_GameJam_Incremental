using TMPro;
using UnityEngine;

/// <summary>
/// 누적 경험치를 "EXP 12" 형식으로 표시한다.
/// </summary>
public class UI_ExperienceView : MonoBehaviour
{
    [SerializeField] private PlayerExperience _experience;
    [SerializeField] private TMP_Text _text;

    private void OnEnable()
    {
        _experience.Changed += Refresh;
        Refresh(_experience.Experience);
    }

    private void OnDisable()
    {
        _experience.Changed -= Refresh;
    }

    private void Refresh(int experience)
    {
        _text.text = $"EXP {experience}";
    }
}
