namespace ClaimsWorkbench.Core.Domain;

/// <summary>The single place that knows which status changes are legal.</summary>
public static class ClaimWorkflow
{
    private static readonly Dictionary<ClaimStatus, ClaimStatus[]> Allowed = new()
    {
        [ClaimStatus.Submitted]   = new[] { ClaimStatus.UnderReview },
        [ClaimStatus.UnderReview] = new[] { ClaimStatus.Approved, ClaimStatus.Rejected },
        [ClaimStatus.Approved]    = new[] { ClaimStatus.Settled },
        [ClaimStatus.Rejected]    = new[] { ClaimStatus.Closed },
        [ClaimStatus.Settled]     = new[] { ClaimStatus.Closed },
        [ClaimStatus.Closed]      = Array.Empty<ClaimStatus>(),
    };

    public static IReadOnlyList<ClaimStatus> NextStates(ClaimStatus from) => Allowed[from];

    public static bool CanMove(ClaimStatus from, ClaimStatus to) => Allowed[from].Contains(to);
}