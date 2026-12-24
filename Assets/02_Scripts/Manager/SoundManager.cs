using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// 효과음과 배경음을 재생한다. 배경음이 씬을 넘어 이어지도록 하나만 살아남는다.
/// 에디터에서 어느 씬을 실행해도 되도록 두 씬에 모두 놓으며, 나중에 열린 씬의 것은 스스로 파괴된다.
/// </summary>
public class SoundManager : MonoBehaviour
{
    private const string BgmVolumeParameter = "BgmVolume";
    private const string SfxVolumeParameter = "SfxVolume";
    private const float SilentDecibel = -80f;

    [SerializeField] private SoundData _data;
    [SerializeField] private AudioMixer _mixer;

    [Header("효과음")]
    [SerializeField] private AudioMixerGroup _sfxGroup;
    [Tooltip("동시에 낼 수 있는 효과음 수. 모자라면 가장 먼저 시작한 소리를 끊고 쓴다.")]
    [SerializeField, Min(1)] private int _sfxSourceCount = 24;

    [Header("배경음")]
    [SerializeField] private AudioSource _bgmSource;
    [Tooltip("이전 곡이 사라지는 시간이자 새 곡이 커지는 시간(초).")]
    [SerializeField, Min(0.01f)] private float _bgmFadeDuration = 0.5f;

    private readonly Dictionary<SfxType, float> _lastPlayTimes = new();

    // 먼저 재생한 것이 앞에 오도록, 쓸 때마다 맨 뒤로 옮긴다.
    private readonly List<AudioSource> _sfxSources = new();

    // 줄어드는 중인 이전 곡이 아니라 마지막으로 요청받은 곡이다.
    private AudioClip _bgmClip;
    private Sequence _bgmFade;

    public static SoundManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        for (int i = 0; i < _sfxSourceCount; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = _sfxGroup;
            _sfxSources.Add(source);
        }
    }

    public void Play(SfxType type)
    {
        if (!_data.TryGetSfx(type, out SoundData.SfxEntry entry))
        {
            Debug.LogWarning($"{_data.name}: {type}의 클립이 없습니다.", _data);
            return;
        }

        // 한 프레임에 수십 번 겹치면 소리가 깨진다.
        bool isTooSoon = _lastPlayTimes.TryGetValue(type, out float lastPlayTime)
            && Time.unscaledTime - lastPlayTime < entry.MinInterval;

        if (isTooSoon)
            return;

        _lastPlayTimes[type] = Time.unscaledTime;

        // 음높이는 AudioSource마다 하나라서, 함께 쓰는 PlayOneShot 대신 소리마다 하나씩 쓴다.
        AudioSource source = TakeSfxSource();
        source.clip = entry.Clip;
        source.volume = entry.Volume;
        source.pitch = 1f + Random.Range(-_data.PitchVariation, _data.PitchVariation);
        source.Play();
    }

    /// <summary>
    /// 이전 곡을 줄여 끈 뒤 새 곡을 키운다. 이미 나오는 곡이면 처음으로 되돌리지 않고 그대로 둔다.
    /// </summary>
    public void PlayBgm(BgmType type)
    {
        if (!_data.TryGetBgm(type, out SoundData.BgmEntry entry))
        {
            Debug.LogWarning($"{_data.name}: {type}의 클립이 없습니다.", _data);
            return;
        }

        if (_bgmClip == entry.Clip)
            return;

        _bgmClip = entry.Clip;
        _bgmFade?.Kill();

        // 메뉴가 게임을 멈춘 동안에도 움직이도록 시간 배율을 무시한다.
        _bgmFade = DOTween.Sequence()
            .SetUpdate(true)
            .SetLink(gameObject);

        if (_bgmSource.isPlaying)
        {
            _bgmFade.Append(_bgmSource.DOFade(0f, _bgmFadeDuration));
        }

        _bgmFade
            .AppendCallback(() =>
            {
                _bgmSource.clip = entry.Clip;
                _bgmSource.volume = 0f;
                _bgmSource.Play();
            })
            .Append(_bgmSource.DOFade(entry.Volume, _bgmFadeDuration));
    }

    /// <summary>
    /// 음량은 OptionData의 범위(0~100)로 받는다. 재생 중인 소리에도 바로 적용된다.
    /// </summary>
    public void SetBgmVolume(int volume)
    {
        _mixer.SetFloat(BgmVolumeParameter, ToDecibel(volume));
    }

    /// <inheritdoc cref="SetBgmVolume"/>
    public void SetSfxVolume(int volume)
    {
        _mixer.SetFloat(SfxVolumeParameter, ToDecibel(volume));
    }

    private AudioSource TakeSfxSource()
    {
        int index = Mathf.Max(0, _sfxSources.FindIndex(candidate => !candidate.isPlaying));
        AudioSource source = _sfxSources[index];

        _sfxSources.RemoveAt(index);
        _sfxSources.Add(source);
        return source;
    }

    private static float ToDecibel(int volume)
    {
        // 0의 로그는 음의 무한대라서 따로 다룬다.
        return volume <= OptionData.MinVolume
            ? SilentDecibel
            : 20f * Mathf.Log10((float)volume / OptionData.MaxVolume);
    }
}
