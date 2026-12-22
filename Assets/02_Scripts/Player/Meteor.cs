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

    public MeteorLaunchData(
        Vector3 impactPoint,
        double damage,
        float radius,
        float fallDuration,
        MonsterRegistry registry)
    {
        ImpactPoint = impactPoint;
        Damage = damage;
        Radius = radius;
        FallDuration = fallDuration;
        Registry = registry;
    }
}

/// <summary>
/// 착탄 위치 위에서 떨어지고, 낙하 트윈이 끝나는 순간 범위 피해를 요청하고 폭발을 만든다.
/// 풀링하지 않으며, 꼬리가 사라질 시간을 두고 파괴한다.
/// </summary>
public class Meteor : MonoBehaviour
{
    [SerializeField] private float _fallHeight = 14f;
    [SerializeField] private Ease _fallEase = Ease.InQuad;
    [Tooltip("착탄하는 순간 사라질 파티클. 미사일 머리와 바람 껍질을 넣는다.")]
    [SerializeField] private ParticleSystem[] _headParticles;
    [SerializeField] private GameObject _explosionPrefab;
    [SerializeField] private float _explosionBaseRadius = 1.54f;
    [SerializeField] private float _explosionLifetime = 1.5f;
    [SerializeField] private float _destroyDelayAfterImpact = 2.2f;

    public void Launch(in MeteorLaunchData data)
    {
        FallAsync(data).Forget();
    }

    private async UniTaskVoid FallAsync(MeteorLaunchData data)
    {
        transform.position = data.ImpactPoint + Vector3.up * _fallHeight;

        await transform.DOMove(data.ImpactPoint, data.FallDuration)
            .SetEase(_fallEase)
            .ToUniTask(TweenCancelBehaviour.KillAndCancelAwait, destroyCancellationToken);

        data.Registry.ApplyCircleDamage(data.ImpactPoint, data.Radius, data.Damage);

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
