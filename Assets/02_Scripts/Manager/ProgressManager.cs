using UnityEngine;

/// <summary>
/// 성장 단계와 회복 상태를 보관한다. 씬이 바뀌어도 유지된다.
/// </summary>
[DefaultExecutionOrder(-100)]
public class ProgressManager : MonoBehaviour
{
    public static ProgressManager Instance { get; private set; }

    public PlayerProgress Progress { get; } = new();

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
}
