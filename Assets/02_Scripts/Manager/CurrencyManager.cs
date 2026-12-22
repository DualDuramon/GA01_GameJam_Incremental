using UnityEngine;

/// <summary>
/// 지갑을 보관하고, 획득 배율을 곱해 지급한다. 씬이 바뀌어도 유지된다.
/// 배율이 왜 바뀌는지는 모르며, 소비에는 곱하지 않는다.
/// </summary>
[DefaultExecutionOrder(-100)]
public class CurrencyManager : MonoBehaviour
{
    private double _gainMultiplier = 1d;

    public static CurrencyManager Instance { get; private set; }

    // 필드에서 바로 만들어 두 매니저의 Awake 순서에 영향을 받지 않는다.
    public Wallet Wallet { get; } = new();

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void SetGainMultiplier(double multiplier)
    {
        _gainMultiplier = multiplier;
    }

    public void GainExperience(Experience baseAmount)
    {
        Wallet.Gain(baseAmount.Multiply(_gainMultiplier));
    }
}
