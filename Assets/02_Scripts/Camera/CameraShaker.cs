using System;
using UnityEngine;

/// <summary>
/// 카메라를 소·중·대 세 가지로 흔든다. 겹치면 그 순간 가장 센 것 하나만 보인다.
/// 조준과 검기 경로는 Update에서 카메라 위치로 계산하므로, 다른 Update보다 먼저 원래 자리로 되돌리고
/// 그릴 때만 흔든다. 데미지 숫자와 체력 UI가 카메라의 회전을 따라가므로 회전은 바꾸지 않는다.
/// </summary>
[DefaultExecutionOrder(-100)]
public class CameraShaker : MonoBehaviour
{
    [Serializable]
    private struct Preset
    {
        [Tooltip("화면이 가장 많이 밀리는 거리(월드 유닛). 1080p에서 1이 약 37px이다.")]
        [Min(0f)] public float Strength;
        [Tooltip("잦아들 때까지의 시간(초). 연사 간격보다 짧아야 흔들림이 이어지지 않는다.")]
        [Min(0.01f)] public float Duration;
    }

    [SerializeField] private Preset _small = new() { Strength = 0.24f, Duration = 0.15f };
    [SerializeField] private Preset _medium = new() { Strength = 0.54f, Duration = 0.25f };
    [SerializeField] private Preset _large = new() { Strength = 0.675f, Duration = 0.45f };

    [Tooltip("흔들리는 빠르기. 클수록 잘게 떨린다.")]
    [SerializeField, Min(0f)] private float _frequency = 25f;

    private Vector3 _restPosition;
    private Preset _current;
    private float _remainingTime;

    private float CurrentStrength => _remainingTime > 0f
        ? _current.Strength * (_remainingTime / _current.Duration)
        : 0f;

    private void Awake()
    {
        _restPosition = transform.localPosition;
    }

    private void OnDisable()
    {
        _remainingTime = 0f;
        transform.localPosition = _restPosition;
    }

    private void Update()
    {
        transform.localPosition = _restPosition;
    }

    private void LateUpdate()
    {
        if (_remainingTime <= 0f)
            return;

        // 게임 시간을 쓰므로 일시정지하면 흔들림도 그 자리에서 멈춘다.
        float time = Time.time * _frequency;
        var noise = new Vector3(
            Mathf.PerlinNoise(time, 0f) * 2f - 1f,
            Mathf.PerlinNoise(0f, time) * 2f - 1f,
            0f);

        Vector3 offset = Vector3.ClampMagnitude(noise, 1f) * CurrentStrength;
        transform.localPosition = _restPosition + transform.localRotation * offset;

        // 흔든 뒤에 줄여야 매 프레임 다시 부르는 흔들림(검기)이 약해지지 않는다.
        _remainingTime -= Time.deltaTime;
    }

    /// <summary>
    /// 지금 남은 흔들림보다 약하면 무시한다. 매 프레임 부르면 같은 세기로 이어지고, 멈추면 잦아든다.
    /// </summary>
    public void Play(CameraShakeType type)
    {
        Preset preset = type switch
        {
            CameraShakeType.Small => _small,
            CameraShakeType.Medium => _medium,
            CameraShakeType.Large => _large,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
        };

        if (preset.Strength < CurrentStrength)
            return;

        _current = preset;
        _remainingTime = preset.Duration;
    }
}
