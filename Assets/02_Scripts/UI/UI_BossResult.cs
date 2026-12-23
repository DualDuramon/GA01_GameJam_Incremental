using TMPro;
using UnityEngine;

/// <summary>
/// 보스전의 승패와 받은 보상을 화면 가운데에 표시한다.
/// </summary>
public class UI_BossResult : MonoBehaviour
{
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _rewardText;

    public void ShowVictory(Experience experience, double jam, int previousStage, int currentStage)
    {
        _titleText.text = "승리";
        _rewardText.text = $"경험치 +{experience}   Jam +{NumberFormatter.FormatFloor(jam)}\n"
            + $"성장 단계 {previousStage:00} → {currentStage:00}";
        _rewardText.gameObject.SetActive(true);
        gameObject.SetActive(true);
    }

    public void ShowDefeat()
    {
        _titleText.text = "패배";
        _rewardText.gameObject.SetActive(false);
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
