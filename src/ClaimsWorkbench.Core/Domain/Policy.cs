namespace ClaimsWorkbench.Core.Domain;

public class Policy
{
    public string PolicyNumber { get; set; } = "";
    public string HolderName { get; set; } = "";
    public string Market { get; set; } = "";
    public decimal CoverageLimit { get; set; }
}