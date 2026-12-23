using UnityEngine;

/// <summary>
/// 범위 공격에 맞을 수 있는 대상. 명단(MonsterRegistry)은 이 약속만 보고 피해를 준다.
/// 명단에 든 대상은 파괴하지 않고 끄기만 한다. 파괴할 때는 먼저 명단에서 뺀다.
/// </summary>
public interface IDamageable
{
    /// <summary>범위 판정에 쓰는 바닥 위치.</summary>
    Vector3 Position { get; }

    /// <summary>범위 판정에 쓰는 몸통 반경.</summary>
    float BodyRadius { get; }

    /// <summary>데미지 숫자를 띄울 위치.</summary>
    Vector3 DamageTextPosition { get; }

    /// <summary>
    /// 피해를 받는다. 이번 피해로 죽었으면 true를 돌려준다.
    /// </summary>
    bool TakeDamage(double damage);
}
