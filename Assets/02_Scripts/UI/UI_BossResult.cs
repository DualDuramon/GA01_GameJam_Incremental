using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 보스전의 승패와 받은 보상을 배경 패널 없이 화면 중상단에 표시한다.
/// </summary>
public class UI_BossResult : MonoBehaviour
{
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private RectTransform _bossIcon;
    [SerializeField] private RectTransform _titleRow;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private Image[] _dividers;
    [SerializeField] private TMP_Text _stageText;
    [SerializeField] private CanvasGroup _rewardGroup;
    [SerializeField] private TMP_Text _experienceText;
    [SerializeField] private TMP_Text _jamText;

    [Header("색")]
    [SerializeField]
    private VertexGradient _victoryTitleGradient = new(
        new Color(1f, 0.97f, 0.84f),
        new Color(1f, 0.97f, 0.84f),
        new Color(0.95f, 0.75f, 0.28f),
        new Color(0.95f, 0.75f, 0.28f));

    [SerializeField]
    private VertexGradient _defeatTitleGradient = new(
        new Color(1f, 0.9f, 0.88f),
        new Color(1f, 0.9f, 0.88f),
        new Color(0.88f, 0.36f, 0.33f),
        new Color(0.88f, 0.36f, 0.33f));

    [SerializeField] private Color _victoryDividerColor = Color.white;
    [SerializeField] private Color _defeatDividerColor = new(0.92f, 0.55f, 0.52f, 0.85f);

    private Sequence _sequence;

    private void OnDisable()
    {
        _sequence?.Kill();
    }

    public void ShowVictory(Experience experience, double jam, int previousStage, int currentStage)
    {
        _sequence?.Kill();

        _titleText.text = "승리";
        _titleText.enableVertexGradient = true;
        _titleText.colorGradient = _victoryTitleGradient;
        SetDividerColor(_victoryDividerColor);

        _stageText.text = $"성장 단계 {previousStage:00} <color=#FFD866>→ {currentStage:00}</color>";
        _experienceText.text = $"경험치 +{experience}";
        _jamText.text = $"Jam +{NumberFormatter.FormatFloor(jam)}";

        _bossIcon.gameObject.SetActive(true);
        _stageText.gameObject.SetActive(true);
        _rewardGroup.gameObject.SetActive(true);
        gameObject.SetActive(true);

        PlayVictoryAnimation();
    }

    public void ShowDefeat()
    {
        _sequence?.Kill();

        _titleText.text = "패배";
        _titleText.enableVertexGradient = true;
        _titleText.colorGradient = _defeatTitleGradient;
        SetDividerColor(_defeatDividerColor);

        _bossIcon.gameObject.SetActive(false);
        _stageText.gameObject.SetActive(false);
        _rewardGroup.gameObject.SetActive(false);
        gameObject.SetActive(true);

        PlayDefeatAnimation();
    }

    public void Hide()
    {
        _sequence?.Kill();
        gameObject.SetActive(false);
    }

    private void SetDividerColor(Color color)
    {
        foreach (Image divider in _dividers)
        {
            divider.color = color;
        }
    }

    private void PlayVictoryAnimation()
    {
        _canvasGroup.alpha = 0f;
        _bossIcon.localScale = Vector3.one * 0.65f;
        _titleRow.localScale = Vector3.one * 0.85f;
        _stageText.rectTransform.localScale = Vector3.one * 0.9f;
        _rewardGroup.alpha = 0f;
        _rewardGroup.transform.localScale = Vector3.one * 0.9f;

        _sequence = DOTween.Sequence()
            .Join(_canvasGroup.DOFade(1f, 0.14f))
            .Join(_bossIcon.DOScale(1f, 0.22f).SetEase(Ease.OutBack))
            .Join(_titleRow.DOScale(1f, 0.2f).SetEase(Ease.OutBack))
            .Insert(0.08f, _stageText.rectTransform.DOScale(1f, 0.16f).SetEase(Ease.OutQuad))
            .Insert(0.14f, _rewardGroup.DOFade(1f, 0.16f))
            .Insert(0.14f, _rewardGroup.transform.DOScale(1f, 0.16f).SetEase(Ease.OutBack))
            .SetLink(gameObject);
    }

    private void PlayDefeatAnimation()
    {
        _canvasGroup.alpha = 0f;
        _titleRow.localScale = Vector3.one * 0.88f;

        _sequence = DOTween.Sequence()
            .Join(_canvasGroup.DOFade(1f, 0.16f))
            .Join(_titleRow.DOScale(1f, 0.22f).SetEase(Ease.OutCubic))
            .SetLink(gameObject);
    }
}
