using ClaimsWorkbench.Core.Domain;

namespace ClaimsWorkbench.Core.Data;

/// <summary>The shape of the JSON file on disk.</summary>
internal class Database
{
    public List<Policy> Policies { get; set; } = new();
    public List<Claim> Claims { get; set; } = new();
}