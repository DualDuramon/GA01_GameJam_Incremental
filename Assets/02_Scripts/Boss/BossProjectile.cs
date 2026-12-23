using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 보스가 쏜 구체. 마법사에게 날아가 닿는 순간 피해를 주고 터진다. 반드시 맞는다.
/// 보스의 자식이 아니므로 보스가 순간이동해도 그대로 날아간다.
/// </summary>
public class BossProjectile : MonoBehaviour
{
    [SerializeField] private Ease _ease = Ease.InQuad;
    [SerializeField] private GameObject _explosionPrefab;
    [SerializeField, Min(0f)] private float _explosionLifetime = 1.5f;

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
        await transform.DOMove(target.HitPosition, duration)
            .SetEase(_ease)
            .ToUniTask(TweenCancelBehaviour.KillAndCancelAwait, destroyCancellationToken);

        if (_isCancelled)
            return;

        target.TakeDamage(damage);
        Destroy(Instantiate(_explosionPrefab, transform.position, Quaternion.identity), _explosionLifetime);
        Destroy(gameObject);
    }
}
