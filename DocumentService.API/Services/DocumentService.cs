using DocumentService.API.Data;
using DocumentService.API.DTOs;
using DocumentService.API.Entities;
using Microsoft.EntityFrameworkCore;

namespace DocumentService.API.Services;

public class DocumentService : IDocumentService
{
    private readonly AppDbContext _dbContext;

    public DocumentService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DocumentResponse> CreateDocumentAsync(
        CreateDocumentRequest request,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var documentId = Guid.NewGuid();

        var document = new Document
        {
            Id = documentId,
            Title = request.Title.Trim(),
            Content = request.Content,
            Status = DocumentStatus.Draft,
            CreatedBy = request.CreatedBy.Trim(),
            ApproverId = request.ApproverId.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        var createdHistory = new ApprovalHistory
        {
            Id = Guid.NewGuid(),
            DocumentId = documentId,
            Action = "Created",
            ActorId = document.CreatedBy,
            Comment = null,
            Timestamp = now
        };

        document.ApprovalHistories.Add(createdHistory);

        _dbContext.Documents.Add(document);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDocumentResponse(document);
    }

    public async Task<IReadOnlyList<DocumentResponse>> GetDocumentsAsync(
        DocumentStatus? status = null,
        string? approverId = null,
        string? createdBy = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Documents.AsNoTracking().AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(d => d.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(approverId))
        {
            var trimmedApproverId = approverId.Trim();
            query = query.Where(d => d.ApproverId == trimmedApproverId);
        }

        if (!string.IsNullOrWhiteSpace(createdBy))
        {
            var trimmedCreatedBy = createdBy.Trim();
            query = query.Where(d => d.CreatedBy == trimmedCreatedBy);
        }

        return await query
            .OrderByDescending(d => d.CreatedAt)
            .Select(d => new DocumentResponse
            {
                Id = d.Id,
                Title = d.Title,
                Content = d.Content,
                Status = d.Status,
                CreatedBy = d.CreatedBy,
                ApproverId = d.ApproverId,
                CreatedAt = d.CreatedAt,
                UpdatedAt = d.UpdatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<DocumentDetailResponse?> GetDocumentByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Documents
            .AsNoTracking()
            .Where(d => d.Id == id)
            .Select(d => new DocumentDetailResponse
            {
                Id = d.Id,
                Title = d.Title,
                Content = d.Content,
                Status = d.Status,
                CreatedBy = d.CreatedBy,
                ApproverId = d.ApproverId,
                CreatedAt = d.CreatedAt,
                UpdatedAt = d.UpdatedAt,
                ApprovalHistories = d.ApprovalHistories
                    .OrderBy(h => h.Timestamp)
                    .Select(h => new ApprovalHistoryResponse
                    {
                        Id = h.Id,
                        DocumentId = h.DocumentId,
                        Action = h.Action,
                        ActorId = h.ActorId,
                        Comment = h.Comment,
                        Timestamp = h.Timestamp
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static DocumentResponse MapToDocumentResponse(Document document)
    {
        return new DocumentResponse
        {
            Id = document.Id,
            Title = document.Title,
            Content = document.Content,
            Status = document.Status,
            CreatedBy = document.CreatedBy,
            ApproverId = document.ApproverId,
            CreatedAt = document.CreatedAt,
            UpdatedAt = document.UpdatedAt
        };
    }
}
