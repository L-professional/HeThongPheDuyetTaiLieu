using System.ComponentModel.DataAnnotations;

namespace DocumentService.API.DTOs;

public class RejectDocumentRequest
{
    public string? ActorId { get; set; }

    [Required(AllowEmptyStrings = false, ErrorMessage = "Comment (rejection reason) is required.")]
    public string Comment { get; set; } = string.Empty;
}
