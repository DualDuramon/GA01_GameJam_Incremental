using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 조준 원을 URP Decal로 바닥에 투영한다.
/// 링은 공격 반경에 고정하고, 안쪽 원판은 재발사 진행도에 따라 중심에서 차올라 발사 준비 완료를 알린다.
/// 오브젝트는 X축 90도로 눕혀 두어 데칼이 아래(+Z)를 향한다.
/// </summary>
public class UI_AimCircle : MonoBehaviour
{
    // AimRing.png의 링 두께(반경 대비). 원판은 이 링의 안쪽 끝까지만 차오른다.
    private const float RingThickness = 0.03f;

    [SerializeField] private DecalProjector _ring;
    [SerializeField] private DecalProjector _fill;
    [SerializeField, Min(0.1f)] private float _projectionDepth = 1f;
    [SerializeField, Range(0f, 1f)] private float _waitingFade = 0.4f;

    private bool _isShown;

    private void Awake()
    {
        SetProjectorsEnabled(false);
    }

    /// <param name="progress">재발사 진행도. 0은 막 발사한 직후, 1은 발사 준비 완료.</param>
    public void Show(Vector3 center, float radius, float progress)
    {
        transform.position = center;

        float fade = progress >= 1f ? 1f : _waitingFade;
        _ring.fadeFactor = fade;
        _fill.fadeFactor = fade;
        _ring.size = new Vector3(radius * 2f, radius * 2f, _projectionDepth);

        float fillDiameter = radius * 2f * (1f - RingThickness) * Mathf.Clamp01(progress);
        _fill.enabled = fillDiameter > 0.01f;
        _fill.size = new Vector3(fillDiameter, fillDiameter, _projectionDepth);

        if (_isShown)
            return;

        _isShown = true;
        _ring.enabled = true;
    }

    public void Hide()
    {
        if (!_isShown)
            return;

        _isShown = false;
        SetProjectorsEnabled(false);
    }

    private void SetProjectorsEnabled(bool isEnabled)
    {
        _ring.enabled = isEnabled;
        _fill.enabled = isEnabled;
    }
}
