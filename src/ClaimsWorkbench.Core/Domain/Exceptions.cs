namespace ClaimsWorkbench.Core.Domain;

/// <summary>A business rule was broken (bad transition, missing document, overpayment...).</summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}

/// <summary>Someone else changed the claim after we loaded it (stale data).</summary>
public class ConcurrencyException : Exception
{
    public ConcurrencyException(string message) : base(message) { }
}

/// <summary>The requested claim does not exist.</summary>
public class NotFoundException : DomainException
{
    public NotFoundException(string message) : base(message) { }
}