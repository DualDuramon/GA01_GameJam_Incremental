using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 씬이 열리면 밝아지고, 이동을 요청받으면 어두워진 뒤 다음 씬을 불러온다. 씬마다 하나씩 둔다.
/// 게임이 멈춰 있어도 움직이도록 시간 배율을 무시한다.
/// </summary>
public class SceneFader : MonoBehaviour
{
    // 첫 프레임의 초기화 시간이 다음 프레임의 경과 시간으로 잡힌다. 그 프레임까지 지나간 뒤에 밝아진다.
    private const int LoadingFrameCount = 3;

    [Tooltip("화면을 모두 덮는 검은 이미지. 켜져 있는 동안 클릭도 막는다.")]
    [SerializeField] private Image _fadeImage;
    [SerializeField, Min(0.01f)] private float _fadeOutDuration = 0.5f;
    [SerializeField, Min(0.01f)] private float _fadeInDuration = 0.5f;

    private Tween _fadeTween;
    private bool _isLoading;

    private void Awake()
    {
        SetAlpha(1f);
        _fadeImage.enabled = true;
        FadeInAsync(destroyCancellationToken).Forget();
    }

    /// <summary>
    /// 두 번 불러도 한 번만 이동한다.
    /// </summary>
    public void LoadScene(string sceneName)
    {
        if (_isLoading)
            return;

        _isLoading = true;
        LoadSceneAsync(sceneName, destroyCancellationToken).Forget();
    }

    private async UniTaskVoid FadeInAsync(CancellationToken cancellationToken)
    {
        await UniTask.DelayFrame(LoadingFrameCount, cancellationToken: cancellationToken);

        if (_isLoading)
            return;

        _fadeTween = CreateFade(0f, _fadeInDuration)
            .OnComplete(() => _fadeImage.enabled = false);
    }

    private async UniTaskVoid LoadSceneAsync(string sceneName, CancellationToken cancellationToken)
    {
        // 밝아지는 도중이면 지금 밝기에서 다시 어두워진다.
        _fadeTween?.Kill();
        _fadeImage.enabled = true;
        _fadeTween = CreateFade(1f, _fadeOutDuration);

        await _fadeTween.ToUniTask(TweenCancelBehaviour.KillAndCancelAwait, cancellationToken);

        SceneManager.LoadScene(sceneName);
    }

    private Tween CreateFade(float alpha, float duration)
    {
        return _fadeImage.DOFade(alpha, duration)
            .SetEase(Ease.Linear)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    private void SetAlpha(float alpha)
    {
        Color color = _fadeImage.color;
        color.a = alpha;
        _fadeImage.color = color;
    }
}
