namespace ClaimsWorkbench.Core.Services;

/// <summary>Talks to the outside world (partner repairer). Slow and unreliable by nature.</summary>
public interface IRepairerNotifier
{
    Task SendAsync(string repairer, string claimNumber, string text, CancellationToken ct);
}

/// <summary>Pretends to be a partner API: sometimes slow, sometimes failing.</summary>
public class FakeRepairerNotifier : IRepairerNotifier
{
    private readonly Random _random = new();
    private readonly double _failureRate;

    public FakeRepairerNotifier(double failureRate = 0.25) => _failureRate = failureRate;

    public async Task SendAsync(string repairer, string claimNumber, string text, CancellationToken ct)
    {
        await Task.Delay(_random.Next(200, 3000), ct);   // may exceed our timeout
        if (_random.NextDouble() < _failureRate)
            throw new InvalidOperationException("Repairer API returned 503.");
    }
}