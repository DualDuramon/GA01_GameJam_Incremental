using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 테스트용. E 키를 누르면 경험치 소비를 시도하고 결과를 콘솔에 남긴다.
/// 다른 스크립트는 이 스크립트를 참조하지 않는다. 씬에서 빼고 파일을 지우면 제거가 끝난다.
/// </summary>
public class TestExperienceSpender : MonoBehaviour
{
    [SerializeField] private PlayerExperience _playerExperience;
    [SerializeField] private double _cost = 10d;

    private void OnValidate()
    {
        _cost = Math.Max(0d, _cost);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.eKey.wasPressedThisFrame)
            return;

        bool isSpent = _playerExperience.TrySpend(new Experience(_cost));
        string result = isSpent ? "성공" : "실패(부족하거나 0 이하)";
        Debug.Log($"[테스트] 경험치 {_cost} 소비 {result}. 남은 값: {_playerExperience.Current.Amount}", this);
    }
}
