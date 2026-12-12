using ClaimsWorkbench.Core.Domain;
using Xunit;
using static ClaimsWorkbench.Core.Domain.ClaimStatus;

namespace ClaimsWorkbench.Tests;

public class ClaimWorkflowTests
{
    private static readonly HashSet<(ClaimStatus, ClaimStatus)> Legal = new()
    {
        (Submitted, UnderReview),
        (UnderReview, Approved),
        (UnderReview, Rejected),
        (Approved, Settled),
        (Rejected, Closed),
        (Settled, Closed),
    };

    [Fact]
    public void Only_the_documented_transitions_are_legal()
    {
        // Checks all 36 combinations, so any accidental extra rule fails this test.
        foreach (var source in Enum.GetValues<ClaimStatus>())
            foreach (var target in Enum.GetValues<ClaimStatus>())
                Assert.Equal(Legal.Contains((source, target)), ClaimWorkflow.CanMove(source, target));
    }

    [Fact]
    public void Closed_is_terminal() =>
        Assert.Empty(ClaimWorkflow.NextStates(Closed));

    [Fact]
    public void A_status_cannot_move_to_itself()
    {
        foreach (var status in Enum.GetValues<ClaimStatus>())
            Assert.False(ClaimWorkflow.CanMove(status, status));
    }

    [Fact]
    public void Rejected_claims_cannot_be_reopened()
    {
        Assert.False(ClaimWorkflow.CanMove(Rejected, UnderReview));
        Assert.False(ClaimWorkflow.CanMove(Rejected, Approved));
    }

    [Fact]
    public void NextStates_agrees_with_CanMove()
    {
        foreach (var status in Enum.GetValues<ClaimStatus>())
            foreach (var next in ClaimWorkflow.NextStates(status))
                Assert.True(ClaimWorkflow.CanMove(status, next));
    }
}