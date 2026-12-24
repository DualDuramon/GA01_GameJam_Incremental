using UnityEngine;

/// <summary>
/// 몬스터 한 마리의 HP를 관리한다. 피격되면 자기 체력 UI를 갱신한다.
/// HP가 0이 되면 그 순간 죽은 것이고, 쓰러지는 모습만 시체로 잠시 남았다가 꺼진다. 다시 활성화되면 지금 성장 단계의 HP로 가득 찬다.
/// 피격과 사망을 바깥에 알리는 일은 명단(MonsterRegistry)이 맡는다.
/// </summary>
public class Monster : MonoBehaviour, IDamageable, IExperienceDropper
{
    [SerializeField] private MonsterData _data;
    [SerializeField] private UI_MonsterHealthBar _healthBar;
    [SerializeField] private MonsterMovement _movement;
    [SerializeField] private MonsterAnimation _animation;

    [Tooltip("범위 판정에 쓰는 몸통 반경. 칼이나 투구처럼 튀어나온 부분은 제외한다.")]
    [SerializeField, Min(0f)] private float _bodyRadius = 0.3f;

    [Tooltip("데미지 숫자를 띄울 높이. 발밑에서 잰다.")]
    [SerializeField] private float _damageTextHeight = 2.6f;

    public MonsterData Data => _data;
    public double CurrentHp { get; private set; }

    /// <summary>
    /// 켜질 때의 성장 단계로 정한다. 살아 있는 동안에는 단계가 올라도 바뀌지 않는다.
    /// </summary>
    public double MaxHp { get; private set; }

    public float BodyRadius => _bodyRadius;
    public bool IsDead => CurrentHp <= 0d;

    /// <summary>
    /// 죽은 시각. 시체일 때만 의미가 있다.
    /// </summary>
    public float DeathTime { get; private set; }

    public Vector3 Position => transform.position;
    public Vector3 DamageTextPosition => transform.position + Vector3.up * _damageTextHeight;

    public int SmallOrbCount => _data.SmallOrbCount;
    public int MediumOrbCount => _data.MediumOrbCount;
    public int LargeOrbCount => _data.LargeOrbCount;

    private void OnEnable()
    {
        MaxHp = _data.GetMaxHp(ProgressManager.Instance.Progress.Stage);
        CurrentHp = MaxHp;
    }

    /// <summary>
    /// 피해를 받는다. 이번 피해로 죽었으면 true를 돌려준다.
    /// 이미 죽은 몬스터는 피해를 무시한다.
    /// </summary>
    public bool TakeDamage(double damage)
    {
        if (IsDead)
            return false;

        CurrentHp -= damage;

        if (IsDead)
        {
            DeathTime = Time.time;
            _healthBar.Hide();
            _movement.Stop();
            _animation.PlayDeath();
            return true;
        }

        _healthBar.Show(CurrentHp, MaxHp);
        return false;
    }
}
