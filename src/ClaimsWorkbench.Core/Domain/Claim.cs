namespace ClaimsWorkbench.Core.Domain;

public class Claim
{
    public string ClaimNumber { get; set; } = "";
    public string PolicyNumber { get; set; } = "";
    public string Market { get; set; } = "";
    public ClaimType Type { get; set; }
    public ClaimStatus Status { get; set; } = ClaimStatus.Submitted;

    public string ClaimantName { get; set; } = "";
    public string ClaimantPhone { get; set; } = "";
    public string Description { get; set; } = "";
    public string Adjuster { get; set; } = "";

    public decimal EstimatedAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal PolicyLimit { get; set; }

    /// <summary>Optimistic-concurrency token. Incremented on every successful save.</summary>
    public int Version { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public List<ClaimEvent> Events { get; set; } = new();
    public List<ClaimDocument> Documents { get; set; } = new();
    public List<RepairerMessage> Messages { get; set; } = new();

    /// <summary>The most we could ever owe: the estimate, capped by the policy limit.</summary>
    public decimal PayableAmount => Math.Min(EstimatedAmount, PolicyLimit);

    public bool IsOpen => Status is not (ClaimStatus.Rejected or ClaimStatus.Settled or ClaimStatus.Closed);

    /// <summary>Money we still expect to pay out. Zero once the claim is no longer open.</summary>
    public decimal OutstandingExposure => IsOpen ? Math.Max(0, PayableAmount - PaidAmount) : 0;

    public bool ExceedsPolicyLimit => EstimatedAmount > PolicyLimit;

    public void AddEvent(string description) =>
        Events.Add(new ClaimEvent { At = DateTime.UtcNow, Description = description });
}