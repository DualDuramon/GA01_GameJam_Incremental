using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 검기 한 번. 바닥에 누운 초승달이 화면 왼쪽 밖에서 오른쪽 밖까지 지나가며, 앞면이 지나는 순간 띠 안의 적에게 피해를 준다.
/// 이 오브젝트의 위치가 초승달 앞면(볼록한 쪽)이다. 풀링하지 않으며, 꼬리와 빛 입자까지 다 사라지면 파괴된다.
/// </summary>
public class SwordWave : MonoBehaviour
{
    [Tooltip("초승달의 월드 높이. 높일수록 보이는 띠가 맞는 띠보다 화면 위쪽으로 밀려 보인다.")]
    [SerializeField, Min(0f)] private float _height = 0.3f;
    [Tooltip("폭이 1일 때 초승달의 좌우 길이. 화면 밖에서 나와 화면 밖으로 완전히 사라지게 하는 데 쓴다.")]
    [SerializeField, Min(0f)] private float _lengthPerWidth = 0.66f;
    [Tooltip("폭이 1일 때 꼬리의 길이. 초승달이 사라진 뒤 꼬리까지 화면 밖으로 나가게 하는 데 쓴다.")]
    [SerializeField, Min(0f)] private float _tailLengthPerWidth = 1.5f;
    [SerializeField] private ParticleSystem _sparkle;

    // 죽은 적은 넣지 않는다. 죽은 해골의 오브젝트는 다시 쓰이므로, 넣으면 앞쪽에 새로 소환된 해골이 맞지 않는다.
    private readonly HashSet<IDamageable> _hitSurvivors = new();

    private MonsterRegistry _registry;
    private CameraShaker _cameraShaker;
    private Vector3 _bandCenter;
    private float _bandWidth;
    private double _damage;
    private float _previousFrontX;
    private float _endFrontX;

    /// <summary>
    /// 띠는 좌우로 끝없이 이어진 것으로 보고 앞뒤 거리로만 판정한다. 몸통 둘레가 띠에 조금이라도 닿으면 안이다.
    /// </summary>
    public static bool IsInBand(IDamageable monster, Vector3 center, float width)
    {
        return Mathf.Abs(monster.Position.z - center.z) <= width * 0.5f + monster.BodyRadius;
    }

    /// <summary>
    /// 띠의 가운데를 중심으로 양쪽 화면 밖까지 지나간다. halfDistance는 가운데에서 화면 끝까지의 거리다.
    /// </summary>
    public void Launch(
        in CompanionAttackData data,
        Vector3 bandCenter,
        float halfDistance,
        MonsterRegistry registry,
        CameraShaker cameraShaker)
    {
        _registry = registry;
        _cameraShaker = cameraShaker;
        _bandCenter = bandCenter;
        _bandWidth = data.Range;
        _damage = data.Damage;

        float reach = halfDistance + _lengthPerWidth * _bandWidth;
        _previousFrontX = bandCenter.x - reach;
        _endFrontX = bandCenter.x + reach;

        // 프리팹의 초승달은 앞뒤 길이가 1이다.
        transform.localScale = Vector3.one * _bandWidth;

        // 바닥은 모든 맵에서 0 근처다. 해골은 떠 있을 수 있어 표적의 높이를 따라가지 않는다.
        transform.position = new Vector3(_previousFrontX, _height, bandCenter.z);

        _sparkle.Play();
        SoundManager.Instance.Play(SfxType.BladeFlying);

        // 초승달이 끝에 닿은 뒤에도 같은 속도로 꼬리 길이만큼 더 지나간다.
        float tailLength = _tailLengthPerWidth * _bandWidth;
        float tailDuration = data.Duration * tailLength / (reach * 2f);

        transform.DOMoveX(_endFrontX + tailLength, data.Duration + tailDuration)
            .SetEase(Ease.Linear)
            .SetLink(gameObject)
            .OnComplete(FadeOut);
    }

    // 트윈이 이번 프레임의 위치를 정한 뒤에 판정해야 보이는 앞면과 맞는 자리가 같다.
    private void LateUpdate()
    {
        float frontX = Mathf.Min(transform.position.x, _endFrontX);

        // 판정 도중 죽은 적이 명단에서 빠지므로 뒤에서부터 돈다.
        for (int i = _registry.Monsters.Count - 1; i >= 0; i--)
        {
            IDamageable monster = _registry.Monsters[i];

            bool isHit = IsInBand(monster, _bandCenter, _bandWidth)
                && IsTouchedByFront(monster, frontX)
                && !_hitSurvivors.Contains(monster);

            if (isHit && !_registry.ApplyDamage(monster, _damage))
            {
                _hitSurvivors.Add(monster);
            }
        }

        _previousFrontX = frontX;

        // 지나가는 동안 매 프레임 불러 이어 간다. 다 지나가거나 취소되면 저절로 잦아든다.
        _cameraShaker.Play(CameraShakeType.Small);

        // 초승달이 다 지나갔으면 피해와 흔들림을 멈춘다. 남은 꼬리는 트윈이 마저 옮긴다.
        if (frontX >= _endFrontX)
        {
            enabled = false;
        }
    }

    /// <summary>
    /// 피해 없이 없앤다. 파괴는 프레임 끝에 처리되므로, 같은 프레임에 판정하지 않도록 먼저 끈다.
    /// </summary>
    public void Cancel()
    {
        enabled = false;
        Destroy(gameObject);
    }

    // 이미 흩어진 빛 입자가 뚝 끊기지 않도록 다 꺼질 때까지 기다렸다가 없앤다.
    private void FadeOut()
    {
        _sparkle.Stop();
        Destroy(gameObject, _sparkle.main.startLifetime.constantMax);
    }

    // 지금 닿아 있는 적만 보면 빠르게 움직일 때 건너뛰므로, 지난 위치부터 지금까지 훑은 구간으로 본다.
    private bool IsTouchedByFront(IDamageable monster, float frontX)
    {
        float x = monster.Position.x;
        return x + monster.BodyRadius >= _previousFrontX && x - monster.BodyRadius <= frontX;
    }
}
