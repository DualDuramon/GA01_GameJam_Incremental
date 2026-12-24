using System;
using UnityEngine;

/// <summary>
/// 보스전에서만 쓰는 마법사의 HP. 자기 마법에 맞지 않도록 몬스터 명단에는 넣지 않는다.
/// </summary>
public class PlayerHealth : MonoBehaviour, IHealth
{
    [SerializeField] private BossBattleData _data;
    [SerializeField] private CameraShaker _cameraShaker;

    [Tooltip("보스의 구체가 날아와 닿는 높이. 발밑에서 잰다.")]
    [SerializeField] private float _hitHeight = 1.2f;

    [Tooltip("데미지 숫자를 띄울 높이. 발밑에서 잰다.")]
    [SerializeField] private float _damageTextHeight = 2.6f;

    public event Action<double> Damaged;

    public double CurrentHp { get; private set; }
    public double MaxHp => _data.PlayerMaxHp;
    public bool IsDead => CurrentHp <= 0d;
    public Vector3 HitPosition => transform.position + Vector3.up * _hitHeight;
    public Vector3 DamageTextPosition => transform.position + Vector3.up * _damageTextHeight;

    private void Awake()
    {
        Restore();
    }

    public void Restore()
    {
        CurrentHp = MaxHp;
    }

    /// <summary>
    /// 이미 쓰러졌으면 피해를 무시한다.
    /// </summary>
    public void TakeDamage(double damage)
    {
        if (IsDead)
            return;

        CurrentHp -= damage;
        _cameraShaker.Play(CameraShakeType.Small);
        Damaged?.Invoke(damage);
    }
}
