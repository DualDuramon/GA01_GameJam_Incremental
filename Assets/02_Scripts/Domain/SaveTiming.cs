/// <summary>
/// 저장이 얼마나 급한지. 재화 획득은 요청하지 않아도 PlayerData가 알아챈다.
/// </summary>
public enum SaveTiming
{
    /// <summary>
    /// 기다리지 않고 보낸다. 다시 보내기를 기다리는 중이어도 마찬가지다.
    /// </summary>
    Immediate,

    /// <summary>
    /// 연달아 요청하면 첫 번째만 바로 보내고 나머지는 묶는다.
    /// </summary>
    Batched,
}
