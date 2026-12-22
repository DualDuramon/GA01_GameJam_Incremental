using System;
using UnityEngine;

/// <summary>
/// 현재 경험치와 획득 배율을 보유하고, 지급과 소비를 처리한다.
/// 소비할 수 있는지는 Experience가 판단한다. 경험치가 어디서 들어오는지는 모른다.
/// </summary>
public class PlayerExperience : MonoBehaviour
{
    [Tooltip("지급되는 값에 곱한다. 소비에는 곱하지 않는다.")]
    [SerializeField] private double _gainMultiplier = 1d;

    public event Action<Experience> Changed;

    public Experience Current { get; private set; }

    private void OnValidate()
    {
        _gainMultiplier = Math.Max(0d, _gainMultiplier);
    }

    public void Gain(Experience baseAmount)
    {
        Current = Current.Add(baseAmount.Multiply(_gainMultiplier));
        Changed?.Invoke(Current);
    }

    /// <summary>
    /// 부족하면 차감하지 않고 false를 돌려준다.
    /// </summary>
    public bool TrySpend(Experience cost)
    {
        if (!Current.TrySpend(cost, out Experience remaining))
            return false;

        Current = remaining;
        Changed?.Invoke(Current);
        return true;
    }
}
