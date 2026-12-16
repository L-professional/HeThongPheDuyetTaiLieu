namespace Shared.Contracts.Events;

public sealed record DocumentApprovedEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public Guid CorrelationId { get; init; } = Guid.NewGuid();
    public Guid DocumentId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string CreatedBy { get; init; } = string.Empty;
    public string ApproverId { get; init; } = string.Empty;
    public DateTime ApprovedAt { get; init; }
    public string? Comment { get; init; }
}
