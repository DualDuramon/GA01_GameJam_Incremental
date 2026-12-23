using TMPro;
using UnityEngine;

/// <summary>
/// 현재 Jam을 "Jam 5" 형식으로 표시한다.
/// </summary>
public class UI_JamView : MonoBehaviour
{
    [SerializeField] private TMP_Text _text;

    private Wallet _wallet;

    private void OnEnable()
    {
        // 꺼질 때 매니저가 이미 파괴되었을 수 있으므로 구독한 지갑을 보관한다.
        _wallet = CurrencyManager.Instance.Wallet;
        _wallet.JamChanged += Refresh;
        Refresh(_wallet.Jam);
    }

    private void OnDisable()
    {
        _wallet.JamChanged -= Refresh;
    }

    private void Refresh(double jam)
    {
        _text.text = $"Jam {NumberFormatter.FormatFloor(jam)}";
    }
}
