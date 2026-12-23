using System;
using TMPro;
using UnityEngine;

/// <summary>
/// 화면 위쪽의 HP 바. "해골 왕 HP 315 / 450" 형식으로 표시한다. 보스와 마법사가 함께 쓴다.
/// 대상은 켜지기 전에 Bind로 받는다.
/// </summary>
public class UI_HpGauge : MonoBehaviour
{
    [SerializeField] private string _ownerName;
    [SerializeField] private TMP_Text _text;

    [Tooltip("가득 찼을 때의 크기를 가진 채움 막대.")]
    [SerializeField] private RectTransform _fill;

    [Tooltip("채움 막대를 자르는 마스크. 가로 길이로 남은 HP 비율을 나타낸다.")]
    [SerializeField] private RectTransform _fillMask;

    private IHealth _health;

    private void OnEnable()
    {
        _health.Damaged += HandleDamaged;
        Refresh();
    }

    private void OnDisable()
    {
        _health.Damaged -= HandleDamaged;
    }

    /// <summary>
    /// 꺼져 있는 동안 부른다.
    /// </summary>
    public void Bind(IHealth health)
    {
        _health = health;
    }

    private void HandleDamaged(double damage)
    {
        Refresh();
    }

    private void Refresh()
    {
        double currentHp = Math.Max(0d, _health.CurrentHp);
        float ratio = Mathf.Clamp01((float)(currentHp / _health.MaxHp));

        _fillMask.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, _fill.rect.width * ratio);
        _text.text = $"{_ownerName} HP {NumberFormatter.FormatFloor(currentHp)}"
            + $" / {NumberFormatter.FormatFloor(_health.MaxHp)}";
    }
}
