using ClaimsWorkbench.Core.Data;
using ClaimsWorkbench.Core.Domain;
using ClaimsWorkbench.Core.Services;

namespace ClaimsWorkbench.Tests;

/// <summary>A throw-away database file that is deleted when the test ends.</summary>
public sealed class TempDb : IDisposable
{
    public string FilePath { get; } =
        Path.Combine(Path.GetTempPath(), $"claims-{Guid.NewGuid():N}.json");

    public JsonClaimRepository CreateRepository() => new(FilePath);

    public void Dispose()
    {
        foreach (var file in new[] { FilePath, FilePath + ".tmp" })
            if (File.Exists(file)) File.Delete(file);
    }
}

/// <summary>Partner repairer that always accepts the message.</summary>
public sealed class OkNotifier : IRepairerNotifier
{
    public Task SendAsync(string repairer, string claimNumber, string text, CancellationToken ct) =>
        Task.CompletedTask;
}

/// <summary>Partner repairer that is always down.</summary>
public sealed class DownNotifier : IRepairerNotifier
{
    public Task SendAsync(string repairer, string claimNumber, string text, CancellationToken ct) =>
        throw new InvalidOperationException("Repairer API returned 503.");
}

/// <summary>Simulates another adjuster editing the claim while our message is in flight.</summary>
public sealed class EditingNotifier : IRepairerNotifier
{
    private readonly IClaimRepository _repo;

    public EditingNotifier(IClaimRepository repo) => _repo = repo;

    public Task SendAsync(string repairer, string claimNumber, string text, CancellationToken ct)
    {
        var claim = _repo.GetByNumber(claimNumber)!;
        claim.Documents.Add(new ClaimDocument { FileName = "added-meanwhile.pdf" });
        _repo.Save(claim, claim.Version);
        return Task.CompletedTask;
    }
}

public static class Setup
{
    public static ClaimService Service(JsonClaimRepository repo, IRepairerNotifier? notifier = null) =>
        new(repo, notifier ?? new OkNotifier(), TimeSpan.FromMilliseconds(200));
}