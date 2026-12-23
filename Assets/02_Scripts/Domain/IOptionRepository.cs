/// <summary>
/// 옵션의 읽기와 쓰기. 게임 데이터와 따로 저장한다.
/// </summary>
public interface IOptionRepository
{
    /// <summary>
    /// 저장된 값이 없거나 잘못되었으면 false를 돌려준다.
    /// </summary>
    bool TryLoad(out OptionData option);

    /// <summary>
    /// 바로 기록한다. 저장하지 못했으면 false를 돌려준다.
    /// </summary>
    bool Save(OptionData option);
}
