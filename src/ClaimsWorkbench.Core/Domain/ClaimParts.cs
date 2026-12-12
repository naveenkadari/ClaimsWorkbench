namespace ClaimsWorkbench.Core.Domain;

public class ClaimEvent
{
    public DateTime At { get; set; } = DateTime.UtcNow;
    public string Description { get; set; } = "";
}

public class ClaimDocument
{
    public string FileName { get; set; } = "";
    public string Description { get; set; } = "";
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}

public class RepairerMessage
{
    public string Repairer { get; set; } = "";
    public string Text { get; set; } = "";
    public DeliveryStatus Delivery { get; set; }
    public DateTime At { get; set; } = DateTime.UtcNow;
}