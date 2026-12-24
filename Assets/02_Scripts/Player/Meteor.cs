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
/// 미사일이 여러 발이면 차례로 떨어지지만 연출일 뿐이며, 피해와 폭발은 마지막 발이 닿는 순간 가운데에서 한 번이다.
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
    [Tooltip("다음 미사일이 뒤따르는 간격. 낙하 시간에 대한 비율이다. 0이면 동시에 떨어진다.")]
    [SerializeField, Range(0f, 0.3f)] private float _missileIntervalRatio = 0.16f;
    [SerializeField] private GameObject _explosionPrefab;
    [SerializeField] private float _explosionBaseRadius = 1.54f;
    [SerializeField] private float _explosionLifetime = 1.5f;
    [SerializeField] private float _destroyDelayAfterImpact = 2.2f;
    [Tooltip("착탄하는 순간의 카메라 흔들림. 여러 발이어도 한 번만 흔든다.")]
    [SerializeField] private CameraShakeType _shakeType = CameraShakeType.Small;
    [Tooltip("착탄음. 여러 발이면 한 발이 닿을 때마다 낸다.")]
    [SerializeField] private SfxType _impactSfx = SfxType.SingleMagic;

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
        Tween fall = _scatteredMissiles.Length > 0
            ? CreateScatteredFall(data)
            : CreateFall(transform, data.ImpactPoint, data.FallDuration);

        await fall.ToUniTask(TweenCancelBehaviour.KillAndCancelAwait, destroyCancellationToken);

        if (_isCancelled)
            return;

        HasLanded = true;
        data.Registry.ApplyCircleDamage(data.ImpactPoint, data.Radius, data.Damage);
        data.CameraShaker.Play(_shakeType);
        SoundManager.Instance.Play(_impactSfx);

        GameObject explosion = Instantiate(_explosionPrefab, data.ImpactPoint, Quaternion.identity);
        explosion.transform.localScale = Vector3.one * (data.Radius / _explosionBaseRadius);
        Destroy(explosion, _explosionLifetime);

        ExtinguishHeads(transform);
        Destroy(gameObject, _destroyDelayAfterImpact);
    }

    private Tween CreateFall(Transform target, Vector3 impactPoint, float duration)
    {
        target.position = impactPoint + Vector3.up * _fallHeight;
        return target.DOMove(impactPoint, duration).SetEase(_fallEase);
    }

    /// <summary>
    /// 미사일을 차례로 떨어뜨린다. 마지막 발이 낙하 시간에 맞춰 닿으므로, 간격을 바꿔도 피해 시점은 그대로다.
    /// </summary>
    private Tween CreateScatteredFall(MeteorLaunchData data)
    {
        transform.position = data.ImpactPoint;

        int missileCount = _scatteredMissiles.Length;
        float interval = data.FallDuration * Mathf.Min(_missileIntervalRatio, 1f / missileCount);
        float missileFallDuration = data.FallDuration - interval * (missileCount - 1);
        Sequence sequence = DOTween.Sequence();

        for (int i = 0; i < missileCount; i++)
        {
            Transform missile = _scatteredMissiles[i];
            Quaternion direction = Quaternion.Euler(0f, 360f / missileCount * i, 0f);
            Vector3 offset = direction * Vector3.forward * (data.Radius * _scatterRatio);
            float startTime = interval * i;

            sequence.Insert(startTime, CreateFall(missile, data.ImpactPoint + offset, missileFallDuration));

            // 차례가 오기 전에는 하늘에 떠 있는 모습이 보이지 않도록 꺼 둔다. 켜지면 파티클이 처음부터 재생된다.
            if (i > 0)
            {
                missile.gameObject.SetActive(false);
                sequence.InsertCallback(startTime, () => missile.gameObject.SetActive(true));
            }

            // 마지막 발은 착탄 처리에서 폭발과 함께 끄고 소리를 낸다.
            if (i < missileCount - 1)
            {
                sequence.InsertCallback(startTime + missileFallDuration, () =>
                {
                    ExtinguishHeads(missile);
                    SoundManager.Instance.Play(_impactSfx);
                });
            }
        }

        return sequence;
    }

    /// <summary>
    /// root 아래 머리와 껍질의 남은 수명을 끝낸다. 리본 꼬리도 함께 사라지고, 불티만 남아 스스로 꺼진다.
    /// </summary>
    private void ExtinguishHeads(Transform root)
    {
        foreach (ParticleSystem head in _headParticles)
        {
            if (!head.transform.IsChildOf(root))
                continue;

            head.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            var particles = new ParticleSystem.Particle[head.particleCount];
            int count = head.GetParticles(particles);
            for (int i = 0; i < count; i++)
            {
                particles[i].remainingLifetime = 0f;
            }

            head.SetParticles(particles, count);
        }
    }
}
