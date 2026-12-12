using ClaimsWorkbench.Core.Data;
using ClaimsWorkbench.Core.Domain;
using ClaimsWorkbench.Core.Services;
using Xunit;

namespace ClaimsWorkbench.Tests;

public class ClaimServiceRulesTests : IDisposable
{
    private readonly TempDb _db = new();

    public void Dispose() => _db.Dispose();

    private (ClaimService Service, JsonClaimRepository Repo) Build(IRepairerNotifier? notifier = null)
    {
        var repo = _db.CreateRepository();   // seeded: CLM-1001, CLM-1002, CLM-1003
        return (Setup.Service(repo, notifier), repo);
    }

    // ---------- Create ----------

    [Theory]
    [InlineData("", "Hail damage")]
    [InlineData("   ", "Hail damage")]
    [InlineData("Mei Tan", "")]
    public void Create_rejects_blank_required_fields(string claimant, string description)
    {
        var (svc, _) = Build();
        Assert.Throws<DomainException>(() =>
            svc.Create("POL-001", claimant, "123", ClaimType.Motor, description, 1_000m, "Priya"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Create_rejects_a_non_positive_estimate(int estimate)
    {
        var (svc, _) = Build();
        Assert.Throws<DomainException>(() =>
            svc.Create("POL-001", "Ravi", "123", ClaimType.Motor, "Dent", estimate, "Priya"));
    }

    [Fact]
    public void Create_rejects_an_unknown_policy()
    {
        var (svc, _) = Build();
        Assert.Throws<DomainException>(() =>
            svc.Create("POL-999", "Ravi", "123", ClaimType.Motor, "Dent", 1_000m, "Priya"));
    }

    [Fact]
    public void Create_over_the_policy_limit_adds_a_warning_to_the_timeline()
    {
        var (svc, _) = Build();
        var claim = svc.Create("POL-002", "Mei Tan", "123", ClaimType.Property, "Flood", 200_000m, "Priya");
        Assert.Contains(claim.Events, e => e.Description.Contains("exceeds policy limit"));
    }

    [Fact]
    public void Create_with_a_blank_adjuster_is_unassigned()
    {
        var (svc, _) = Build();
        var claim = svc.Create("POL-001", "Ravi", "123", ClaimType.Motor, "Dent", 1_000m, "  ");
        Assert.Equal("Unassigned", claim.Adjuster);
    }

    // ---------- Read ----------

    [Fact]
    public void Get_throws_NotFound_for_an_unknown_claim()
    {
        var (svc, _) = Build();
        Assert.Throws<NotFoundException>(() => svc.Get("CLM-9999"));
    }

    [Fact]
    public void List_filters_by_status()
    {
        var (svc, _) = Build();
        var approved = svc.List(status: ClaimStatus.Approved);
        Assert.Single(approved);
        Assert.Equal("CLM-1003", approved[0].ClaimNumber);
    }

    [Fact]
    public void List_filters_by_adjuster_ignoring_case()
    {
        var (svc, _) = Build();
        var mine = svc.List(adjuster: "priya");
        Assert.Equal(2, mine.Count);
        Assert.All(mine, c => Assert.Equal("Priya", c.Adjuster));
    }

    [Fact]
    public void List_orders_open_claims_by_exposure_with_closed_claims_last()
    {
        var (svc, _) = Build();
        svc.ChangeStatus("CLM-1001", ClaimStatus.Rejected);   // no longer open

        var numbers = svc.List().Select(c => c.ClaimNumber).ToList();

        Assert.Equal(new[] { "CLM-1002", "CLM-1003", "CLM-1001" }, numbers);
    }

    // ---------- Status changes ----------

    [Fact]
    public void Status_change_is_recorded_on_the_timeline()
    {
        var (svc, _) = Build();
        var claim = svc.ChangeStatus("CLM-1001", ClaimStatus.Rejected);
        Assert.Contains(claim.Events, e => e.Description.Contains("UnderReview -> Rejected"));
    }

    [Fact]
    public void Status_change_throws_NotFound_for_an_unknown_claim()
    {
        var (svc, _) = Build();
        Assert.Throws<NotFoundException>(() => svc.ChangeStatus("CLM-9999", ClaimStatus.UnderReview));
    }

    [Fact]
    public void Cannot_settle_while_money_is_still_owed()
    {
        var (svc, _) = Build();
        var ex = Assert.Throws<DomainException>(() => svc.ChangeStatus("CLM-1003", ClaimStatus.Settled));
        Assert.Contains("unpaid", ex.Message);
    }

    [Fact]
    public void Rejected_claim_can_be_closed_but_not_reopened()
    {
        var (svc, _) = Build();
        svc.ChangeStatus("CLM-1001", ClaimStatus.Rejected);
        svc.ChangeStatus("CLM-1001", ClaimStatus.Closed);

        Assert.Throws<DomainException>(() => svc.ChangeStatus("CLM-1001", ClaimStatus.UnderReview));
    }

    // ---------- Documents ----------

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Document_requires_a_file_name(string fileName)
    {
        var (svc, _) = Build();
        Assert.Throws<DomainException>(() => svc.AddDocument("CLM-1001", fileName, "x"));
    }

    [Fact]
    public void Documents_cannot_be_added_to_a_rejected_claim()
    {
        var (svc, _) = Build();
        svc.ChangeStatus("CLM-1001", ClaimStatus.Rejected);
        Assert.Throws<DomainException>(() => svc.AddDocument("CLM-1001", "late.pdf", "x"));
    }

    [Fact]
    public void Document_is_trimmed_stored_and_logged()
    {
        var (svc, _) = Build();

        svc.AddDocument("CLM-1001", " photo.jpg ", " Front damage ");

        var claim = svc.Get("CLM-1001");   // re-read: proves it was persisted
        Assert.Single(claim.Documents);
        Assert.Equal("photo.jpg", claim.Documents[0].FileName);
        Assert.Equal("Front damage", claim.Documents[0].Description);
        Assert.Contains(claim.Events, e => e.Description.Contains("photo.jpg"));
    }

    // ---------- Payments ----------

    [Fact]
    public void Payment_is_refused_on_a_claim_that_is_not_approved()
    {
        var (svc, _) = Build();   // CLM-1001 is UnderReview
        var ex = Assert.Throws<DomainException>(() => svc.RecordPayment("CLM-1001", 100m));
        Assert.Contains("Approved", ex.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Payment_must_be_positive(int amount)
    {
        var (svc, _) = Build();
        Assert.Throws<DomainException>(() => svc.RecordPayment("CLM-1003", amount));
    }

    [Fact]
    public void Partial_payments_accumulate_and_are_logged()
    {
        var (svc, _) = Build();   // CLM-1003: payable 30,000, paid 10,000

        svc.RecordPayment("CLM-1003", 5_000m);
        var claim = svc.RecordPayment("CLM-1003", 5_000m);

        Assert.Equal(20_000m, claim.PaidAmount);
        Assert.Equal(10_000m, claim.OutstandingExposure);
        Assert.Contains(claim.Events, e => e.Description.Contains("Payment recorded"));
    }

    // ---------- Repairer messages ----------

    [Theory]
    [InlineData("", "hello")]
    [InlineData("FixIt Garage", "   ")]
    public async Task Message_requires_a_repairer_and_text(string repairer, string text)
    {
        var (svc, _) = Build();
        await Assert.ThrowsAsync<DomainException>(() =>
            svc.SendRepairerMessageAsync("CLM-1001", repairer, text));
    }

    [Fact]
    public async Task Message_to_an_unknown_claim_throws_NotFound()
    {
        var (svc, _) = Build();
        await Assert.ThrowsAsync<NotFoundException>(() =>
            svc.SendRepairerMessageAsync("CLM-9999", "FixIt Garage", "hi"));
    }

    [Fact]
    public async Task Successful_message_is_stored_as_sent()
    {
        var (svc, _) = Build(new OkNotifier());

        var message = await svc.SendRepairerMessageAsync("CLM-1001", "FixIt Garage", "Quote please");

        Assert.Equal(DeliveryStatus.Sent, message.Delivery);
        var claim = svc.Get("CLM-1001");
        Assert.Single(claim.Messages);
        Assert.Contains(claim.Events, e => e.Description.Contains("Message sent to FixIt Garage"));
    }

    [Fact]
    public async Task Failed_message_is_flagged_on_the_timeline()
    {
        var (svc, _) = Build(new DownNotifier());

        await svc.SendRepairerMessageAsync("CLM-1001", "FixIt Garage", "Quote please");

        Assert.Contains(svc.Get("CLM-1001").Events, e => e.Description.Contains("FAILED"));
    }

    [Fact]
    public async Task Sending_a_message_does_not_overwrite_a_concurrent_edit()
    {
        var repo = _db.CreateRepository();
        var svc = Setup.Service(repo, new EditingNotifier(repo));   // edits the claim mid-send

        await svc.SendRepairerMessageAsync("CLM-1001", "FixIt Garage", "Quote please");

        var claim = svc.Get("CLM-1001");
        Assert.Single(claim.Messages);
        Assert.Single(claim.Documents);   // the other adjuster's change survived
    }

    // ---------- Exposure ----------

    [Fact]
    public void Exposure_is_broken_down_by_market_and_adjuster()
    {
        var (svc, _) = Build();
        var report = svc.GetExposure();

        Assert.Equal(120_000m, report.ByMarket["India"]);
        Assert.Equal(80_000m, report.ByMarket["Singapore"]);
        Assert.Equal(20_000m, report.ByMarket["Germany"]);
        Assert.Equal(200_000m, report.ByAdjuster["Priya"]);
        Assert.Equal(20_000m, report.ByAdjuster["Arjun"]);
    }

    [Fact]
    public void Rejected_claims_drop_out_of_the_exposure_report()
    {
        var (svc, _) = Build();
        svc.ChangeStatus("CLM-1001", ClaimStatus.Rejected);

        var report = svc.GetExposure();

        Assert.Equal(2, report.OpenClaims);
        Assert.Equal(100_000m, report.TotalExposure);   // 80,000 + 20,000
    }
}