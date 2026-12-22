using System.Globalization;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 강화 카드 한 장. 레벨, 다음 구매의 변화, 비용을 보여 주고 클릭하면 구매를 요청한다.
/// 살 수 있는지는 도메인이 판단한다. 잠긴 카드는 잠금 표시만 하고 매니저를 읽지 않는다.
/// </summary>
public class UI_UpgradeCard : MonoBehaviour
{
    [SerializeField] private UpgradeType _type;

    [Tooltip("아직 살 수 없는 동료 카드. 켜면 강화 종류를 쓰지 않는다.")]
    [SerializeField] private bool _isLocked;

    [Header("참조")]
    [SerializeField] private Button _button;
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private TMP_Text _levelText;
    [SerializeField] private TMP_Text _descriptionText;
    [SerializeField] private TMP_Text _costText;
    [SerializeField] private GameObject _lockedOverlay;

    [Header("연출")]
    [SerializeField, Range(0f, 1f)] private float _unaffordableAlpha = 0.5f;
    [SerializeField, Min(1f)] private float _popScale = 1.05f;
    [SerializeField, Min(0.01f)] private float _popDuration = 0.15f;

    private UpgradeManager _manager;
    private Wallet _wallet;
    private Tween _popTween;

    private void Awake()
    {
        _button.onClick.AddListener(HandleClick);
    }

    private void OnEnable()
    {
        _lockedOverlay.SetActive(_isLocked);
        _levelText.gameObject.SetActive(!_isLocked);
        _descriptionText.gameObject.SetActive(!_isLocked);

        if (_isLocked)
        {
            _button.interactable = false;
            return;
        }

        // 꺼질 때 매니저가 이미 파괴되었을 수 있으므로 구독한 대상을 보관한다.
        _manager = UpgradeManager.Instance;
        _wallet = CurrencyManager.Instance.Wallet;
        _manager.Changed += Refresh;
        _wallet.ExperienceChanged += RefreshAffordable;
        Refresh();
    }

    private void OnDisable()
    {
        if (_isLocked)
            return;

        _manager.Changed -= Refresh;
        _wallet.ExperienceChanged -= RefreshAffordable;
    }

    private void HandleClick()
    {
        if (!_manager.TryPurchase(_type))
            return;

        // 연달아 사면 처음부터 다시 재생한다.
        _popTween?.Kill();
        transform.localScale = Vector3.one;
        _popTween = transform
            .DOScale(_popScale, _popDuration * 0.5f)
            .SetLoops(2, LoopType.Yoyo)
            .SetLink(gameObject);
    }

    private void Refresh()
    {
        int level = _manager.Levels.GetLevel(_type);
        bool hasNext = _manager.Spec.TryGetNextCost(_type, level, out Experience cost);

        _levelText.text = hasNext ? $"Lv. {level}" : "Lv.max";
        _descriptionText.text = GetDescription(level);
        _costText.text = hasNext ? $"경험치 {NumberFormatter.FormatCeil(cost.Amount)}" : "최종 단계";

        RefreshAffordable(_wallet.Experience);
    }

    /// <summary>
    /// 구슬이 도착할 때마다 불리므로 글자는 다시 만들지 않는다.
    /// </summary>
    private void RefreshAffordable(Experience held)
    {
        int level = _manager.Levels.GetLevel(_type);
        bool hasNext = _manager.Spec.TryGetNextCost(_type, level, out Experience cost);
        bool canPurchase = hasNext && held.CanAfford(cost);

        _button.interactable = canPurchase;

        // 최종 단계는 살 수 없지만 경험치 부족과 구분하려고 흐리게 하지 않는다.
        _canvasGroup.alpha = canPurchase || !hasNext ? 1f : _unaffordableAlpha;
    }

    private string GetDescription(int level)
    {
        UpgradeSpec spec = _manager.Spec;
        UpgradeLevels levels = _manager.Levels;

        switch (_type)
        {
            case UpgradeType.MagicStage:
                return GetMagicStageDescription(spec, level, levels.Damage);

            case UpgradeType.Damage:
                return GetDamageChange(
                    spec.GetDamage(levels.MagicStage, level),
                    spec.GetDamage(levels.MagicStage, level + 1));

            case UpgradeType.SpellBook:
                string current = NumberFormatter.FormatFloor(spec.GetExperienceMultiplier(level) * 100d);
                string next = NumberFormatter.FormatFloor(spec.GetExperienceMultiplier(level + 1) * 100d);
                return $"경험치 획득\n{current}% → {next}%";

            default:
                return string.Empty;
        }
    }

    private string GetMagicStageDescription(UpgradeSpec spec, int stage, int damageLevel)
    {
        MagicStageSpec current = spec.GetMagicStage(stage);

        if (spec.IsMaxLevel(UpgradeType.MagicStage, stage))
            return current.Name;

        MagicStageSpec next = spec.GetMagicStage(stage + 1);

        if (next.BaseDamage != current.BaseDamage)
        {
            bool isNextLast = spec.IsMaxLevel(UpgradeType.MagicStage, stage + 1);
            string firstLine = isNextLast ? next.Name : $"범위 {FormatStat(current.Radius)}";
            string damageChange = GetDamageChange(
                spec.GetDamage(stage, damageLevel),
                spec.GetDamage(stage + 1, damageLevel));

            return $"{firstLine}\n{damageChange}";
        }

        if (next.Cooldown != current.Cooldown)
            return $"재발사 {FormatStat(current.Cooldown)}초 → {FormatStat(next.Cooldown)}초";

        return $"범위 {FormatStat(current.Radius)} → {FormatStat(next.Radius)}";
    }

    private static string GetDamageChange(double current, double next)
    {
        return $"피해 {NumberFormatter.FormatFloor(current)} → {NumberFormatter.FormatFloor(next)}";
    }

    private static string FormatStat(float value)
    {
        return value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
