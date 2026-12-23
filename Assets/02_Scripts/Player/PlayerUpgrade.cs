using UnityEngine;

/// <summary>
/// 강화 레벨을 전투 능력치로 바꿔 갖는다. 레벨의 원본은 UpgradeManager에 있다.
/// </summary>
public class PlayerUpgrade : MonoBehaviour
{
    private UpgradeManager _manager;

    public int MagicStage { get; private set; }
    public double Damage { get; private set; }
    public float Radius { get; private set; }
    public float Cooldown { get; private set; }
    public float FallDuration { get; private set; }

    private void OnEnable()
    {
        // 꺼질 때 매니저가 이미 파괴되었을 수 있으므로 구독한 대상을 보관한다.
        _manager = UpgradeManager.Instance;
        _manager.Changed += HandleChanged;
        Refresh();
    }

    private void OnDisable()
    {
        _manager.Changed -= HandleChanged;
    }

    private void HandleChanged(UpgradeType type)
    {
        Refresh();
    }

    private void Refresh()
    {
        MagicStage = _manager.Levels.MagicStage;
        MagicStageSpec stage = _manager.Spec.GetMagicStage(MagicStage);

        Damage = _manager.Spec.GetDamage(MagicStage, _manager.Levels.Damage);
        Radius = stage.Radius;
        Cooldown = stage.Cooldown;
        FallDuration = stage.FallDuration;
    }
}
