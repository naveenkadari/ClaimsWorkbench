using ClaimsWorkbench.Core.Domain;
using ClaimsWorkbench.Core.Services;

namespace ClaimsWorkbench.Api.Contracts;

/// <summary>Lightweight row for the caseload list.</summary>
public record ClaimSummaryDto(
    string ClaimNumber,
    ClaimStatus Status,
    ClaimType Type,
    string Market,
    string Adjuster,
    string ClaimantName,
    decimal EstimatedAmount,
    decimal PaidAmount,
    decimal OutstandingExposure,
    bool ExceedsPolicyLimit,
    bool IsOpen,
    DateTime UpdatedAt);

/// <summary>Everything the detail screen needs in one call.</summary>
public record ClaimDetailDto(
    string ClaimNumber,
    ClaimStatus Status,
    ClaimType Type,
    string Market,
    string PolicyNumber,
    decimal PolicyLimit,
    string Adjuster,
    string ClaimantName,
    string ClaimantPhone,
    string Description,
    decimal EstimatedAmount,
    decimal PayableAmount,
    decimal PaidAmount,
    decimal OutstandingExposure,
    bool ExceedsPolicyLimit,
    bool IsOpen,
    int Version,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<ClaimStatus> AllowedNextStatuses,
    IReadOnlyList<ClaimDocument> Documents,
    IReadOnlyList<RepairerMessage> Messages,
    IReadOnlyList<ClaimEvent> Events);

public record ExposureDto(
    int OpenClaims,
    decimal TotalExposure,
    IReadOnlyDictionary<string, decimal> ByMarket,
    IReadOnlyDictionary<string, decimal> ByAdjuster,
    IReadOnlyList<ClaimSummaryDto> OverLimitClaims);

public static class Mapper
{
    public static ClaimSummaryDto ToSummary(Claim c) => new(
        c.ClaimNumber, c.Status, c.Type, c.Market, c.Adjuster, c.ClaimantName,
        c.EstimatedAmount, c.PaidAmount, c.OutstandingExposure,
        c.ExceedsPolicyLimit, c.IsOpen, c.UpdatedAt);

    public static ClaimDetailDto ToDetail(Claim c) => new(
        c.ClaimNumber, c.Status, c.Type, c.Market, c.PolicyNumber, c.PolicyLimit,
        c.Adjuster, c.ClaimantName, c.ClaimantPhone, c.Description,
        c.EstimatedAmount, c.PayableAmount, c.PaidAmount, c.OutstandingExposure,
        c.ExceedsPolicyLimit, c.IsOpen, c.Version, c.CreatedAt, c.UpdatedAt,
        ClaimWorkflow.NextStates(c.Status),
        c.Documents,
        c.Messages,
        c.Events.OrderByDescending(e => e.At).ToList());

    public static ExposureDto ToDto(ExposureReport r) => new(
        r.OpenClaims, r.TotalExposure, r.ByMarket, r.ByAdjuster,
        r.OverLimitClaims.Select(ToSummary).ToList());
}