using System;
using UnityEngine;

/// <summary>
/// 강화의 진입점. 기획 데이터와 레벨을 불러와 보관하고, 구매 요청을 받아 결과를 알린다.
/// 씬이 바뀌어도 유지되며, 플레이어와 UI는 모른다.
/// </summary>
[DefaultExecutionOrder(-100)]
public class UpgradeManager : MonoBehaviour
{
    [SerializeField] private CurrencyManager _currencyManager;
    [SerializeField] private UpgradeSpecData _specData;

    private PurchaseUpgradeUseCase _purchaseUseCase;

    public event Action Changed;

    public static UpgradeManager Instance { get; private set; }

    public UpgradeSpec Spec { get; private set; }
    public UpgradeLevels Levels { get; private set; }

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // 레벨은 기획 데이터가 있어야 뜻이 있으므로 이 순서로 불러온다.
        IUpgradeRepository repository = new LocalUpgradeRepository(_specData);
        Spec = repository.LoadSpec();
        Levels = repository.LoadLevels();
        _purchaseUseCase = new PurchaseUpgradeUseCase(Spec, Levels, _currencyManager.Wallet, repository);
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
        Changed?.Invoke();
        return true;
    }

    private void ApplyGainMultiplier()
    {
        _currencyManager.SetGainMultiplier(Spec.GetExperienceMultiplier(Levels.SpellBook));
    }
}
