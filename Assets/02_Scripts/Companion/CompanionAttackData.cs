/// <summary>
/// 공격 한 번을 시작할 때 넘기는 값. 도중에 강화해도 공격은 받은 값을 끝까지 쓴다.
/// </summary>
public readonly struct CompanionAttackData
{
    public readonly double Damage;

    // 궁수에게는 원의 반경, 전사에게는 띠의 폭이다.
    public readonly float Range;
    public readonly float Duration;

    public CompanionAttackData(double damage, float range, float duration)
    {
        Damage = damage;
        Range = range;
        Duration = duration;
    }
}
