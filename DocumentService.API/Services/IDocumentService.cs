using DocumentService.API.DTOs;
using DocumentService.API.Entities;

namespace DocumentService.API.Services;

public interface IDocumentService
{
    Task<DocumentResponse> CreateDocumentAsync(
        CreateDocumentRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DocumentResponse>> GetDocumentsAsync(
        DocumentStatus? status = null,
        string? approverId = null,
        string? createdBy = null,
        CancellationToken cancellationToken = default);

    Task<DocumentDetailResponse?> GetDocumentByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
