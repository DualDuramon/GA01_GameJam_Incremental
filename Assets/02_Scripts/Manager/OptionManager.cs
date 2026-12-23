using UnityEngine;

/// <summary>
/// 음량을 갖고 있다가 옵션 창이 닫힐 때 저장한다. 두 씬이 저마다 하나씩 갖고, 열릴 때 저장된 값을 읽는다.
/// </summary>
public class OptionManager : MonoBehaviour
{
    private IOptionRepository _repository;
    private OptionData _option;

    public int BgmVolume => _option.BgmVolume;
    public int SfxVolume => _option.SfxVolume;

    private void Awake()
    {
        _repository = new LocalOptionRepository(new PlayerPrefsStore());

        if (!_repository.TryLoad(out _option))
        {
            _option = new OptionData();
        }
    }

    public void SetBgmVolume(int volume)
    {
        _option.BgmVolume = volume;
    }

    public void SetSfxVolume(int volume)
    {
        _option.SfxVolume = volume;
    }

    public void Save()
    {
        _repository.Save(_option);
    }
}
