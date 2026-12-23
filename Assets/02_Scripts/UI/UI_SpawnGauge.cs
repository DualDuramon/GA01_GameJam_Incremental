using TMPro;
using UnityEngine;

/// <summary>
/// 다음 소환까지 남은 시간을 "다음 소환 12초" 형식과 게이지로 표시한다.
/// 시작 알림을 받으면 스스로 줄어들고, 멈추면 가득 찬 상태로 기다린다.
/// </summary>
public class UI_SpawnGauge : MonoBehaviour
{
    [SerializeField] private MonsterSpawner _monsterSpawner;
    [SerializeField] private FieldData _fieldData;
    [SerializeField] private TMP_Text _text;

    [Tooltip("가득 찼을 때의 크기를 가진 채움 막대.")]
    [SerializeField] private RectTransform _fill;

    [Tooltip("채움 막대를 자르는 마스크. 가로 길이로 남은 시간의 비율을 나타낸다.")]
    [SerializeField] private RectTransform _fillMask;

    private bool _isCounting;
    private float _duration;
    private float _endTime;
    private int _shownSeconds = -1;

    private void OnEnable()
    {
        _monsterSpawner.CountdownStarted += HandleCountdownStarted;
        _monsterSpawner.CountdownStopped += HandleCountdownStopped;

        // HUD는 소환이 멈춰 있는 전환 중에만 다시 켜진다.
        HandleCountdownStopped();
    }

    private void OnDisable()
    {
        _monsterSpawner.CountdownStarted -= HandleCountdownStarted;
        _monsterSpawner.CountdownStopped -= HandleCountdownStopped;
    }

    private void Update()
    {
        if (_isCounting)
        {
            Refresh(Mathf.Max(0f, _endTime - Time.time), _duration);
        }
    }

    private void HandleCountdownStarted(float duration)
    {
        _isCounting = true;
        _duration = duration;
        _endTime = Time.time + duration;
        Refresh(duration, duration);
    }

    private void HandleCountdownStopped()
    {
        _isCounting = false;
        Refresh(_fieldData.SpawnInterval, _fieldData.SpawnInterval);
    }

    private void Refresh(float remaining, float duration)
    {
        _fillMask.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Horizontal,
            _fill.rect.width * (remaining / duration));

        int seconds = Mathf.CeilToInt(remaining);

        if (seconds == _shownSeconds)
            return;

        _shownSeconds = seconds;
        _text.text = $"다음 소환 {seconds}초";
    }
}
