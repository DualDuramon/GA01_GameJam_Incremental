using UnityEngine;

/// <summary>
/// 머리 위 체력 UI. 피격되면 일정 시간 보여 주고, 다시 맞으면 시간을 새로 센다.
/// 몬스터가 죽으면 바로 숨고, 다시 켜지면 숨긴 상태로 시작한다.
/// </summary>
public class UI_MonsterHealthBar : MonoBehaviour
{
    [SerializeField] private GameObject _visual;

    [Tooltip("왼쪽 끝에 피벗이 있는 채움 막대. X 크기로 남은 HP 비율을 나타낸다.")]
    [SerializeField] private Transform _fill;

    [SerializeField, Min(0f)] private float _visibleDuration = 3f;

    private Transform _cameraTransform;
    private float _hideTime;

    private void Awake()
    {
        _cameraTransform = Camera.main.transform;
    }

    private void OnEnable()
    {
        _visual.SetActive(false);
    }

    private void LateUpdate()
    {
        if (!_visual.activeSelf)
            return;

        if (Time.time >= _hideTime)
        {
            _visual.SetActive(false);
            return;
        }

        transform.rotation = _cameraTransform.rotation;
    }

    public void Show(double currentHp, double maxHp)
    {
        float ratio = Mathf.Clamp01((float)(currentHp / maxHp));
        _fill.localScale = new Vector3(ratio, 1f, 1f);

        _hideTime = Time.time + _visibleDuration;
        _visual.SetActive(true);
        transform.rotation = _cameraTransform.rotation;
    }

    public void Hide()
    {
        _visual.SetActive(false);
    }
}
