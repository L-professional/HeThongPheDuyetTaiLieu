namespace DocumentService.API.Entities;

public class ApprovalHistory
{
    public Guid Id { get; set; }
    public Guid DocumentId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string ActorId { get; set; } = string.Empty;
    public string? Comment { get; set; }
    public DateTime Timestamp { get; set; }

    // Navigation property
    public Document Document { get; set; } = null!;
}
