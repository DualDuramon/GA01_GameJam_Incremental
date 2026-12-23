using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 배경음과 효과음 음량을 조절하는 창. 닫을 때 저장한다.
/// 패널을 껐다 켜므로, 이 스크립트는 항상 켜져 있는 부모에 붙인다.
/// </summary>
public class UI_OptionPanel : MonoBehaviour
{
    [SerializeField] private OptionManager _optionManager;
    [SerializeField] private GameObject _panel;
    [SerializeField] private Button _closeButton;

    [Header("음량")]
    [SerializeField] private Slider _bgmSlider;
    [SerializeField] private TMP_Text _bgmText;
    [SerializeField] private Slider _sfxSlider;
    [SerializeField] private TMP_Text _sfxText;

    public bool IsOpen => _panel.activeSelf;

    private void Awake()
    {
        _closeButton.onClick.AddListener(Close);
        _bgmSlider.onValueChanged.AddListener(HandleBgmChanged);
        _sfxSlider.onValueChanged.AddListener(HandleSfxChanged);
    }

    public void Open()
    {
        _bgmSlider.SetValueWithoutNotify(_optionManager.BgmVolume);
        _sfxSlider.SetValueWithoutNotify(_optionManager.SfxVolume);
        RefreshTexts();
        _panel.SetActive(true);
    }

    private void Close()
    {
        _panel.SetActive(false);
        _optionManager.Save();
    }

    private void HandleBgmChanged(float volume)
    {
        _optionManager.SetBgmVolume(Mathf.RoundToInt(volume));
        RefreshTexts();
    }

    private void HandleSfxChanged(float volume)
    {
        _optionManager.SetSfxVolume(Mathf.RoundToInt(volume));
        RefreshTexts();
    }

    private void RefreshTexts()
    {
        _bgmText.text = _optionManager.BgmVolume.ToString();
        _sfxText.text = _optionManager.SfxVolume.ToString();
    }
}
