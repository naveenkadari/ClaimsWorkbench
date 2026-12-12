using ClaimsWorkbench.Core.Domain;
using Xunit;

namespace ClaimsWorkbench.Tests;

public class JsonClaimRepositoryTests : IDisposable
{
    private readonly TempDb _db = new();

    public void Dispose() => _db.Dispose();

    [Fact]
    public void Seeds_three_claims_and_three_policies_on_first_run()
    {
        var repo = _db.CreateRepository();
        Assert.True(File.Exists(_db.FilePath));
        Assert.Equal(3, repo.GetAll().Count);
        Assert.Equal(3, repo.GetPolicies().Count);
    }

    [Fact]
    public void Does_not_reseed_an_existing_database()
    {
        var first = _db.CreateRepository();
        var claim = first.GetByNumber("CLM-1001")!;
        claim.Description = "changed";
        first.Save(claim, claim.Version);

        var second = _db.CreateRepository();   // same file, new instance
        Assert.Equal("changed", second.GetByNumber("CLM-1001")!.Description);
    }

    [Fact]
    public void Save_increments_the_version_and_persists_it()
    {
        var repo = _db.CreateRepository();
        var claim = repo.GetByNumber("CLM-1001")!;
        Assert.Equal(1, claim.Version);

        repo.Save(claim, 1);

        Assert.Equal(2, claim.Version);
        Assert.Equal(2, repo.GetByNumber("CLM-1001")!.Version);
    }

    [Fact]
    public void Saving_an_unknown_claim_throws()
    {
        var repo = _db.CreateRepository();
        var ghost = new Claim { ClaimNumber = "CLM-9999" };
        Assert.Throws<DomainException>(() => repo.Save(ghost, 1));
    }

    [Fact]
    public void Adding_a_duplicate_claim_number_throws()
    {
        var repo = _db.CreateRepository();
        var duplicate = repo.GetByNumber("CLM-1001")!;
        Assert.Throws<DomainException>(() => repo.Add(duplicate));
    }

    [Fact]
    public void Add_sets_version_one_and_persists()
    {
        var repo = _db.CreateRepository();
        var claim = new Claim { ClaimNumber = repo.NextClaimNumber(), Description = "New" };

        repo.Add(claim);

        Assert.Equal(1, claim.Version);
        Assert.Equal("New", _db.CreateRepository().GetByNumber(claim.ClaimNumber)!.Description);
    }

    [Fact]
    public void Next_claim_number_follows_the_highest_existing_one()
    {
        var repo = _db.CreateRepository();
        Assert.Equal("CLM-1004", repo.NextClaimNumber());

        repo.Add(new Claim { ClaimNumber = "CLM-1004" });

        Assert.Equal("CLM-1005", repo.NextClaimNumber());
    }

    [Fact]
    public void Lookups_are_case_insensitive()
    {
        var repo = _db.CreateRepository();
        Assert.NotNull(repo.GetByNumber("clm-1001"));
        Assert.NotNull(repo.GetPolicy("pol-001"));
    }

    [Fact]
    public void Missing_lookups_return_null()
    {
        var repo = _db.CreateRepository();
        Assert.Null(repo.GetByNumber("CLM-9999"));
        Assert.Null(repo.GetPolicy("POL-999"));
    }

    [Fact]
    public void A_stale_save_from_a_second_repository_instance_is_rejected()
    {
        var repoA = _db.CreateRepository();
        var repoB = _db.CreateRepository();   // simulates a second process on the same file
        var a = repoA.GetByNumber("CLM-1001")!;
        var b = repoB.GetByNumber("CLM-1001")!;

        a.Description = "A";
        repoA.Save(a, a.Version);

        b.Description = "B";
        Assert.Throws<ConcurrencyException>(() => repoB.Save(b, b.Version));

        // The loser did not overwrite the winner.
        Assert.Equal("A", repoA.GetByNumber("CLM-1001")!.Description);
    }

    [Fact]
    public void No_temp_file_is_left_behind_after_a_save()
    {
        var repo = _db.CreateRepository();
        var claim = repo.GetByNumber("CLM-1001")!;
        repo.Save(claim, claim.Version);

        Assert.False(File.Exists(_db.FilePath + ".tmp"));
    }

    [Fact]
    public void Enums_are_stored_as_readable_text()
    {
        _db.CreateRepository();
        var text = File.ReadAllText(_db.FilePath);
        Assert.Contains("\"UnderReview\"", text);
        Assert.Contains("\"Motor\"", text);
    }

    [Fact]
    public void Returned_claims_are_copies_until_saved()
    {
        var repo = _db.CreateRepository();
        var copy = repo.GetByNumber("CLM-1001")!;
        copy.Description = "edited but not saved";

        Assert.NotEqual("edited but not saved", repo.GetByNumber("CLM-1001")!.Description);
    }

    [Fact]
    public void Concurrent_adds_in_one_process_do_not_lose_data()
    {
        var repo = _db.CreateRepository();

        Parallel.For(0, 20, i => repo.Add(new Claim { ClaimNumber = $"CLM-{2000 + i}" }));

        Assert.Equal(23, repo.GetAll().Count);   // 3 seed + 20 added
    }
}