using CvJobMatcher.Api.Infrastructure;

namespace CvJobMatcher.UnitTests;

public class DailyQuotaTests
{
    [Fact]
    public void Allows_each_visitor_up_to_their_daily_limit()
    {
        var quota = new DailyQuota(perVisitor: 2, global: 100, TestClock.At(2026, 12, 24));

        quota.TryTake("a").Should().Be(new QuotaResult(true, 1));
        quota.TryTake("a").Should().Be(new QuotaResult(true, 0));
        quota.TryTake("a").Should().Be(new QuotaResult(false, 0, QuotaLimit.Visitor));
        quota.TryTake("b").Allowed.Should().BeTrue();
    }

    [Fact]
    public void Stops_everyone_when_the_global_limit_is_reached()
    {
        var quota = new DailyQuota(perVisitor: 5, global: 2, TestClock.At(2026, 12, 24));
        quota.TryTake("a");
        quota.TryTake("b");

        quota.TryTake("c").HitLimit.Should().Be(QuotaLimit.Global);
        quota.Remaining("c").Should().Be(0);
    }

    [Fact]
    public void A_refund_gives_one_request_back()
    {
        var quota = new DailyQuota(perVisitor: 1, global: 100, TestClock.At(2026, 12, 24));
        quota.TryTake("a");

        quota.Refund("a");

        quota.Remaining("a").Should().Be(1);
    }

    [Fact]
    public void Counts_start_again_at_midnight_utc()
    {
        var clock = TestClock.At(2026, 12, 24, hour: 23);
        var quota = new DailyQuota(perVisitor: 1, global: 100, clock);
        quota.TryTake("a");

        clock.Now = clock.Now.AddHours(1);

        quota.TryTake("a").Allowed.Should().BeTrue();
    }
}
