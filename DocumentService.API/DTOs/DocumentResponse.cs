using DocumentService.API.Entities;

namespace DocumentService.API.DTOs;

public class DocumentResponse
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DocumentStatus Status { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public string ApproverId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
