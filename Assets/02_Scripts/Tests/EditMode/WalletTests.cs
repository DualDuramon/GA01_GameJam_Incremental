using System;
using System.Collections.Generic;
using NUnit.Framework;

/// <summary>
/// 지갑의 지급과 소비, 알림 시점을 확인한다.
/// </summary>
public class WalletTests
{
    private Wallet _wallet;
    private List<double> _notified;

    [SetUp]
    public void SetUp()
    {
        _wallet = new Wallet();
        _notified = new List<double>();
        _wallet.ExperienceChanged += experience => _notified.Add(experience.Amount);
    }

    [Test]
    public void StartsAtZero()
    {
        Assert.That(_wallet.Experience.Amount, Is.EqualTo(0d));
    }

    [Test]
    public void Gain_AddsAmount_AndNotifies()
    {
        _wallet.Gain(new Experience(1.25));
        _wallet.Gain(new Experience(2d));

        Assert.That(_wallet.Experience.Amount, Is.EqualTo(3.25));
        Assert.That(_notified, Is.EqualTo(new[] { 1.25, 3.25 }));
    }

    [Test]
    public void TrySpend_Enough_SubtractsAndNotifies()
    {
        _wallet.Gain(new Experience(12.5));

        Assert.That(_wallet.TrySpend(new Experience(10d)), Is.True);
        Assert.That(_wallet.Experience.Amount, Is.EqualTo(2.5));
        Assert.That(_notified, Is.EqualTo(new[] { 12.5, 2.5 }));
    }

    [Test]
    public void TrySpend_NotEnough_ChangesNothing()
    {
        _wallet.Gain(new Experience(9.8));

        Assert.That(_wallet.TrySpend(new Experience(10d)), Is.False);
        Assert.That(_wallet.Experience.Amount, Is.EqualTo(9.8));
        Assert.That(_notified, Is.EqualTo(new[] { 9.8 }));
    }

    [Test]
    public void GainJam_AddsAmount_AndNotifiesOnlyJam()
    {
        var jamNotified = new List<double>();
        _wallet.JamChanged += jam => jamNotified.Add(jam);

        _wallet.GainJam(5d);
        _wallet.GainJam(5d);

        Assert.That(_wallet.Jam, Is.EqualTo(10d));
        Assert.That(jamNotified, Is.EqualTo(new[] { 5d, 10d }));
        Assert.That(_notified, Is.Empty);
    }

    [Test]
    public void ReceiveOrb_WithoutPending_OnlyGains()
    {
        _wallet.ReceiveOrb(new Experience(2.5));

        Assert.That(_wallet.Experience.Amount, Is.EqualTo(2.5));
        Assert.That(_wallet.PendingExperience.Amount, Is.EqualTo(0d));
        Assert.That(_notified, Is.EqualTo(new[] { 2.5 }));
    }

    [TestCase(0.1, 37)]
    [TestCase(5.832, 16)]
    [TestCase(123456.7, 60)]
    public void ReceiveOrb_AllOrbs_LeavesNoPendingResidue(double orbValue, int count)
    {
        _wallet.SetPendingExperience(new Experience(orbValue).Multiply(count));
        Assert.That(_wallet.Experience.Amount, Is.EqualTo(0d));

        for (int i = 0; i < count; i++)
        {
            _wallet.ReceiveOrb(new Experience(orbValue));
        }

        Assert.That(_wallet.PendingExperience.Amount, Is.EqualTo(0d));
    }

    [Test]
    public void PendingExperience_CannotBeSpent()
    {
        _wallet.SetPendingExperience(new Experience(100d));

        Assert.That(_wallet.TrySpend(new Experience(1d)), Is.False);
        Assert.That(_notified, Is.Empty);
    }

    [Test]
    public void GainJam_Negative_Throws()
    {
        Assert.That(() => _wallet.GainJam(-1d), Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.That(_wallet.Jam, Is.EqualTo(0d));
    }
}
