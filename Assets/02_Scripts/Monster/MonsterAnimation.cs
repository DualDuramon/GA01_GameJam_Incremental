using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 해골의 대기, 걷기, 사망 동작을 재생한다. 위치는 바꾸지 않는다.
/// 사망 동작이 끝나면 시체를 꺼서 다시 쓸 수 있게 한다.
/// </summary>
public class MonsterAnimation : MonoBehaviour
{
    private const float DeathFadeDuration = 0.1f;

    // 이보다 작은 변화는 눈에 띄지 않는다.
    private const float WalkSpeedTolerance = 0.01f;

    private static readonly int IdleState = Animator.StringToHash("Skeletons_Idle");
    private static readonly int DeathState = Animator.StringToHash("Skeletons_Death");
    private static readonly int WalkSpeedParameter = Animator.StringToHash("WalkSpeed");

    [SerializeField] private Animator _animator;
    [SerializeField] private NavMeshAgent _agent;
    [SerializeField] private AnimationClip _deathClip;

    [Tooltip("쓰러지며 몸이 뒤로 날아가므로, 제자리에 남지 않게 죽을 때 숨긴다.")]
    [SerializeField] private GameObject _shadow;

    [Tooltip("걷기 클립을 1배속으로 재생할 때 발이 나아가는 속도. 모델 크기를 바꾸면 같은 비율로 바꾼다.")]
    [SerializeField, Min(0.01f)] private float _walkClipSpeed = 0.47f;

    private float _walkSpeed;
    private bool _isDead;
    private float _deathEndTime;

    private void OnEnable()
    {
        // Animator의 값은 꺼질 때 0으로 돌아간다.
        _walkSpeed = 0f;
        _isDead = false;
        _shadow.SetActive(true);

        // 여럿이 한꺼번에 나타나도 같은 박자로 움직이지 않게 한다.
        _animator.Play(IdleState, 0, Random.value);
    }

    private void Update()
    {
        if (!_isDead)
        {
            UpdateWalkSpeed();
        }
        else if (Time.time >= _deathEndTime)
        {
            gameObject.SetActive(false);
        }
    }

    // 대부분 서 있으므로 값이 바뀔 때만 Animator에 넘겨 비용을 줄인다.
    private void UpdateWalkSpeed()
    {
        float walkSpeed = _agent.velocity.magnitude / _walkClipSpeed;

        if (Mathf.Abs(walkSpeed - _walkSpeed) < WalkSpeedTolerance)
            return;

        _walkSpeed = walkSpeed;
        _animator.SetFloat(WalkSpeedParameter, walkSpeed);
    }

    public void PlayDeath()
    {
        _isDead = true;
        _deathEndTime = Time.time + _deathClip.length;
        _shadow.SetActive(false);
        _animator.CrossFadeInFixedTime(DeathState, DeathFadeDuration, 0, 0f);
    }
}
