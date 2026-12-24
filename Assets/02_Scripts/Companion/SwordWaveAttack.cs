using UnityEngine;

/// <summary>
/// 전사의 공격. 가장 많이 맞는 줄을 골라 화면을 가로지르는 검기를 날린다.
/// </summary>
public class SwordWaveAttack : MonoBehaviour, ICompanionAttack
{
    [SerializeField] private MonsterSpawner _monsterSpawner;
    [SerializeField] private MonsterRegistry _monsterRegistry;
    [SerializeField] private SwordWave _swordWavePrefab;
    [SerializeField] private Camera _camera;
    [SerializeField] private CameraShaker _cameraShaker;

    [Tooltip("화면 가운데에서 양옆으로 지나가는 최소 거리. 화면이 좁아도 전장 끝의 군집까지 지나가게 한다.")]
    [SerializeField, Min(0f)] private float _minHalfDistance = 30f;

    // 주기가 지나가는 시간보다 훨씬 길어 하나만 떠 있다. 다 지나가면 스스로 파괴되어 비어 있을 수 있다.
    private SwordWave _wave;

    public bool TryAttack(in CompanionAttackData data)
    {
        float width = data.Range;
        bool hasTarget = CompanionTargeting.TryPick(
            _monsterSpawner.CurrentClusters,
            _monsterRegistry.Monsters,
            (monster, center) => SwordWave.IsInBand(monster, center, width),
            out Vector3 target);

        if (!hasTarget)
            return false;

        float cameraX = _camera.transform.position.x;
        var bandCenter = new Vector3(cameraX, target.y, target.z);

        // 화면은 멀수록 넓게 비추므로 띠의 뒤쪽 끝에서 잰다.
        Vector3 farEdge = bandCenter + Vector3.forward * (width * 0.5f);
        float depth = _camera.WorldToViewportPoint(farEdge).z;
        float screenRightX = _camera.ViewportToWorldPoint(new Vector3(1f, 0.5f, depth)).x;
        float halfDistance = Mathf.Max(_minHalfDistance, screenRightX - cameraX);

        _wave = Instantiate(_swordWavePrefab);
        _wave.Launch(data, bandCenter, halfDistance, _monsterRegistry, _cameraShaker);
        return true;
    }

    public void Cancel()
    {
        if (_wave != null)
        {
            _wave.Cancel();
        }
    }
}
