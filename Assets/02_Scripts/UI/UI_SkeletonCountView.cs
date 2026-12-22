using TMPro;
using UnityEngine;

/// <summary>
/// 살아 있는 해골 수를 필드 limit과 함께 "해골 128 / 160" 형식으로 표시한다.
/// </summary>
public class UI_SkeletonCountView : MonoBehaviour
{
    [SerializeField] private MonsterRegistry _monsterRegistry;
    [SerializeField] private FieldData _fieldData;
    [SerializeField] private TMP_Text _text;

    private void OnEnable()
    {
        _monsterRegistry.AliveCountChanged += Refresh;
        Refresh(_monsterRegistry.AliveCount);
    }

    private void OnDisable()
    {
        _monsterRegistry.AliveCountChanged -= Refresh;
    }

    private void Refresh(int aliveCount)
    {
        _text.text = $"해골 {aliveCount} / {_fieldData.MonsterLimit}";
    }
}
