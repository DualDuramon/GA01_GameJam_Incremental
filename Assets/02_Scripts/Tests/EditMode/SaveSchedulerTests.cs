using NUnit.Framework;

/// <summary>
/// 급한 정도에 따른 저장 시점, 실패했을 때의 간격, 보내는 동안 바뀐 값을 놓치지 않는지 확인한다.
/// </summary>
public class SaveSchedulerTests
{
    private SaveScheduler _scheduler;

    [SetUp]
    public void SetUp()
    {
        _scheduler = new SaveScheduler();
    }

    [Test]
    public void NoChange_NeverSends()
    {
        Assert.That(_scheduler.ShouldSend(1000d), Is.False);
    }

    [Test]
    public void Gain_FirstIsSentAtOnce_ThenEveryFiveSeconds()
    {
        _scheduler.MarkChanged();
        Assert.That(_scheduler.ShouldSend(0d), Is.True);

        Send(0d, SaveResult.Saved);
        Assert.That(_scheduler.ShouldSend(1000d), Is.False);

        _scheduler.MarkChanged();
        Assert.That(_scheduler.ShouldSend(4.9), Is.False);
        Assert.That(_scheduler.ShouldSend(5d), Is.True);
    }

    [Test]
    public void Gain_CountsFromAnyLastSend()
    {
        _scheduler.MarkChanged();
        Send(0d, SaveResult.Saved);
        _scheduler.Request(SaveTiming.Immediate);
        Send(3d, SaveResult.Saved);

        _scheduler.MarkChanged();

        Assert.That(_scheduler.ShouldSend(7.9), Is.False);
        Assert.That(_scheduler.ShouldSend(8d), Is.True);
    }

    [Test]
    public void Batched_FirstIsSentAtOnce_ThenEverySecond()
    {
        _scheduler.Request(SaveTiming.Batched);
        Assert.That(_scheduler.ShouldSend(0d), Is.True);
        Send(0d, SaveResult.Saved);

        _scheduler.Request(SaveTiming.Batched);
        _scheduler.Request(SaveTiming.Batched);
        Assert.That(_scheduler.ShouldSend(0.9), Is.False);
        Assert.That(_scheduler.ShouldSend(1d), Is.True);

        Send(1d, SaveResult.Saved);
        Assert.That(_scheduler.ShouldSend(1000d), Is.False);
    }

    [Test]
    public void Batched_RightAfterGainSave_IsNotDelayed()
    {
        _scheduler.MarkChanged();
        Send(10d, SaveResult.Saved);

        _scheduler.Request(SaveTiming.Batched);

        Assert.That(_scheduler.ShouldSend(10.1), Is.True);
    }

    [Test]
    public void Immediate_IgnoresIntervals()
    {
        _scheduler.Request(SaveTiming.Batched);
        Send(0d, SaveResult.Saved);

        _scheduler.Request(SaveTiming.Immediate);

        Assert.That(_scheduler.ShouldSend(0.1), Is.True);
    }

    [Test]
    public void Sending_WaitsUntilFinished()
    {
        _scheduler.MarkChanged();
        _scheduler.OnSendStarted(0d);
        _scheduler.Request(SaveTiming.Immediate);

        Assert.That(_scheduler.IsSending, Is.True);
        Assert.That(_scheduler.ShouldSend(9d), Is.False);

        _scheduler.OnSendFinished(SaveResult.Saved, 9d);
        Assert.That(_scheduler.IsSending, Is.False);
        Assert.That(_scheduler.ShouldSend(9d), Is.True);
    }

    [Test]
    public void ChangedWhileSending_IsSentLater()
    {
        _scheduler.MarkChanged();
        _scheduler.OnSendStarted(0d);
        _scheduler.MarkChanged();
        _scheduler.OnSendFinished(SaveResult.Saved, 1d);

        Assert.That(_scheduler.ShouldSend(4.9), Is.False);
        Assert.That(_scheduler.ShouldSend(5d), Is.True);
    }

    [Test]
    public void Failed_RetriesWithGrowingIntervals()
    {
        _scheduler.MarkChanged();
        double finishTime = 0d;

        foreach (double interval in new[] { 5d, 10d, 20d, 30d, 30d })
        {
            _scheduler.OnSendStarted(finishTime);

            // 응답을 기다린 시간은 간격에 넣지 않는다.
            finishTime += 10d;
            _scheduler.OnSendFinished(SaveResult.Failed, finishTime);

            Assert.That(_scheduler.ShouldSend(finishTime + interval - 0.1), Is.False);
            Assert.That(_scheduler.ShouldSend(finishTime + interval), Is.True);
            finishTime += interval;
        }

        Send(finishTime, SaveResult.Saved);
        Assert.That(_scheduler.ShouldSend(finishTime + 1000d), Is.False);

        // 성공하면 간격이 처음으로 돌아간다.
        _scheduler.MarkChanged();
        Send(finishTime + 5d, SaveResult.Failed);
        Assert.That(_scheduler.ShouldSend(finishTime + 10d), Is.True);
    }

    [Test]
    public void WaitingForRetry_SendsOnlyImmediate()
    {
        _scheduler.MarkChanged();
        Send(0d, SaveResult.Failed);

        _scheduler.MarkChanged();
        _scheduler.Request(SaveTiming.Batched);
        Assert.That(_scheduler.ShouldSend(4.9), Is.False);

        _scheduler.Request(SaveTiming.Immediate);
        Assert.That(_scheduler.ShouldSend(0.1), Is.True);
    }

    [Test]
    public void FailedImmediate_WaitsLikeOthers()
    {
        _scheduler.Request(SaveTiming.Immediate);
        Send(0d, SaveResult.Failed);

        Assert.That(_scheduler.ShouldSend(4.9), Is.False);
        Assert.That(_scheduler.ShouldSend(5d), Is.True);
    }

    [Test]
    public void ImmediateWhileSending_IsSentAtOnceEvenIfThatSendFails()
    {
        _scheduler.MarkChanged();
        _scheduler.OnSendStarted(0d);
        _scheduler.Request(SaveTiming.Immediate);
        _scheduler.OnSendFinished(SaveResult.Failed, 1d);

        Assert.That(_scheduler.ShouldSend(1d), Is.True);
    }

    [Test]
    public void Rejected_IsNotSentAgainUntilChanged()
    {
        _scheduler.Request(SaveTiming.Immediate);
        Send(0d, SaveResult.Rejected);
        Assert.That(_scheduler.ShouldSend(1000d), Is.False);

        _scheduler.MarkChanged();
        Assert.That(_scheduler.ShouldSend(5d), Is.True);
    }

    [Test]
    public void SessionExpired_StopsForever()
    {
        _scheduler.Request(SaveTiming.Immediate);
        Send(0d, SaveResult.SessionExpired);
        _scheduler.Request(SaveTiming.Immediate);

        Assert.That(_scheduler.ShouldSend(1000d), Is.False);
    }

    private void Send(double now, SaveResult result)
    {
        _scheduler.OnSendStarted(now);
        _scheduler.OnSendFinished(result, now);
    }
}
