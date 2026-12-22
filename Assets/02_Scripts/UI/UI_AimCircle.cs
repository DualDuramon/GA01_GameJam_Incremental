using UnityEngine;

/// <summary>
/// 조준 원을 LineRenderer로 그린다. 선의 바깥쪽 끝이 공격 반경과 일치한다.
/// 오브젝트는 X축 90도로 눕혀 두고, 원은 로컬 XY 평면에 그린다.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class UI_AimCircle : MonoBehaviour
{
    private const int SegmentCount = 64;

    [SerializeField] private float _groundOffset = 0.05f;
    [SerializeField] private Color _readyColor = new(1f, 0.55f, 0.15f, 1f);
    [SerializeField] private Color _cooldownColor = new(1f, 0.55f, 0.15f, 0.25f);

    private LineRenderer _line;
    private float _drawnRadius = -1f;

    private void Awake()
    {
        _line = GetComponent<LineRenderer>();
        _line.useWorldSpace = false;
        _line.loop = true;
        _line.positionCount = SegmentCount;
        _line.enabled = false;
    }

    public void Show(Vector3 center, float radius, bool isReady)
    {
        transform.position = center + Vector3.up * _groundOffset;

        if (!Mathf.Approximately(radius, _drawnRadius))
        {
            _drawnRadius = radius;
            float lineRadius = Mathf.Max(0f, radius - _line.widthMultiplier * 0.5f);

            for (int i = 0; i < SegmentCount; i++)
            {
                float angle = i * Mathf.PI * 2f / SegmentCount;
                var point = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * lineRadius;
                _line.SetPosition(i, point);
            }
        }

        Color color = isReady ? _readyColor : _cooldownColor;
        _line.startColor = color;
        _line.endColor = color;
        _line.enabled = true;
    }

    public void Hide()
    {
        _line.enabled = false;
    }
}
