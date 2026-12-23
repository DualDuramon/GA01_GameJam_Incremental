/// <summary>
/// 저장소들이 함께 쓰는 저장 공간. 여러 저장소가 쓴 값을 한 번에 기록한다.
/// </summary>
public interface ISaveStore
{
    /// <summary>
    /// 지금까지 쓴 값을 기록한다. 기록하지 못했으면 false를 돌려준다.
    /// </summary>
    bool Commit();

    /// <summary>
    /// 읽지 못한 게임 데이터의 원본을 따로 남긴다. 원본이 없으면 아무것도 하지 않는다.
    /// </summary>
    void BackUpOriginals();
}
