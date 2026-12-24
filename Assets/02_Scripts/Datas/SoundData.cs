using System;
using UnityEngine;

/// <summary>
/// 효과음과 배경음 종류마다의 클립과 음량. 실행 중에는 읽기만 한다. 플레이 중에 바꾼 값은 다음 재생부터 적용된다.
/// </summary>
[CreateAssetMenu(fileName = "SoundData", menuName = "Data/Sound Data")]
public class SoundData : ScriptableObject
{
    [Tooltip("재생할 때마다 음높이를 무작위로 바꾸는 폭. 0.05면 ±5%다.")]
    [SerializeField, Range(0f, 0.5f)] private float _pitchVariation = 0.05f;

    [SerializeField] private SfxEntry[] _sfxEntries;
    [SerializeField] private BgmEntry[] _bgmEntries;

    public float PitchVariation => _pitchVariation;

    /// <summary>
    /// 항목이 없거나 클립이 비어 있으면 false를 돌려준다.
    /// </summary>
    public bool TryGetSfx(SfxType type, out SfxEntry entry)
    {
        entry = Array.Find(_sfxEntries, candidate => candidate.Type == type);
        return entry != null && entry.Clip != null;
    }

    /// <summary>
    /// 항목이 없거나 클립이 비어 있으면 false를 돌려준다.
    /// </summary>
    public bool TryGetBgm(BgmType type, out BgmEntry entry)
    {
        entry = Array.Find(_bgmEntries, candidate => candidate.Type == type);
        return entry != null && entry.Clip != null;
    }

    [Serializable]
    public class SfxEntry
    {
        [SerializeField] private SfxType _type;
        [SerializeField] private AudioClip _clip;
        [SerializeField, Range(0f, 1f)] private float _volume = 1f;

        [Tooltip("같은 소리를 다시 낼 수 있을 때까지의 시간(초). 그 안의 요청은 무시한다. 0이면 제한하지 않는다.")]
        [SerializeField, Min(0f)] private float _minInterval;

        public SfxType Type => _type;
        public AudioClip Clip => _clip;
        public float Volume => _volume;
        public float MinInterval => _minInterval;
    }

    [Serializable]
    public class BgmEntry
    {
        [SerializeField] private BgmType _type;
        [Tooltip("끝나면 처음부터 반복한다.")]
        [SerializeField] private AudioClip _clip;
        [SerializeField, Range(0f, 1f)] private float _volume = 1f;

        public BgmType Type => _type;
        public AudioClip Clip => _clip;
        public float Volume => _volume;
    }
}
