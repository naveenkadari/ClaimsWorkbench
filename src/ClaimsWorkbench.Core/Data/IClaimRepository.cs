using ClaimsWorkbench.Core.Domain;

namespace ClaimsWorkbench.Core.Data;

public interface IClaimRepository
{
    IReadOnlyList<Claim> GetAll();
    Claim? GetByNumber(string claimNumber);
    Policy? GetPolicy(string policyNumber);
    IReadOnlyList<Policy> GetPolicies();

    /// <summary>Inserts a brand-new claim.</summary>
    void Add(Claim claim);

    /// <summary>
    /// Saves changes. Throws <see cref="ConcurrencyException"/> if the stored
    /// version is no longer <paramref name="expectedVersion"/>.
    /// </summary>
    void Save(Claim claim, int expectedVersion);

    string NextClaimNumber();
}