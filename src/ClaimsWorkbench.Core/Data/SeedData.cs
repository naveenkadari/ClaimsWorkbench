using ClaimsWorkbench.Core.Domain;

namespace ClaimsWorkbench.Core.Data;

/// <summary>Starter data so the app has something to show on first run.</summary>
internal static class SeedData
{
    public static Database Create()
    {
        var db = new Database();

        db.Policies.AddRange(new[]
        {
            new Policy { PolicyNumber = "POL-001", HolderName = "Ravi Kumar",  Market = "India",     CoverageLimit = 500_000m },
            new Policy { PolicyNumber = "POL-002", HolderName = "Mei Tan",     Market = "Singapore", CoverageLimit = 80_000m },
            new Policy { PolicyNumber = "POL-003", HolderName = "Anna Müller", Market = "Germany",   CoverageLimit = 120_000m },
        });

        db.Claims.Add(Make("CLM-1001", "POL-001", "India", ClaimType.Motor, ClaimStatus.UnderReview,
            "Ravi Kumar", "+91-90000-11111", "Rear-end collision at signal", 120_000m, 0m, 500_000m, "Priya"));

        db.Claims.Add(Make("CLM-1002", "POL-002", "Singapore", ClaimType.Property, ClaimStatus.Submitted,
            "Mei Tan", "+65-8000-2222", "Kitchen fire damage", 95_000m, 0m, 80_000m, "Priya"));

        db.Claims.Add(Make("CLM-1003", "POL-003", "Germany", ClaimType.Motor, ClaimStatus.Approved,
            "Anna Müller", "+49-170-3333", "Hail damage to roof and bonnet", 30_000m, 10_000m, 120_000m, "Arjun"));

        return db;
    }

    private static Claim Make(string number, string policy, string market, ClaimType type, ClaimStatus status,
        string name, string phone, string description, decimal estimate, decimal paid, decimal limit, string adjuster)
    {
        var claim = new Claim
        {
            ClaimNumber = number, PolicyNumber = policy, Market = market, Type = type, Status = status,
            ClaimantName = name, ClaimantPhone = phone, Description = description,
            EstimatedAmount = estimate, PaidAmount = paid, PolicyLimit = limit,
            Adjuster = adjuster, Version = 1
        };

        claim.AddEvent("Claim created (seed data).");

        // An approved claim must already have a document, otherwise the data breaks our own rule.
        if (status == ClaimStatus.Approved)
            claim.Documents.Add(new ClaimDocument { FileName = "estimate.pdf", Description = "Repair estimate" });

        return claim;
    }
}