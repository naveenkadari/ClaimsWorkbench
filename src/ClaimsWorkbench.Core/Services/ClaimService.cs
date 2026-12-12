using ClaimsWorkbench.Core.Data;
using ClaimsWorkbench.Core.Domain;

namespace ClaimsWorkbench.Core.Services;

public class ClaimService
{
    private readonly IClaimRepository _repo;
    private readonly IRepairerNotifier _notifier;
    private readonly TimeSpan _notifyTimeout;

    public ClaimService(IClaimRepository repo, IRepairerNotifier notifier, TimeSpan? notifyTimeout = null)
    {
        _repo = repo;
        _notifier = notifier;
        _notifyTimeout = notifyTimeout ?? TimeSpan.FromSeconds(2);
    }

    // ---------- Reads ----------

    public Claim Get(string claimNumber) =>
    _repo.GetByNumber(claimNumber) ?? throw new NotFoundException($"Claim '{claimNumber}' not found.");

    public IReadOnlyList<Policy> ListPolicies() => _repo.GetPolicies();

    /// <summary>Caseload view: open claims first, biggest money at risk first.</summary>
    public IReadOnlyList<Claim> List(ClaimStatus? status = null, string? adjuster = null) =>
        _repo.GetAll()
            .Where(c => status is null || c.Status == status)
            .Where(c => string.IsNullOrWhiteSpace(adjuster) ||
                        c.Adjuster.Equals(adjuster, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(c => c.IsOpen)
            .ThenByDescending(c => c.OutstandingExposure)
            .ToList();

    public ExposureReport GetExposure()
    {
        var open = _repo.GetAll().Where(c => c.IsOpen).ToList();
        return new ExposureReport(
            open.Count,
            open.Sum(c => c.OutstandingExposure),
            open.GroupBy(c => c.Market).ToDictionary(g => g.Key, g => g.Sum(c => c.OutstandingExposure)),
            open.GroupBy(c => c.Adjuster).ToDictionary(g => g.Key, g => g.Sum(c => c.OutstandingExposure)),
            open.Where(c => c.ExceedsPolicyLimit).ToList());
    }

    // ---------- Writes (synchronous: all-or-nothing) ----------

    public Claim Create(string policyNumber, string claimantName, string phone,
                        ClaimType type, string description, decimal estimate, string adjuster)
    {
        if (string.IsNullOrWhiteSpace(claimantName)) throw new DomainException("Claimant name is required.");
        if (string.IsNullOrWhiteSpace(description))  throw new DomainException("Description is required.");
        if (estimate <= 0)                           throw new DomainException("Estimate must be greater than zero.");

        var policy = _repo.GetPolicy(policyNumber)
            ?? throw new DomainException($"Policy '{policyNumber}' not found.");

        var claim = new Claim
        {
            ClaimNumber = _repo.NextClaimNumber(),
            PolicyNumber = policy.PolicyNumber,
            Market = policy.Market,
            PolicyLimit = policy.CoverageLimit,
            Type = type,
            ClaimantName = claimantName.Trim(),
            ClaimantPhone = (phone ?? "").Trim(),
            Description = description.Trim(),
            EstimatedAmount = estimate,
            Adjuster = string.IsNullOrWhiteSpace(adjuster) ? "Unassigned" : adjuster.Trim()
        };

        claim.AddEvent("Claim created.");
        if (claim.ExceedsPolicyLimit)
            claim.AddEvent($"WARNING: estimate {estimate:N0} exceeds policy limit {policy.CoverageLimit:N0}.");

        _repo.Add(claim);
        return claim;
    }

    public Claim ChangeStatus(string claimNumber, ClaimStatus newStatus)
    {
        var claim = Get(claimNumber);
        var expected = claim.Version;

        if (!ClaimWorkflow.CanMove(claim.Status, newStatus))
        {
            var allowed = ClaimWorkflow.NextStates(claim.Status);
            throw new DomainException(
                $"Cannot move {claim.Status} -> {newStatus}. Allowed: " +
                (allowed.Count == 0 ? "none" : string.Join(", ", allowed)));
        }

        if (newStatus == ClaimStatus.Approved && claim.Documents.Count == 0)
            throw new DomainException("Attach at least one supporting document before approving.");

        if (newStatus == ClaimStatus.Settled && claim.PaidAmount < claim.PayableAmount)
            throw new DomainException(
                $"Cannot settle: {claim.PayableAmount - claim.PaidAmount:N0} still unpaid.");

        var old = claim.Status;
        claim.Status = newStatus;
        claim.AddEvent($"Status changed {old} -> {newStatus}.");
        _repo.Save(claim, expected);
        return claim;
    }

    public Claim AddDocument(string claimNumber, string fileName, string description)
    {
        if (string.IsNullOrWhiteSpace(fileName)) throw new DomainException("File name is required.");

        var claim = Get(claimNumber);
        var expected = claim.Version;
        if (!claim.IsOpen) throw new DomainException("Cannot attach documents to a closed claim.");

        claim.Documents.Add(new ClaimDocument
        {
            FileName = fileName.Trim(),
            Description = (description ?? "").Trim()
        });
        claim.AddEvent($"Document attached: {fileName.Trim()}.");
        _repo.Save(claim, expected);
        return claim;
    }

    public Claim RecordPayment(string claimNumber, decimal amount)
    {
        var claim = Get(claimNumber);
        var expected = claim.Version;

        if (claim.Status != ClaimStatus.Approved)
            throw new DomainException("Payments can only be recorded on Approved claims.");
        if (amount <= 0)
            throw new DomainException("Payment must be greater than zero.");
        if (amount > claim.OutstandingExposure)
            throw new DomainException($"Payment exceeds outstanding amount ({claim.OutstandingExposure:N0}).");

        claim.PaidAmount += amount;
        claim.AddEvent($"Payment recorded: {amount:N0}.");
        _repo.Save(claim, expected);
        return claim;
    }

    // ---------- Async side-effect: messaging a repairer ----------

    /// <summary>
    /// The claim is always updated with the message and its delivery result. If the repairer
    /// API is slow or down, the adjuster is not blocked forever and the failure is visible
    /// (DeliveryStatus.Failed) so it can be retried. A flaky partner never breaks the claim itself.
    /// </summary>
    public async Task<RepairerMessage> SendRepairerMessageAsync(
        string claimNumber, string repairer, string text, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(repairer)) throw new DomainException("Repairer name is required.");
        if (string.IsNullOrWhiteSpace(text))     throw new DomainException("Message cannot be empty.");

        _ = Get(claimNumber);   // fail fast if the claim does not exist

        var delivery = DeliveryStatus.Sent;
        string? failure = null;

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(_notifyTimeout);
        try
        {
            await _notifier.SendAsync(repairer, claimNumber, text, cts.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            delivery = DeliveryStatus.Failed;
            failure = $"timed out after {_notifyTimeout.TotalSeconds:0.#}s";
        }
        catch (Exception ex)
        {
            delivery = DeliveryStatus.Failed;
            failure = ex.Message;
        }

        var message = new RepairerMessage
        {
            Repairer = repairer.Trim(),
            Text = text.Trim(),
            Delivery = delivery
        };

        // Re-load so we don't overwrite changes made while we were waiting on the network.
        var claim = Get(claimNumber);
        var expected = claim.Version;
        claim.Messages.Add(message);
        claim.AddEvent(delivery == DeliveryStatus.Sent
            ? $"Message sent to {message.Repairer}."
            : $"Message to {message.Repairer} FAILED ({failure}).");
        _repo.Save(claim, expected);

        return message;
    }
}