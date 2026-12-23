/// <summary>
/// 죽으면 경험치 구슬을 떨어뜨리는 대상. 구현하지 않으면 구슬이 나오지 않는다.
/// </summary>
public interface IExperienceDropper
{
    int SmallOrbCount { get; }
    int MediumOrbCount { get; }
    int LargeOrbCount { get; }
}
