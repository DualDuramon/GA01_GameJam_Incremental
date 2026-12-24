using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 보스가 쏜 구체. 마법사에게 날아가 닿는 순간 피해를 주고 사라진다. 반드시 맞는다.
/// 보스의 자식이 아니므로 보스가 순간이동해도 그대로 날아간다.
/// </summary>
public class BossProjectile : MonoBehaviour
{
    [SerializeField] private Ease _ease = Ease.InQuad;

    [Tooltip("뒤로 남는 연기. 구체가 사라진 뒤에도 남은 입자가 사라질 때까지 두므로 Stop Action을 Destroy로 둔다.")]
    [SerializeField] private ParticleSystem _smoke;

    private bool _isCancelled;

    public void Launch(PlayerHealth target, double damage, float duration)
    {
        FlyAsync(target, damage, duration).Forget();
    }

    /// <summary>
    /// 피해 없이 없앤다. 파괴는 프레임 끝에 처리되므로, 그 전에 도착해도 피해를 주지 않도록 표시해 둔다.
    /// </summary>
    public void Cancel()
    {
        _isCancelled = true;
        Destroy(gameObject);
    }

    private async UniTaskVoid FlyAsync(PlayerHealth target, double damage, float duration)
    {
        // 구체가 길쭉하고 연기는 뒤로 나오므로 진행 방향을 바라보게 한다.
        transform.LookAt(target.HitPosition);

        await transform.DOMove(target.HitPosition, duration)
            .SetEase(_ease)
            .ToUniTask(TweenCancelBehaviour.KillAndCancelAwait, destroyCancellationToken);

        if (_isCancelled)
            return;

        target.TakeDamage(damage);

        _smoke.transform.SetParent(null);
        _smoke.Stop();
        Destroy(gameObject);
    }
}
