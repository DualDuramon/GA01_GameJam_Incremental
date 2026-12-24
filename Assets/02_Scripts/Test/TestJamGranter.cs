using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 테스트용. [ 키를 누르면 Jam을 준다. 획득 배율은 곱하지 않는다.
/// 다른 스크립트는 이 스크립트를 참조하지 않는다. 씬에서 빼고 파일을 지우면 제거가 끝난다.
/// </summary>
public class TestJamGranter : MonoBehaviour
{
    [SerializeField] private double _amount = 10d;

    private void OnValidate()
    {
        _amount = Math.Max(0d, _amount);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.leftBracketKey.wasPressedThisFrame)
            return;

        CurrencyManager.Instance.GainJam(_amount);
    }
}
