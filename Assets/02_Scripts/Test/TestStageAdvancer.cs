using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 테스트용. ' 키를 누르면 성장 단계를 1 올리고 저장한다. 이미 나온 해골과 화면의 단계 숫자는 다음 필드부터 바뀐다.
/// 다른 스크립트는 이 스크립트를 참조하지 않는다. 씬에서 빼고 파일을 지우면 제거가 끝난다.
/// </summary>
public class TestStageAdvancer : MonoBehaviour
{
    [SerializeField] private FieldManager _fieldManager;

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.quoteKey.wasPressedThisFrame)
            return;

        // 보스전에서 올리면 보스의 능력치와 보상의 단계가 어긋난다.
        if (!_fieldManager.IsHunting)
            return;

        PlayerData playerData = PlayerDataManager.Instance.Data;
        playerData.Progress.AdvanceStage();
        playerData.RequestSave(SaveTiming.Immediate);
        Debug.Log($"테스트: 성장 단계 {playerData.Progress.Stage}");
    }
}
