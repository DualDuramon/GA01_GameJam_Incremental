/// <summary>
/// 동료의 공격 부품. Companion과 같은 오브젝트에 붙인다. 언제 공격할지는 Companion이 정한다.
/// </summary>
public interface ICompanionAttack
{
    /// <summary>
    /// 노릴 적이 있으면 공격을 시작하고 true를, 없으면 아무것도 하지 않고 false를 돌려준다.
    /// </summary>
    bool TryAttack(in CompanionAttackData data);

    /// <summary>
    /// 진행 중인 공격을 피해 없이 모두 없앤다.
    /// </summary>
    void Cancel();
}
