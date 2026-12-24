using System;
using TMPro;
using UnityEngine;

/// <summary>
/// 화면 위쪽의 HP 바. "해골 왕 HP 315 / 450" 형식으로 표시한다. 보스와 마법사가 함께 쓴다.
/// 채움 막대는 맞는 즉시 줄고, 깎인 만큼 남은 잔상이 뒤따라 줄어든다. 대상은 켜지기 전에 Bind로 받는다.
/// </summary>
public class UI_HpGauge : MonoBehaviour
{
    [SerializeField] private string _ownerName;
    [SerializeField] private TMP_Text _text;

    [Tooltip("가득 찼을 때의 크기를 가진 채움 막대.")]
    [SerializeField] private RectTransform _fill;

    [Tooltip("채움 막대를 자르는 마스크. 가로 길이로 남은 HP 비율을 나타낸다.")]
    [SerializeField] private RectTransform _fillMask;

    [Header("잔상")]
    [Tooltip("채움 막대 뒤에 있는 잔상을 자르는 마스크.")]
    [SerializeField] private RectTransform _trailMask;
    [Tooltip("맞은 뒤 잔상이 줄어들기 시작할 때까지의 시간(초).")]
    [SerializeField, Min(0f)] private float _trailDelay = 0.3f;
    [SerializeField, Min(0.01f)] private float _trailDuration = 0.4f;

    private IHealth _health;
    private float _fillRatio;
    private float _trailRatio;
    private float _trailSpeed;
    private float _trailStartTime;

    private void OnEnable()
    {
        _health.Damaged += HandleDamaged;
        Refresh();

        // 지난 전투의 잔상을 이어받지 않는다.
        _trailRatio = _fillRatio;
        SetWidth(_trailMask, _trailRatio);
    }

    private void OnDisable()
    {
        _health.Damaged -= HandleDamaged;
    }

    private void Update()
    {
        if (_trailRatio <= _fillRatio || Time.time < _trailStartTime)
            return;

        _trailRatio = Mathf.MoveTowards(_trailRatio, _fillRatio, _trailSpeed * Time.deltaTime);
        SetWidth(_trailMask, _trailRatio);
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
        // 맞을 때마다 다시 기다리면 연사하는 동안 잔상이 줄지 않으므로, 멈춰 있을 때만 기다린다.
        bool isTrailIdle = _trailRatio <= _fillRatio;

        Refresh();

        if (isTrailIdle)
        {
            _trailStartTime = Time.time + _trailDelay;
        }

        _trailSpeed = (_trailRatio - _fillRatio) / _trailDuration;
    }

    private void Refresh()
    {
        double currentHp = Math.Max(0d, _health.CurrentHp);
        _fillRatio = Mathf.Clamp01((float)(currentHp / _health.MaxHp));

        SetWidth(_fillMask, _fillRatio);
        _text.text = $"{_ownerName} HP {NumberFormatter.FormatFloor(currentHp)}"
            + $" / {NumberFormatter.FormatFloor(_health.MaxHp)}";
    }

    private void SetWidth(RectTransform mask, float ratio)
    {
        mask.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, _fill.rect.width * ratio);
    }
}
