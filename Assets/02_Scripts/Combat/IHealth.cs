using System;

/// <summary>
/// HP 바가 읽는 값과 피격 알림. 보스와 마법사가 같은 HP 바를 쓰기 위한 약속이다.
/// </summary>
public interface IHealth
{
    event Action<double> Damaged;

    double CurrentHp { get; }
    double MaxHp { get; }
}
