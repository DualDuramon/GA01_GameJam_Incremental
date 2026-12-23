using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 밖에 있는 전사의 얼굴과 다음 공격까지 남은 시간을 보여 준다. 해금하기 전에는 숨긴다.
/// 얼굴을 클릭하면 아무 일도 없고, 뒤의 전장에 마법을 쏘지도 않는다.
/// </summary>
public class UI_WarriorIndicator : MonoBehaviour
{
    [SerializeField] private Companion _warrior;

    [Header("참조")]
    [Tooltip("숨길 때 쓴다. 오브젝트를 끄면 해금 알림을 듣지 못한다.")]
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private TMP_Text _timeText;
    [Tooltip("얼굴 뒤의 빛.")]
    [SerializeField] private Image _glow;

    [Header("연출")]
    [SerializeField, Min(1f)] private float _unlockScale = 1.35f;
    [SerializeField, Min(0.01f)] private float _unlockScaleDuration = 0.5f;
    [SerializeField, Min(1f)] private float _attackScale = 1.12f;
    [SerializeField, Min(0.01f)] private float _attackScaleDuration = 0.25f;
    [SerializeField, Min(0.01f)] private float _glowDuration = 0.8f;

    private UpgradeManager _manager;
    private Tween _scaleTween;
    private Tween _glowTween;
    private int _shownSeconds = -1;

    private void OnEnable()
    {
        // 꺼질 때 매니저가 이미 파괴되었을 수 있으므로 구독한 대상을 보관한다.
        _manager = UpgradeManager.Instance;
        _manager.Changed += HandleUpgradeChanged;
        _warrior.AttackStarted += HandleAttackStarted;

        // 저장된 레벨로 시작해도 연출 없이 상태만 맞춘다.
        SetVisible(_manager.Levels.GetLevel(UpgradeType.Warrior) > 0);
        _glow.color = GetGlowColor(0f);
    }

    private void OnDisable()
    {
        _manager.Changed -= HandleUpgradeChanged;
        _warrior.AttackStarted -= HandleAttackStarted;
    }

    private void Update()
    {
        int seconds = Mathf.CeilToInt(_warrior.RemainingTime);

        if (seconds == _shownSeconds)
            return;

        _shownSeconds = seconds;
        _timeText.text = seconds.ToString();
    }

    private void HandleUpgradeChanged(UpgradeType type)
    {
        if (type != UpgradeType.Warrior)
            return;

        // 산 뒤의 레벨이 1이면 방금 해금한 것이다.
        if (_manager.Levels.GetLevel(type) == 1)
        {
            SetVisible(true);
            PlayScale(_unlockScale, _unlockScaleDuration);
        }

        PlayGlow();
    }

    private void HandleAttackStarted()
    {
        PlayScale(_attackScale, _attackScaleDuration);
    }

    private void SetVisible(bool isVisible)
    {
        _canvasGroup.alpha = isVisible ? 1f : 0f;
        _canvasGroup.blocksRaycasts = isVisible;
    }

    private void PlayScale(float scale, float duration)
    {
        _scaleTween?.Kill();
        transform.localScale = Vector3.one;
        _scaleTween = transform
            .DOScale(scale, duration * 0.5f)
            .SetEase(Ease.OutQuad)
            .SetLoops(2, LoopType.Yoyo)
            .SetLink(gameObject);
    }

    // 연달아 사면 처음부터 다시 빛난다.
    private void PlayGlow()
    {
        _glowTween?.Kill();
        _glow.color = GetGlowColor(1f);
        _glowTween = _glow
            .DOFade(0f, _glowDuration)
            .SetEase(Ease.InQuad)
            .SetLink(gameObject);
    }

    private Color GetGlowColor(float alpha)
    {
        Color color = _glow.color;
        color.a = alpha;
        return color;
    }
}
