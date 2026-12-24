using UnityEngine;

/// <summary>
/// 음량을 갖고 있다가 SoundManager에 적용하고, 옵션 창이 닫힐 때 저장한다. 두 씬이 저마다 하나씩 갖고, 열릴 때 저장된 값을 읽는다.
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

    private void Start()
    {
        // 믹서는 Awake에서 바꾼 값을 처음 값으로 되돌릴 수 있어 Start에서 적용한다.
        SoundManager.Instance.SetBgmVolume(BgmVolume);
        SoundManager.Instance.SetSfxVolume(SfxVolume);
    }

    public void SetBgmVolume(int volume)
    {
        _option.BgmVolume = volume;
        SoundManager.Instance.SetBgmVolume(volume);
    }

    public void SetSfxVolume(int volume)
    {
        _option.SfxVolume = volume;
        SoundManager.Instance.SetSfxVolume(volume);
    }

    public void Save()
    {
        _repository.Save(_option);
    }
}
