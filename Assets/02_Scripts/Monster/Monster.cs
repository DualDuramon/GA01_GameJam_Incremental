using UnityEngine;

/// <summary>
/// 몬스터 한 마리의 HP를 관리한다. 피격되면 자기 체력 UI를 갱신하고,
/// 죽으면 스스로 비활성화되어 즉시 사라진다. 다시 활성화되면 HP가 가득 찬다.
/// 피격과 사망을 바깥에 알리는 일은 명단(MonsterRegistry)이 맡는다.
/// </summary>
public class Monster : MonoBehaviour
{
    [SerializeField] private MonsterData _data;
    [SerializeField] private UI_MonsterHealthBar _healthBar;

    [Tooltip("범위 판정에 쓰는 몸통 반경. 칼이나 투구처럼 튀어나온 부분은 제외한다.")]
    [SerializeField, Min(0f)] private float _bodyRadius = 0.3f;

    public MonsterData Data => _data;
    public int CurrentHp { get; private set; }
    public int MaxHp => _data.MaxHp;
    public int ExperienceReward => _data.ExperienceReward;
    public float BodyRadius => _bodyRadius;
    public bool IsDead => CurrentHp <= 0;

    private void OnEnable()
    {
        CurrentHp = _data.MaxHp;
    }

    /// <summary>
    /// 피해를 받는다. 이번 피해로 죽었으면 true를 돌려준다.
    /// 이미 죽은 몬스터는 피해를 무시한다.
    /// </summary>
    public bool TakeDamage(int damage)
    {
        if (IsDead)
            return false;

        CurrentHp -= damage;

        if (IsDead)
        {
            gameObject.SetActive(false);
            return true;
        }

        _healthBar.Show(CurrentHp, MaxHp);
        return false;
    }
}
