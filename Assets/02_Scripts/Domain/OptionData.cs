/// <summary>
/// 배경음과 효과음의 음량. 저장값에 없는 항목은 여기 적힌 처음 값이 된다.
/// </summary>
public class OptionData
{
    public const int MinVolume = 0;
    public const int MaxVolume = 100;

    public int BgmVolume { get; set; } = MaxVolume;
    public int SfxVolume { get; set; } = MaxVolume;
}
