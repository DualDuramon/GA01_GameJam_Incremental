/// <summary>
/// 저장 요청을 기억하고 지금 보낼지 답한다. 전송과 시계는 모르므로, 시각은 모두 초 단위로 밖에서 받는다.
/// ShouldSend → OnSendStarted → 전송 → OnSendFinished 순서로 부른다.
/// </summary>
public class SaveScheduler
{
    private const double GainInterval = 5d;
    private const double BatchInterval = 1d;

    // 실패가 이어지면 차례로 늘어나고, 마지막 값에서 멈춘다.
    private static readonly double[] RetryIntervals = { 5d, 10d, 20d, 30d };

    // 바뀔 때마다 올린다. 보내는 동안 또 바뀌었는지를 이 번호로 안다.
    private int _changedVersion;
    private int _sendingVersion;
    private int _settledVersion;

    private bool _isImmediateRequested;
    private bool _isBatchedRequested;

    // 아직 보낸 적이 없으면 첫 저장은 기다리지 않는다.
    private double _lastSendTime = double.NegativeInfinity;
    private double _lastBatchedSendTime = double.NegativeInfinity;

    private int _failureCount;
    private double _retryTime;
    private bool _isStopped;

    public bool IsSending { get; private set; }

    /// <summary>
    /// 재화를 얻었다. 급하지 않으므로 다른 저장에 함께 담거나 5초마다 보낸다.
    /// </summary>
    public void MarkChanged()
    {
        _changedVersion++;
    }

    public void Request(SaveTiming timing)
    {
        _changedVersion++;

        if (timing == SaveTiming.Immediate)
        {
            _isImmediateRequested = true;
        }
        else
        {
            _isBatchedRequested = true;
        }
    }

    public bool ShouldSend(double now)
    {
        if (IsSending || _isStopped || _changedVersion == _settledVersion)
            return false;

        if (_isImmediateRequested)
            return true;

        if (_failureCount > 0)
            return now >= _retryTime;

        if (_isBatchedRequested && now - _lastBatchedSendTime >= BatchInterval)
            return true;

        return now - _lastSendTime >= GainInterval;
    }

    public void OnSendStarted(double now)
    {
        IsSending = true;
        _sendingVersion = _changedVersion;
        _lastSendTime = now;

        if (_isBatchedRequested)
        {
            _lastBatchedSendTime = now;
        }

        // 여기서 내려야 보내는 동안 새로 들어온 요청을 구분할 수 있다.
        _isImmediateRequested = false;
        _isBatchedRequested = false;
    }

    /// <summary>
    /// 다시 보내는 간격은 보낸 때가 아니라 끝난 때부터 센다.
    /// </summary>
    public void OnSendFinished(SaveResult result, double now)
    {
        IsSending = false;

        switch (result)
        {
            // 거부된 값도 끝난 것으로 본다. 값이 바뀌면 번호가 올라가 다시 보낸다.
            case SaveResult.Saved:
            case SaveResult.Rejected:
                _settledVersion = _sendingVersion;
                _failureCount = 0;
                break;

            case SaveResult.SessionExpired:
                _isStopped = true;
                break;

            default:
                int index = _failureCount < RetryIntervals.Length ? _failureCount : RetryIntervals.Length - 1;
                _retryTime = now + RetryIntervals[index];
                _failureCount++;
                break;
        }
    }
}
