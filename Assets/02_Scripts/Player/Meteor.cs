using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 운석 한 발을 발사할 때 넘기는 값. 운석은 받은 값을 착탄까지 그대로 쓴다.
/// </summary>
public readonly struct MeteorLaunchData
{
    public readonly Vector3 ImpactPoint;
    public readonly double Damage;
    public readonly float Radius;
    public readonly float FallDuration;
    public readonly MonsterRegistry Registry;
    public readonly CameraShaker CameraShaker;

    public MeteorLaunchData(
        Vector3 impactPoint,
        double damage,
        float radius,
        float fallDuration,
        MonsterRegistry registry,
        CameraShaker cameraShaker)
    {
        ImpactPoint = impactPoint;
        Damage = damage;
        Radius = radius;
        FallDuration = fallDuration;
        Registry = registry;
        CameraShaker = cameraShaker;
    }
}

/// <summary>
/// 착탄 위치 위에서 떨어지고, 낙하 트윈이 끝나는 순간 범위 피해를 요청하고 폭발을 만든다.
/// 미사일이 여러 발이어도 연출일 뿐이며, 피해와 폭발은 가운데에서 한 번이다.
/// 풀링하지 않으며, 꼬리가 사라질 시간을 두고 파괴한다.
/// </summary>
public class Meteor : MonoBehaviour
{
    [SerializeField] private float _fallHeight = 14f;
    [SerializeField] private Ease _fallEase = Ease.InQuad;
    [Tooltip("착탄하는 순간 사라질 파티클. 미사일 머리와 바람 껍질을 넣는다.")]
    [SerializeField] private ParticleSystem[] _headParticles;
    [Tooltip("조준 원 안에 같은 간격으로 흩어 놓을 미사일. 비워 두면 가운데로 한 발이 떨어진다.")]
    [SerializeField] private Transform[] _scatteredMissiles;
    [Tooltip("흩어지는 거리. 공격 반경에 대한 비율이다.")]
    [SerializeField, Range(0f, 1f)] private float _scatterRatio = 0.5f;
    [SerializeField] private GameObject _explosionPrefab;
    [SerializeField] private float _explosionBaseRadius = 1.54f;
    [SerializeField] private float _explosionLifetime = 1.5f;
    [SerializeField] private float _destroyDelayAfterImpact = 2.2f;
    [Tooltip("착탄하는 순간의 카메라 흔들림. 여러 발이어도 한 번만 흔든다.")]
    [SerializeField] private CameraShakeType _shakeType = CameraShakeType.Small;

    private bool _isCancelled;

    public bool HasLanded { get; private set; }

    public void Launch(in MeteorLaunchData data)
    {
        FallAsync(data).Forget();
    }

    /// <summary>
    /// 피해 없이 없앤다. 파괴는 프레임 끝에 처리되므로, 그 전에 착탄해도 피해를 주지 않도록 표시해 둔다.
    /// </summary>
    public void Cancel()
    {
        _isCancelled = true;
        Destroy(gameObject);
    }

    private async UniTaskVoid FallAsync(MeteorLaunchData data)
    {
        transform.position = data.ImpactPoint + Vector3.up * _fallHeight;

        for (int i = 0; i < _scatteredMissiles.Length; i++)
        {
            Quaternion direction = Quaternion.Euler(0f, 360f / _scatteredMissiles.Length * i, 0f);
            Vector3 offset = direction * Vector3.forward * (data.Radius * _scatterRatio);
            _scatteredMissiles[i].position = transform.position + offset;
        }

        await transform.DOMove(data.ImpactPoint, data.FallDuration)
            .SetEase(_fallEase)
            .ToUniTask(TweenCancelBehaviour.KillAndCancelAwait, destroyCancellationToken);

        if (_isCancelled)
            return;

        HasLanded = true;
        data.Registry.ApplyCircleDamage(data.ImpactPoint, data.Radius, data.Damage);
        data.CameraShaker.Play(_shakeType);

        GameObject explosion = Instantiate(_explosionPrefab, data.ImpactPoint, Quaternion.identity);
        explosion.transform.localScale = Vector3.one * (data.Radius / _explosionBaseRadius);
        Destroy(explosion, _explosionLifetime);

        // 머리와 껍질의 남은 수명을 끝낸다. 리본 꼬리도 함께 사라지고, 불티만 남아 스스로 꺼진다.
        foreach (ParticleSystem head in _headParticles)
        {
            head.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            var particles = new ParticleSystem.Particle[head.particleCount];
            int count = head.GetParticles(particles);
            for (int i = 0; i < count; i++)
            {
                particles[i].remainingLifetime = 0f;
            }

            head.SetParticles(particles, count);
        }

        Destroy(gameObject, _destroyDelayAfterImpact);
    }
}
