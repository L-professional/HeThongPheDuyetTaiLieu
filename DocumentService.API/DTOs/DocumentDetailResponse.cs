namespace DocumentService.API.DTOs;

public class DocumentDetailResponse : DocumentResponse
{
    public List<ApprovalHistoryResponse> ApprovalHistories { get; set; } = new();
}
