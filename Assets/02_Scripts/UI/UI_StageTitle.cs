using TMPro;
using UnityEngine;

/// <summary>
/// 성장 단계를 "성장 단계 01" 형식으로 표시한다. 켜질 때 한 번만 읽으므로,
/// 보스를 이겨도 화면이 어두워져 HUD가 바뀔 때까지 이전 단계를 유지한다.
/// </summary>
public class UI_StageTitle : MonoBehaviour
{
    [SerializeField] private TMP_Text _text;

    [Tooltip("단계 앞에 붙일 문구. 보스전에서는 \"보스전 · \"을 쓴다.")]
    [SerializeField] private string _prefix;

    private void OnEnable()
    {
        _text.text = $"{_prefix}성장 단계 {ProgressManager.Instance.Progress.Stage:00}";
    }
}
