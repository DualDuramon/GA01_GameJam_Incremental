using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 테스트용. ] 키를 누르면 경험치를 준다. 다른 획득과 똑같이 획득 배율이 곱해진다.
/// 다른 스크립트는 이 스크립트를 참조하지 않는다. 씬에서 빼고 파일을 지우면 제거가 끝난다.
/// </summary>
public class TestExperienceGranter : MonoBehaviour
{
    [SerializeField] private double _amount = 10000d;

    private void OnValidate()
    {
        _amount = Math.Max(0d, _amount);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.rightBracketKey.wasPressedThisFrame)
            return;

        CurrencyManager.Instance.GainExperience(new Experience(_amount));
    }
}
