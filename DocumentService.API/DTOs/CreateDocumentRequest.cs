using System.ComponentModel.DataAnnotations;

namespace DocumentService.API.DTOs;

public class CreateDocumentRequest
{
    [Required]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Content { get; set; } = string.Empty;

    [Required]
    public string CreatedBy { get; set; } = string.Empty;

    [Required]
    public string ApproverId { get; set; } = string.Empty;
}
