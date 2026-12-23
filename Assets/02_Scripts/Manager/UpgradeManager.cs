using System;
using UnityEngine;

/// <summary>
/// 강화의 진입점. 구매와 해금 요청을 받아 결과를 알린다.
/// 게임 씬과 함께 만들어지고 사라지며, 플레이어와 UI는 모른다.
/// </summary>
[DefaultExecutionOrder(-100)]
public class UpgradeManager : MonoBehaviour
{
    [SerializeField] private CurrencyManager _currencyManager;

    private PurchaseUpgradeUseCase _purchaseUseCase;
    private UnlockCompanionUseCase _unlockUseCase;

    /// <summary>
    /// 강화나 해금에 성공한 뒤 그 종류를 알린다. 레벨이 1이면 방금 해금한 동료다.
    /// </summary>
    public event Action<UpgradeType> Changed;

    public static UpgradeManager Instance { get; private set; }

    public UpgradeSpec Spec => PlayerDataManager.Instance.Data.Spec;
    public UpgradeLevels Levels => PlayerDataManager.Instance.Data.Levels;

    private void Awake()
    {
        Instance = this;

        PlayerData playerData = PlayerDataManager.Instance.Data;
        _purchaseUseCase = new PurchaseUpgradeUseCase(Spec, playerData);
        _unlockUseCase = new UnlockCompanionUseCase(Spec, playerData);
        ApplyGainMultiplier();
    }

    /// <summary>
    /// 최대치이거나 경험치가 부족하면 아무것도 바꾸지 않고 false를 돌려준다.
    /// </summary>
    public bool TryPurchase(UpgradeType type)
    {
        if (!_purchaseUseCase.Execute(type))
            return false;

        ApplyGainMultiplier();
        Changed?.Invoke(type);
        return true;
    }

    /// <summary>
    /// 동료를 Jam으로 해금한다. 이미 해금했거나 Jam이 부족하면 아무것도 바꾸지 않고 false를 돌려준다.
    /// </summary>
    public bool TryUnlock(UpgradeType type)
    {
        if (!_unlockUseCase.Execute(type))
            return false;

        Changed?.Invoke(type);
        return true;
    }

    private void ApplyGainMultiplier()
    {
        _currencyManager.SetGainMultiplier(Spec.GetExperienceMultiplier(Levels.SpellBook));
    }
}
