using System;
using NUnit.Framework;
using Orlov.CrossPromo;

public class Bj21PromoTests
{
    static readonly DateTime Now = new DateTime(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc);

    [Test] public void NotBeforeThirdSession() => Assert.IsFalse(Bj21Promo.Eligible(2, 0, 0, false, Now));
    [Test] public void FromThirdSession() => Assert.IsTrue(Bj21Promo.Eligible(3, 0, 0, false, Now));
    [Test] public void WaitsThreeDays() => Assert.IsFalse(Bj21Promo.Eligible(9, 1, Now.AddDays(-2.9).Ticks, false, Now));
    [Test] public void AfterThreeDays() => Assert.IsTrue(Bj21Promo.Eligible(9, 1, Now.AddDays(-3).Ticks, false, Now));
    [Test] public void MaxFiveLifetime() => Assert.IsFalse(Bj21Promo.Eligible(99, 5, Now.AddDays(-30).Ticks, false, Now));
    [Test] public void NeverAfterClickOrInstalled() => Assert.IsFalse(Bj21Promo.Eligible(99, 0, 0, true, Now));

    [Test] public void UrlsCarryUtm()
    {
        Bj21Promo.Init("test");
        StringAssert.StartsWith("market://details?id=com.micorlov.blackjack21_v2&referrer=utm_source%3Dtest%26utm_medium%3Dcrosspromo%26utm_campaign%3Dbj21", Bj21Promo.MarketUrl());
        StringAssert.StartsWith("https://play.google.com/store/apps/details?id=com.micorlov.blackjack21_v2&referrer=utm_source%3Dtest", Bj21Promo.WebUrl());
    }
}
