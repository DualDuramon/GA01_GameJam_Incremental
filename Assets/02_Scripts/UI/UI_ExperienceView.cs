using TMPro;
using UnityEngine;

/// <summary>
/// 현재 경험치를 숫자로 표시한다. 재화 종류는 옆의 아이콘으로 구분한다. 내림과 줄여 쓰기는 Experience가 맡는다.
/// </summary>
public class UI_ExperienceView : MonoBehaviour
{
    [SerializeField] private TMP_Text _text;

    private Wallet _wallet;

    private void OnEnable()
    {
        // 꺼질 때 매니저가 이미 파괴되었을 수 있으므로 구독한 지갑을 보관한다.
        _wallet = CurrencyManager.Instance.Wallet;
        _wallet.ExperienceChanged += Refresh;
        Refresh(_wallet.Experience);
    }

    private void OnDisable()
    {
        _wallet.ExperienceChanged -= Refresh;
    }

    private void Refresh(Experience experience)
    {
        _text.text = experience.ToString();
    }
}
