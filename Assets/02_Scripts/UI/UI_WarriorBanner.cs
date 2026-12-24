using DG.Tweening;
using UnityEngine;

/// <summary>
/// 화면 밖에 있는 전사의 컷인 배너. 해금할 때와 검기를 날릴 때 왼쪽에서 들어왔다가 다시 나간다.
/// 연사를 끊지 않도록 클릭은 통과시킨다.
/// </summary>
public class UI_WarriorBanner : MonoBehaviour
{
    [SerializeField] private Companion _warrior;

    [Header("연출")]
    [SerializeField, Min(0.01f)] private float _enterDuration = 0.25f;
    [Tooltip("다 들어온 뒤 나가기 시작할 때까지의 시간(초).")]
    [SerializeField, Min(0f)] private float _stayDuration = 1.2f;
    [SerializeField, Min(0.01f)] private float _exitDuration = 0.3f;

    private UpgradeManager _manager;
    private RectTransform _rectTransform;
    private float _shownX;
    private float _hiddenX;
    private Sequence _sequence;

    private void Awake()
    {
        // 프리팹에는 다 들어온 자리에 놓여 있다.
        _rectTransform = (RectTransform)transform;
        _shownX = _rectTransform.anchoredPosition.x;

        // 피벗과 앵커가 왼쪽 끝이라 폭만큼 옮기면 화면 밖으로 완전히 나간다.
        _hiddenX = -_rectTransform.rect.width;
    }

    private void OnEnable()
    {
        // 꺼질 때 매니저가 이미 파괴되었을 수 있으므로 구독한 대상을 보관한다.
        _manager = UpgradeManager.Instance;
        _manager.Changed += HandleUpgradeChanged;
        _warrior.AttackStarted += Play;

        _rectTransform.anchoredPosition = new Vector2(_hiddenX, _rectTransform.anchoredPosition.y);
    }

    private void OnDisable()
    {
        _manager.Changed -= HandleUpgradeChanged;
        _warrior.AttackStarted -= Play;
        _sequence?.Kill();
    }

    private void HandleUpgradeChanged(UpgradeType type)
    {
        // 산 뒤의 레벨이 1이면 방금 해금한 것이다.
        if (type == UpgradeType.Warrior && _manager.Levels.GetLevel(type) == 1)
        {
            Play();
        }
    }

    // 나오는 중에 다시 부르면 지금 자리에서 이어서 들어온다.
    private void Play()
    {
        _sequence?.Kill();
        _sequence = DOTween.Sequence()
            .Append(_rectTransform.DOAnchorPosX(_shownX, _enterDuration).SetEase(Ease.OutCubic))
            .AppendInterval(_stayDuration)
            .Append(_rectTransform.DOAnchorPosX(_hiddenX, _exitDuration).SetEase(Ease.InCubic))
            .SetLink(gameObject);
    }
}
