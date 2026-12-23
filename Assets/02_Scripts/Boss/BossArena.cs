using UnityEngine;

/// <summary>
/// 보스가 순간이동할 수 있는 사각형 영역. 중심은 이 오브젝트의 위치이며, 회전은 쓰지 않는다.
/// 절벽, 장식물, HUD에 보스의 몸이 가리지 않는 곳만 덮도록 크기를 맞춘다.
/// </summary>
public class BossArena : MonoBehaviour
{
    private const int MaxPositionAttempts = 20;

    [Tooltip("영역의 가로(X)와 세로(Z) 길이.")]
    [SerializeField] private Vector2 _size = new(18f, 7.5f);

    public Vector3 Center => transform.position;

    /// <summary>
    /// 지금 자리에서 최소 거리 이상 떨어진 무작위 위치를 찾는다. 찾지 못하면 false를 돌려준다.
    /// </summary>
    public bool TryPickPosition(Vector3 current, float minDistance, out Vector3 position)
    {
        for (int i = 0; i < MaxPositionAttempts; i++)
        {
            position = Center + new Vector3(
                Random.Range(-0.5f, 0.5f) * _size.x,
                0f,
                Random.Range(-0.5f, 0.5f) * _size.y);

            float dx = position.x - current.x;
            float dz = position.z - current.z;

            if (dx * dx + dz * dz >= minDistance * minDistance)
                return true;
        }

        position = current;
        return false;
    }

    // 영역은 에디터에서만 보인다. 선택하지 않아도 그린다.
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(transform.position, new Vector3(_size.x, 0f, _size.y));
    }
}
