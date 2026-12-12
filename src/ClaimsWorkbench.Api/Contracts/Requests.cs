using ClaimsWorkbench.Core.Domain;

namespace ClaimsWorkbench.Api.Contracts;

public record CreateClaimRequest(
    string PolicyNumber,
    string ClaimantName,
    string? ClaimantPhone,
    ClaimType Type,
    string Description,
    decimal EstimatedAmount,
    string? Adjuster);

public record ChangeStatusRequest(ClaimStatus NewStatus);

public record AddDocumentRequest(string FileName, string? Description);

public record RecordPaymentRequest(decimal Amount);

public record SendMessageRequest(string Repairer, string Text);