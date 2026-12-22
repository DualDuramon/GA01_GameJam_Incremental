using TMPro;
using UnityEngine;

/// <summary>
/// 현재 경험치를 "EXP 12" 형식으로 표시한다. 내림과 줄여 쓰기는 Experience가 맡는다.
/// </summary>
public class UI_ExperienceView : MonoBehaviour
{
    [SerializeField] private PlayerExperience _experience;
    [SerializeField] private TMP_Text _text;

    private void OnEnable()
    {
        _experience.Changed += Refresh;
        Refresh(_experience.Current);
    }

    private void OnDisable()
    {
        _experience.Changed -= Refresh;
    }

    private void Refresh(Experience experience)
    {
        _text.text = $"EXP {experience}";
    }
}
