using UnityEngine;

/// <summary>
/// 명단의 사망 알림마다 처치음을 내고, 해골이 죽은 자리에서 뼛조각을 튀긴다.
/// 해골마다 이펙트를 만들지 않고 파티클 시스템 하나를 함께 쓰므로, 여럿이 동시에 죽어도 오브젝트가 늘지 않는다.
/// 튀는 높이, 속도, 수명, 최대 개수는 파티클 시스템에서 조절한다.
/// </summary>
public class MonsterDeathEffect : MonoBehaviour
{
    [SerializeField] private MonsterRegistry _monsterRegistry;
    [SerializeField] private ParticleSystem _bones;

    [Tooltip("한 마리가 튀기는 개수. 파티클 렌더러의 메시 순서(두개골, 긴 뼈, 갈비뼈)와 같다.")]
    [SerializeField, Min(0)] private int[] _countsByMesh = { 1, 4, 3 };

    private void OnEnable()
    {
        _monsterRegistry.MonsterDied += HandleMonsterDied;
    }

    private void OnDisable()
    {
        _monsterRegistry.MonsterDied -= HandleMonsterDied;
    }

    private void HandleMonsterDied(IDamageable target)
    {
        // 처치음은 보스도 같은 것을 쓴다.
        SoundManager.Instance.Play(SfxType.MonsterDead);

        // 보스는 자기 사망 이펙트를 따로 쓴다.
        if (target is not Monster)
            return;

        var emitParams = new ParticleSystem.EmitParams
        {
            position = target.Position,
            applyShapeToPosition = true,
        };

        for (int i = 0; i < _countsByMesh.Length; i++)
        {
            emitParams.meshIndex = i;
            _bones.Emit(emitParams, _countsByMesh[i]);
        }
    }
}
