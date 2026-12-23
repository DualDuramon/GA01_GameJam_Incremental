using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 보스 도전 버튼. 평소에는 도전을 요청하고, 회복 중에는 남은 시간을 보여 준다.
/// 도전할 수 있는지는 매니저가 판단한다.
/// 두 버튼을 껐다 켜므로, 이 스크립트는 버튼이 아니라 항상 켜져 있는 부모에 붙인다.
/// </summary>
public class UI_BossButton : MonoBehaviour
{
    [SerializeField] private BossBattleManager _battleManager;
    [SerializeField] private Button _challengeButton;
    [SerializeField] private GameObject _recoveringButton;
    [SerializeField] private TMP_Text _recoveringText;

    private int _shownSeconds = -1;

    private void Awake()
    {
        _challengeButton.onClick.AddListener(_battleManager.Challenge);
    }

    private void Update()
    {
        _challengeButton.interactable = _battleManager.CanChallenge;

        // 0초로 보이는데 잠겨 있는 순간이 없도록 올림한다.
        TimeSpan remaining = ProgressManager.Instance.Progress.GetRecoveryRemaining(
            PlayerDataManager.Instance.UtcNow);
        int seconds = (int)Math.Ceiling(remaining.TotalSeconds);

        if (seconds == _shownSeconds)
            return;

        _shownSeconds = seconds;
        _challengeButton.gameObject.SetActive(seconds == 0);
        _recoveringButton.SetActive(seconds > 0);
        _recoveringText.text = $"회복 중 {seconds / 60}:{seconds % 60:00}";
    }
}
