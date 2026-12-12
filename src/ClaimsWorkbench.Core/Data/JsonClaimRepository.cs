using System.Text.Json;
using System.Text.Json.Serialization;
using ClaimsWorkbench.Core.Domain;

namespace ClaimsWorkbench.Core.Data;

/// <summary>
/// File-backed store. Every call re-reads the file so data is always fresh.
/// Writes go to a temp file first and are then swapped in, so a crash
/// mid-write can never leave a half-written database.
/// </summary>
public class JsonClaimRepository : IClaimRepository
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _path;
    private readonly object _lock = new();

    public JsonClaimRepository(string path)
    {
        _path = path;
        lock (_lock)
        {
            if (!File.Exists(_path))
                Write(SeedData.Create());
        }
    }

    public IReadOnlyList<Claim> GetAll()
    {
        lock (_lock) return Read().Claims;
    }

    public Claim? GetByNumber(string claimNumber)
    {
        lock (_lock)
            return Read().Claims.FirstOrDefault(c =>
                c.ClaimNumber.Equals(claimNumber, StringComparison.OrdinalIgnoreCase));
    }

    public Policy? GetPolicy(string policyNumber)
    {
        lock (_lock)
            return Read().Policies.FirstOrDefault(p =>
                p.PolicyNumber.Equals(policyNumber, StringComparison.OrdinalIgnoreCase));
    }

    public IReadOnlyList<Policy> GetPolicies()
    {
        lock (_lock) return Read().Policies;
    }

    public void Add(Claim claim)
    {
        lock (_lock)
        {
            var db = Read();
            if (db.Claims.Any(c => c.ClaimNumber == claim.ClaimNumber))
                throw new DomainException($"Claim {claim.ClaimNumber} already exists.");

            claim.Version = 1;
            db.Claims.Add(claim);
            Write(db);
        }
    }

    public void Save(Claim claim, int expectedVersion)
    {
        lock (_lock)
        {
            var db = Read();
            var index = db.Claims.FindIndex(c => c.ClaimNumber == claim.ClaimNumber);
            if (index < 0)
                throw new DomainException($"Claim {claim.ClaimNumber} not found.");

            if (db.Claims[index].Version != expectedVersion)
                throw new ConcurrencyException(
                    $"Claim {claim.ClaimNumber} was changed by someone else. Reload it and try again.");

            claim.Version = expectedVersion + 1;
            claim.UpdatedAt = DateTime.UtcNow;
            db.Claims[index] = claim;
            Write(db);
        }
    }

    public string NextClaimNumber()
    {
        lock (_lock)
        {
            var max = Read().Claims
                .Select(c => int.TryParse(c.ClaimNumber.Replace("CLM-", ""), out var n) ? n : 0)
                .DefaultIfEmpty(1000)
                .Max();
            return $"CLM-{max + 1}";
        }
    }

    private Database Read() =>
        JsonSerializer.Deserialize<Database>(File.ReadAllText(_path), Options) ?? new Database();

    private void Write(Database db)
    {
        var tmp = _path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(db, Options));
        File.Move(tmp, _path, overwrite: true);   // atomic swap
    }
}