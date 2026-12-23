/// <summary>
/// 살 수 있는 강화 종류. 동료는 Jam으로 해금한 뒤 경험치로 강화한다.
/// 씬과 에셋이 숫자로 저장하므로 순서를 바꾸지 않고, 새 값은 맨 끝에 더한다.
/// </summary>
public enum UpgradeType
{
    MagicStage,
    Damage,
    SpellBook,
    Archer,
    Warrior,
}
