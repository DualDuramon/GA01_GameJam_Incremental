using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

/// <summary>
/// 로그인한 플레이어의 데이터와 서버 시각을 게임 씬에서 보관하고, 저장할 때가 되면 보낸다.
/// 다른 매니저가 Awake에서 데이터를 읽으므로 가장 먼저 실행된다.
/// </summary>
[DefaultExecutionOrder(-200)]
public class PlayerDataManager : MonoBehaviour
{
    // 보내던 저장을 기다리는 시간과 마지막 저장을 합친 제한(초).
    private const double LeaveTimeout = 5d;

    private const string EditorTestAccountId = "EditorTest";

    [SerializeField] private UpgradeSpecData _upgradeSpecData;
    [SerializeField] private BossBattleData _bossBattleData;

    private GameClock _clock;
    private bool _isLeaving;
    private bool _isSessionExpired;

    public static PlayerDataManager Instance { get; private set; }

    /// <summary>
    /// 다시 로그인하기 전까지 저장할 수 없게 되었다. 한 번만 알린다.
    /// </summary>
    public event Action SessionExpired;

    public PlayerData Data { get; private set; }

    /// <summary>
    /// 서버를 기준으로 한 지금 시각. 게임 코드는 PC 시계 대신 이것을 읽는다.
    /// </summary>
    public DateTime UtcNow => _clock.UtcNow;

    private void Awake()
    {
        Instance = this;

        Data = LoginSession.PlayerData;
        _clock = LoginSession.Clock;

#if UNITY_EDITOR
        // 게임 씬을 바로 실행했다. 로컬 저장소는 기다림 없이 끝나므로 결과를 바로 꺼낸다.
        if (Data == null)
        {
            Data = new LocalPlayerDataFactory(_upgradeSpecData).Create(EditorTestAccountId);
            Data.LoadAsync(destroyCancellationToken).GetAwaiter().GetResult();

            _clock = new GameClock(() => Time.realtimeSinceStartupAsDouble);
            _clock.Sync(DateTime.UtcNow);
        }
#endif

        if (Data == null)
        {
            Debug.LogError("로그인한 데이터 없이 게임 씬이 열렸습니다.");
            enabled = false;
            return;
        }

        new StartGameUseCase(Data).Execute(
            UtcNow,
            TimeSpan.FromSeconds(_bossBattleData.RecoveryDuration));
    }

    private void Update()
    {
        // 메뉴를 열어 게임이 멈춘 동안에도 시간을 센다.
        if (_isLeaving || !Data.SaveScheduler.ShouldSend(Time.realtimeSinceStartupAsDouble))
            return;

        SendAsync(destroyCancellationToken).Forget();
    }

    /// <summary>
    /// 자동 저장을 멈추고, 보내던 저장이 끝난 뒤 마지막 상태를 보낸다. 합쳐 5초가 지나면 Failed를 돌려준다.
    /// 실패해도 자동 저장은 다시 시작하지 않는다.
    /// </summary>
    public async UniTask<SaveResult> SaveBeforeLeavingAsync()
    {
        _isLeaving = true;

        CancellationToken destroyToken = destroyCancellationToken;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(destroyToken);

        // 메뉴가 게임을 멈춘 동안에도 시간이 흘러야 한다.
        using IDisposable timer = timeout.CancelAfterSlim(TimeSpan.FromSeconds(LeaveTimeout), DelayType.Realtime);

        // 보내던 저장을 취소하면 늦게 처리되어 마지막 저장을 덮어쓸 수 있으므로 기다린다.
        bool isTimedOut = await UniTask
            .WaitWhile(() => Data.SaveScheduler.IsSending, cancellationToken: timeout.Token)
            .SuppressCancellationThrow();

        destroyToken.ThrowIfCancellationRequested();

        if (_isSessionExpired)
            return SaveResult.SessionExpired;

        return isTimedOut ? SaveResult.Failed : await SendAsync(timeout.Token);
    }

    /// <summary>
    /// 씬이 내려가서 생긴 취소만 던진다. 나머지 예외가 빠져나가면 보내는 중에 갇혀 그 뒤의 저장이 모두 멈춘다.
    /// </summary>
    private async UniTask<SaveResult> SendAsync(CancellationToken cancellationToken)
    {
        CancellationToken destroyToken = destroyCancellationToken;
        SaveScheduler scheduler = Data.SaveScheduler;
        scheduler.OnSendStarted(Time.realtimeSinceStartupAsDouble);

        SaveResult result;

        try
        {
            result = await Data.SaveAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (!destroyToken.IsCancellationRequested)
        {
            Debug.LogWarning("나갈 때의 저장이 제한 시간 안에 끝나지 않았습니다.", this);
            result = SaveResult.Failed;
        }
        catch (Exception exception) when (!destroyToken.IsCancellationRequested)
        {
            Debug.LogException(exception, this);
            result = SaveResult.Failed;
        }

        scheduler.OnSendFinished(result, Time.realtimeSinceStartupAsDouble);

        if (result == SaveResult.SessionExpired)
        {
            _isSessionExpired = true;
            SessionExpired?.Invoke();
        }

        return result;
    }
}
