using UnityEngine;

/// <summary>
/// 획득 배율을 곱해 지갑에 지급한다. 게임 씬과 함께 만들어지고 사라진다.
/// 배율이 왜 바뀌는지는 모르며, 소비와 Jam에는 곱하지 않는다.
/// </summary>
[DefaultExecutionOrder(-100)]
public class CurrencyManager : MonoBehaviour
{
    private double _gainMultiplier = 1d;

    public static CurrencyManager Instance { get; private set; }

    // 매니저끼리는 Awake 순서를 믿을 수 없으므로 복사해 두지 않는다.
    public Wallet Wallet => PlayerDataManager.Instance.Data.Wallet;

    private void Awake()
    {
        Instance = this;
    }

    public void SetGainMultiplier(double multiplier)
    {
        _gainMultiplier = multiplier;
    }

    public void GainExperience(Experience baseAmount)
    {
        Wallet.Gain(GetGainAmount(baseAmount));
    }

    /// <summary>
    /// 도착하거나 중단된 구슬의 값을 지급한다. 보스 경험치를 미리 저장해 두었으면 그만큼 받을 경험치에서 뺀다.
    /// </summary>
    public void ReceiveOrb(Experience baseAmount)
    {
        Wallet.ReceiveOrb(GetGainAmount(baseAmount));
    }

    /// <summary>
    /// 배율을 곱한 실제 획득량. 지급하지 않고 계산만 한다.
    /// </summary>
    public Experience GetGainAmount(Experience baseAmount)
    {
        return baseAmount.Multiply(_gainMultiplier);
    }

    public void GainJam(double amount)
    {
        Wallet.GainJam(amount);
    }
}
