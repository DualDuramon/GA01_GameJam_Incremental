/// <summary>
/// 옵션을 이 기기에 저장한다.
/// </summary>
public class LocalOptionRepository : IOptionRepository
{
    private readonly PlayerPrefsStore _store;

    public LocalOptionRepository(PlayerPrefsStore store)
    {
        _store = store;
    }

    public bool TryLoad(out OptionData option)
    {
        return _store.TryRead(PlayerPrefsStore.OptionKey, out option)
            && IsValid(option.BgmVolume)
            && IsValid(option.SfxVolume);
    }

    public bool Save(OptionData option)
    {
        return _store.Write(PlayerPrefsStore.OptionKey, option) && _store.Commit();
    }

    private static bool IsValid(int volume)
    {
        return volume >= OptionData.MinVolume && volume <= OptionData.MaxVolume;
    }
}
