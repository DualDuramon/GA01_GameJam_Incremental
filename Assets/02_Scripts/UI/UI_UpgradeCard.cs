using System.Globalization;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 강화 카드 한 장. 레벨, 다음 구매의 변화, 비용을 보여 주고 클릭하면 구매를 요청한다.
/// 해금하지 않은 동료(레벨 0)는 잠긴 카드로 보여 주고, 클릭하면 Jam으로 해금한다. 살 수 있는지는 도메인이 판단한다.
/// </summary>
public class UI_UpgradeCard : MonoBehaviour
{
    [SerializeField] private UpgradeType _type;

    [Tooltip("해금하기 전에 보여 줄 설명. 동료 카드에만 적는다.")]
    [SerializeField] private string _lockedDescription;

    [Header("참조")]
    [SerializeField] private Button _button;
    [SerializeField] private TMP_Text _levelText;
    [SerializeField] private TMP_Text _descriptionText;
    [SerializeField] private TMP_Text _costText;
    [Tooltip("잠긴 동안 레벨 자리에 보이는 자물쇠.")]
    [SerializeField] private GameObject _lockIcon;
    [SerializeField] private Image _background;
    [Tooltip("이름 뒤에 깔리는 리본.")]
    [SerializeField] private Image _ribbon;
    [Tooltip("비용 뒤에 깔리는 판.")]
    [SerializeField] private Image _costPlate;
    [SerializeField] private Image _costIcon;

    [Header("재화 아이콘")]
    [SerializeField] private Sprite _experienceIcon;
    [SerializeField] private Sprite _jamIcon;

    [Header("색")]
    [SerializeField] private Color _ribbonColor = Color.white;
    [SerializeField] private Color _lockedRibbonColor = Color.gray;
    [SerializeField] private Color _lockedBackgroundColor = Color.gray;
    [SerializeField] private Color _experienceCostColor = Color.green;
    [SerializeField] private Color _jamCostColor = Color.magenta;
    [Tooltip("재화가 모자라거나 최종 단계일 때의 비용 판 색.")]
    [SerializeField] private Color _disabledCostColor = Color.gray;
    [SerializeField] private Color _costTextColor = Color.white;
    [SerializeField] private Color _unaffordableCostTextColor = Color.red;

    [Header("연출")]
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
        // 꺼질 때 매니저가 이미 파괴되었을 수 있으므로 구독한 대상을 보관한다.
        _manager = UpgradeManager.Instance;
        _wallet = CurrencyManager.Instance.Wallet;
        _manager.Changed += HandleUpgradeChanged;
        _wallet.ExperienceChanged += HandleExperienceChanged;
        _wallet.JamChanged += HandleJamChanged;
        Refresh();
    }

    private void OnDisable()
    {
        _manager.Changed -= HandleUpgradeChanged;
        _wallet.ExperienceChanged -= HandleExperienceChanged;
        _wallet.JamChanged -= HandleJamChanged;
    }

    private void HandleUpgradeChanged(UpgradeType type)
    {
        // 피해량 강화가 마법 단계 카드의 설명도 바꾸므로 종류를 가리지 않는다.
        Refresh();
    }

    private void HandleExperienceChanged(Experience held)
    {
        RefreshAffordable();
    }

    private void HandleJamChanged(double held)
    {
        RefreshAffordable();
    }

    private void HandleClick()
    {
        bool isLocked = _manager.Levels.GetLevel(_type) == 0;
        bool isBought = isLocked ? _manager.TryUnlock(_type) : _manager.TryPurchase(_type);

        if (!isBought)
            return;

        SoundManager.Instance.Play(SfxType.Upgrade);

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
        bool isLocked = level == 0;

        _lockIcon.SetActive(isLocked);
        _levelText.gameObject.SetActive(!isLocked);
        _ribbon.color = isLocked ? _lockedRibbonColor : _ribbonColor;
        _background.color = isLocked ? _lockedBackgroundColor : Color.white;
        _costIcon.sprite = isLocked ? _jamIcon : _experienceIcon;

        if (isLocked)
        {
            _manager.Spec.TryGetCompanion(_type, out CompanionSpec companion);
            _descriptionText.text = _lockedDescription;
            _costText.text = NumberFormatter.FormatCeil(companion.UnlockJam);
            _costIcon.gameObject.SetActive(true);
        }
        else
        {
            bool hasNext = _manager.Spec.TryGetNextCost(_type, level, out Experience cost);
            _levelText.text = hasNext ? $"Lv. {level}" : "Lv.max";
            _descriptionText.text = GetDescription(level);
            _costText.text = hasNext ? NumberFormatter.FormatCeil(cost.Amount) : "최종 단계";
            _costIcon.gameObject.SetActive(hasNext);
        }

        RefreshAffordable();
    }

    /// <summary>
    /// 구슬이 도착할 때마다 불리므로 글자는 다시 만들지 않는다.
    /// </summary>
    private void RefreshAffordable()
    {
        int level = _manager.Levels.GetLevel(_type);
        bool canBuy;

        if (level == 0)
        {
            _manager.Spec.TryGetCompanion(_type, out CompanionSpec companion);
            canBuy = _wallet.CanAffordJam(companion.UnlockJam);
        }
        else
        {
            canBuy = _manager.Spec.TryGetNextCost(_type, level, out Experience cost)
                && _wallet.Experience.CanAfford(cost);
        }

        _button.interactable = canBuy;

        Color affordableColor = level == 0 ? _jamCostColor : _experienceCostColor;
        _costPlate.color = canBuy ? affordableColor : _disabledCostColor;

        // 최종 단계는 살 수 없지만 재화 부족과 구분하려고 글자를 붉게 하지 않는다.
        bool isMaxLevel = _manager.Spec.IsMaxLevel(_type, level);
        _costText.color = canBuy || isMaxLevel ? _costTextColor : _unaffordableCostTextColor;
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
                return GetCompanionDescription(spec, level);
        }
    }

    /// <summary>
    /// 피해만 다음 값까지 보여 준다. 주기는 강화로 변하는 동료에만 붙인다.
    /// </summary>
    private string GetCompanionDescription(UpgradeSpec spec, int level)
    {
        spec.TryGetCompanion(_type, out CompanionSpec companion);

        string damageChange = GetDamageChange(companion.GetDamage(level), companion.GetDamage(level + 1));
        string range = $"범위 {FormatStat(companion.GetRange(level))}";
        string period = companion.PeriodGrowth != 1d
            ? $" · 주기 {FormatStat(companion.GetPeriod(level))}초"
            : string.Empty;

        return $"{damageChange}\n{range}{period}";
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
