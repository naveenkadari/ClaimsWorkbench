using ClaimsWorkbench.Core.Domain;

namespace ClaimsWorkbench.Core.Services;

public record ExposureReport(
    int OpenClaims,
    decimal TotalExposure,
    IReadOnlyDictionary<string, decimal> ByMarket,
    IReadOnlyDictionary<string, decimal> ByAdjuster,
    IReadOnlyList<Claim> OverLimitClaims);