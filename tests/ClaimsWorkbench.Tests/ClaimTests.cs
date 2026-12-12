using ClaimsWorkbench.Core.Domain;
using Xunit;

namespace ClaimsWorkbench.Tests;

public class ClaimTests
{
    private static Claim MakeClaim(decimal estimate, decimal limit, decimal paid = 0,
                                   ClaimStatus status = ClaimStatus.Approved) =>
        new() { EstimatedAmount = estimate, PolicyLimit = limit, PaidAmount = paid, Status = status };

    [Fact]
    public void Payable_is_the_estimate_when_it_is_below_the_limit() =>
        Assert.Equal(30_000m, MakeClaim(30_000m, 120_000m).PayableAmount);

    [Fact]
    public void Payable_is_capped_at_the_limit_when_the_estimate_is_higher() =>
        Assert.Equal(80_000m, MakeClaim(95_000m, 80_000m).PayableAmount);

    [Fact]
    public void Outstanding_is_payable_minus_paid() =>
        Assert.Equal(20_000m, MakeClaim(30_000m, 120_000m, paid: 10_000m).OutstandingExposure);

    [Fact]
    public void Outstanding_is_never_negative() =>
        Assert.Equal(0m, MakeClaim(1_000m, 5_000m, paid: 1_500m).OutstandingExposure);

    [Theory]
    [InlineData(ClaimStatus.Submitted)]
    [InlineData(ClaimStatus.UnderReview)]
    [InlineData(ClaimStatus.Approved)]
    public void Active_statuses_are_open(ClaimStatus status) =>
        Assert.True(MakeClaim(1, 1, status: status).IsOpen);

    [Theory]
    [InlineData(ClaimStatus.Rejected)]
    [InlineData(ClaimStatus.Settled)]
    [InlineData(ClaimStatus.Closed)]
    public void Final_statuses_are_not_open(ClaimStatus status) =>
        Assert.False(MakeClaim(1, 1, status: status).IsOpen);

    [Theory]
    [InlineData(ClaimStatus.Rejected)]
    [InlineData(ClaimStatus.Settled)]
    [InlineData(ClaimStatus.Closed)]
    public void Final_statuses_carry_no_exposure(ClaimStatus status) =>
        Assert.Equal(0m, MakeClaim(50_000m, 100_000m, status: status).OutstandingExposure);

    [Fact]
    public void Estimate_above_the_limit_is_flagged() =>
        Assert.True(MakeClaim(95_000m, 80_000m).ExceedsPolicyLimit);

    [Fact]
    public void Estimate_equal_to_the_limit_is_not_flagged() =>
        Assert.False(MakeClaim(80_000m, 80_000m).ExceedsPolicyLimit);

    [Fact]
    public void AddEvent_appends_to_the_timeline()
    {
        var claim = new Claim();
        claim.AddEvent("Something happened.");
        Assert.Single(claim.Events);
        Assert.Equal("Something happened.", claim.Events[0].Description);
    }
}