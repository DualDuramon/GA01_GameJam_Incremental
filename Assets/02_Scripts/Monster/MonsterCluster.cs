using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 몬스터 군집의 영역. 중심은 이 오브젝트의 위치, 크기는 반경이며 움직이지 않는다.
/// 몬스터를 자식으로 두면 이 군집에 소속된다. 자식의 크기가 바뀌지 않도록 크기 배율은 1로 유지한다.
/// </summary>
public class MonsterCluster : MonoBehaviour
{
    // 바닥에서 위아래로 이 거리 안에 있는 NavMesh를 찾는다.
    private const float SampleDistance = 1f;

    // 이보다 멀리 옮겨진 점은 걸을 수 없는 곳을 골랐다는 뜻이므로 버린다.
    private const float MaxSampleOffset = 0.1f;

    [SerializeField, Min(0f)] private float _radius = 4f;

    public float Radius => _radius;

    /// <summary>
    /// 후보가 영역 안의 걸을 수 있는 곳이면 true와 함께 NavMesh 위의 점을 돌려준다.
    /// </summary>
    public bool TryGetWalkablePoint(Vector3 candidate, out Vector3 point)
    {
        point = candidate;

        if (!IsWithin(candidate, transform.position, _radius))
            return false;

        if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, SampleDistance, NavMesh.AllAreas))
            return false;

        point = hit.position;
        return IsWithin(point, candidate, MaxSampleOffset) && IsWithin(point, transform.position, _radius);
    }

    // 높이를 뺀 바닥 평면 거리로 비교한다. 공격 판정과 같은 기준이다.
    private static bool IsWithin(Vector3 position, Vector3 center, float distance)
    {
        float dx = position.x - center.x;
        float dz = position.z - center.z;

        return dx * dx + dz * dz <= distance * distance;
    }

    // 영역은 에디터에서만 보인다. 선택하지 않아도 그린다.
    private void OnDrawGizmos()
    {
        const int SegmentCount = 48;

        Gizmos.color = Color.yellow;
        Vector3 previous = transform.position + Vector3.forward * _radius;

        for (int i = 1; i <= SegmentCount; i++)
        {
            Quaternion rotation = Quaternion.Euler(0f, 360f * i / SegmentCount, 0f);
            Vector3 next = transform.position + rotation * Vector3.forward * _radius;

            Gizmos.DrawLine(previous, next);
            previous = next;
        }
    }
}
