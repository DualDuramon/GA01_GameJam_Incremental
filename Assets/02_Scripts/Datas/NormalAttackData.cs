using UnityEngine;

/// <summary>
/// 노멀 공격(1단계 단발 운석)의 밸런스 수치. 실행 중에는 읽기만 한다.
/// </summary>
[CreateAssetMenu(fileName = "NormalAttackData", menuName = "Data/Normal Attack Data")]
public class NormalAttackData : ScriptableObject
{
    [SerializeField, Min(0)] private int _damage = 4;
    [SerializeField, Min(0.1f)] private float _radius = 3.2f;
    [SerializeField, Min(0.05f)] private float _cooldown = 0.9f;
    [SerializeField, Min(0.05f)] private float _fallDuration = 0.5f;

    public int Damage => _damage;
    public float Radius => _radius;
    public float Cooldown => _cooldown;
    public float FallDuration => _fallDuration;
}
