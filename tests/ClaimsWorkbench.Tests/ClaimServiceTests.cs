using ClaimsWorkbench.Core.Data;
using ClaimsWorkbench.Core.Domain;
using ClaimsWorkbench.Core.Services;
using Xunit;

namespace ClaimsWorkbench.Tests;

public class ClaimServiceTests : IDisposable
{
    // Each test gets its own temp database file, seeded with CLM-1001..1003.
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"claims-{Guid.NewGuid():N}.json");

    public void Dispose()
    {
        if (File.Exists(_path)) File.Delete(_path);
    }

    private (ClaimService service, JsonClaimRepository repo) Build(IRepairerNotifier? notifier = null)
    {
        var repo = new JsonClaimRepository(_path);
        var service = new ClaimService(repo, notifier ?? new StubNotifier(), TimeSpan.FromMilliseconds(200));
        return (service, repo);
    }

    // ----- Fake partners -----

    private class StubNotifier : IRepairerNotifier
    {
        public Task SendAsync(string r, string c, string t, CancellationToken ct) => Task.CompletedTask;
    }

    private class FailingNotifier : IRepairerNotifier
    {
        public Task SendAsync(string r, string c, string t, CancellationToken ct) =>
            throw new InvalidOperationException("boom");
    }

    private class SlowNotifier : IRepairerNotifier
    {
        public Task SendAsync(string r, string c, string t, CancellationToken ct) =>
            Task.Delay(TimeSpan.FromSeconds(5), ct);
    }

    // ----- Workflow rules -----

    [Fact]
    public void Illegal_transition_is_rejected()
    {
        var (svc, _) = Build();
        // CLM-1001 is UnderReview; jumping straight to Settled is illegal.
        Assert.Throws<DomainException>(() => svc.ChangeStatus("CLM-1001", ClaimStatus.Settled));
    }

    [Fact]
    public void Cannot_approve_without_document()
    {
        var (svc, _) = Build();
        var ex = Assert.Throws<DomainException>(() => svc.ChangeStatus("CLM-1001", ClaimStatus.Approved));
        Assert.Contains("document", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Can_approve_after_attaching_document()
    {
        var (svc, _) = Build();
        svc.AddDocument("CLM-1001", "estimate.pdf", "Repair estimate");
        var claim = svc.ChangeStatus("CLM-1001", ClaimStatus.Approved);
        Assert.Equal(ClaimStatus.Approved, claim.Status);
    }

    // ----- Money rules -----

    [Fact]
    public void Payment_cannot_exceed_outstanding()
    {
        var (svc, _) = Build();
        // CLM-1003: payable 30,000, paid 10,000 -> outstanding 20,000
        Assert.Throws<DomainException>(() => svc.RecordPayment("CLM-1003", 25_000m));
    }

    [Fact]
    public void Full_payment_then_settle_zeroes_exposure()
    {
        var (svc, _) = Build();
        svc.RecordPayment("CLM-1003", 20_000m);
        var claim = svc.ChangeStatus("CLM-1003", ClaimStatus.Settled);
        Assert.Equal(0m, claim.OutstandingExposure);
    }

    [Fact]
    public void Exposure_is_capped_by_policy_limit()
    {
        var (svc, _) = Build();
        // CLM-1002: estimate 95,000 but policy limit 80,000
        Assert.Equal(80_000m, svc.Get("CLM-1002").OutstandingExposure);
    }

    [Fact]
    public void Exposure_report_sums_only_open_claims()
    {
        var (svc, _) = Build();
        var report = svc.GetExposure();
        // 120,000 (1001) + 80,000 (1002, capped) + 20,000 (1003) = 220,000
        Assert.Equal(220_000m, report.TotalExposure);
        Assert.Single(report.OverLimitClaims);
    }

    // ----- Stale data -----

    [Fact]
    public void Stale_write_is_detected()
    {
        var (_, repo) = Build();
        var copyA = repo.GetByNumber("CLM-1001")!;   // adjuster A loads
        var copyB = repo.GetByNumber("CLM-1001")!;   // adjuster B loads

        copyA.Description = "A's edit";
        repo.Save(copyA, copyA.Version);             // A saves first -> OK

        copyB.Description = "B's edit";
        Assert.Throws<ConcurrencyException>(() => repo.Save(copyB, copyB.Version));
    }

    // ----- Async failures -----

    [Fact]
    public async Task Failed_delivery_is_recorded_not_thrown()
    {
        var (svc, _) = Build(new FailingNotifier());
        var msg = await svc.SendRepairerMessageAsync("CLM-1001", "FixIt Garage", "Please send quote");

        Assert.Equal(DeliveryStatus.Failed, msg.Delivery);
        Assert.Single(svc.Get("CLM-1001").Messages);
    }

    [Fact]
    public async Task Slow_repairer_times_out_as_failed()
    {
        var (svc, _) = Build(new SlowNotifier());
        var msg = await svc.SendRepairerMessageAsync("CLM-1001", "FixIt Garage", "Ping");

        Assert.Equal(DeliveryStatus.Failed, msg.Delivery);
    }

    // ----- Creating claims -----

    [Fact]
    public void New_claim_picks_up_policy_limit_and_market()
    {
        var (svc, _) = Build();
        var claim = svc.Create("POL-002", "Mei Tan", "123", ClaimType.Motor, "Scratch", 1_000m, "Priya");

        Assert.Equal("Singapore", claim.Market);
        Assert.Equal(80_000m, claim.PolicyLimit);
        Assert.Equal("CLM-1004", claim.ClaimNumber);
    }
}