using DocumentService.API.Data;
using DocumentService.API.DTOs;
using DocumentService.API.Entities;
using Microsoft.EntityFrameworkCore;

namespace DocumentService.API.Services;

public class DocumentService : IDocumentService
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<DocumentService> _logger;

    public DocumentService(AppDbContext dbContext, ILogger<DocumentService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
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

        _logger.LogInformation(
            "Created document {DocumentId} with status {Status} by {CreatedBy} for approver {ApproverId}",
            document.Id,
            document.Status,
            document.CreatedBy,
            document.ApproverId);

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

        var results = await query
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

        _logger.LogInformation(
            "Queried documents (Status={Status}, ApproverId={ApproverId}, CreatedBy={CreatedBy}) -> {Count} item(s)",
            status,
            approverId,
            createdBy,
            results.Count);

        return results;
    }

    public async Task<DocumentDetailResponse?> GetDocumentByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var document = await _dbContext.Documents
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

        if (document is null)
        {
            _logger.LogWarning("Document {DocumentId} was not found", id);
        }
        else
        {
            _logger.LogInformation(
                "Retrieved document {DocumentId} with status {Status} and {HistoryCount} approval history record(s)",
                id,
                document.Status,
                document.ApprovalHistories.Count);
        }

        return document;
    }

    public Task<DocumentTransitionResult> SubmitDocumentAsync(
        Guid id,
        SubmitDocumentRequest? request,
        CancellationToken cancellationToken = default)
    {
        return TransitionDocumentStatusAsync(
            id: id,
            expectedCurrentStatus: DocumentStatus.Draft,
            targetStatus: DocumentStatus.Submitted,
            action: "Submitted",
            actorId: request?.ActorId,
            comment: request?.Comment,
            defaultActorSelector: doc => doc.CreatedBy,
            requireComment: false,
            cancellationToken: cancellationToken);
    }

    public Task<DocumentTransitionResult> ApproveDocumentAsync(
        Guid id,
        ApproveDocumentRequest? request,
        CancellationToken cancellationToken = default)
    {
        return TransitionDocumentStatusAsync(
            id: id,
            expectedCurrentStatus: DocumentStatus.Submitted,
            targetStatus: DocumentStatus.Approved,
            action: "Approved",
            actorId: request?.ActorId,
            comment: request?.Comment,
            defaultActorSelector: doc => doc.ApproverId,
            requireComment: false,
            cancellationToken: cancellationToken);
    }

    public Task<DocumentTransitionResult> RejectDocumentAsync(
        Guid id,
        RejectDocumentRequest request,
        CancellationToken cancellationToken = default)
    {
        return TransitionDocumentStatusAsync(
            id: id,
            expectedCurrentStatus: DocumentStatus.Submitted,
            targetStatus: DocumentStatus.Rejected,
            action: "Rejected",
            actorId: request.ActorId,
            comment: request.Comment,
            defaultActorSelector: doc => doc.ApproverId,
            requireComment: true,
            cancellationToken: cancellationToken);
    }

    private async Task<DocumentTransitionResult> TransitionDocumentStatusAsync(
        Guid id,
        DocumentStatus expectedCurrentStatus,
        DocumentStatus targetStatus,
        string action,
        string? actorId,
        string? comment,
        Func<Document, string> defaultActorSelector,
        bool requireComment,
        CancellationToken cancellationToken)
    {
        if (requireComment && string.IsNullOrWhiteSpace(comment))
        {
            _logger.LogWarning(
                "Rejected transition {Action} for document {DocumentId}: comment is required",
                action,
                id);
            return DocumentTransitionResult.BadRequest(
                "Comment (rejection reason) is required when rejecting a document.");
        }

        var document = await _dbContext.Documents
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        if (document is null)
        {
            _logger.LogWarning(
                "Cannot perform {Action} on document {DocumentId}: document was not found",
                action,
                id);
            return DocumentTransitionResult.NotFound($"Document with ID '{id}' was not found.");
        }

        if (document.Status != expectedCurrentStatus)
        {
            _logger.LogWarning(
                "Invalid state transition for document {DocumentId}: attempted {Action} from {CurrentStatus}, expected {ExpectedStatus} (ActorId={ActorId})",
                document.Id,
                action,
                document.Status,
                expectedCurrentStatus,
                actorId);

            return DocumentTransitionResult.BadRequest(
                $"Cannot perform '{action}' on document '{document.Id}' when status is '{document.Status}'. Expected status: '{expectedCurrentStatus}'.");
        }

        var previousStatus = document.Status;
        var now = DateTime.UtcNow;
        var resolvedActorId = string.IsNullOrWhiteSpace(actorId)
            ? defaultActorSelector(document)
            : actorId.Trim();
        var normalizedComment = string.IsNullOrWhiteSpace(comment)
            ? null
            : comment.Trim();

        document.Status = targetStatus;
        document.UpdatedAt = now;

        var history = new ApprovalHistory
        {
            Id = Guid.NewGuid(),
            DocumentId = document.Id,
            Action = action,
            ActorId = resolvedActorId,
            Comment = normalizedComment,
            Timestamp = now
        };

        _dbContext.ApprovalHistories.Add(history);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Document {DocumentId} transitioned from {OldStatus} to {NewStatus} by {ActorId} (Action={Action})",
            document.Id,
            previousStatus,
            document.Status,
            resolvedActorId,
            action);

        var updatedDocument = await GetDocumentByIdAsync(document.Id, cancellationToken);
        return DocumentTransitionResult.Success(updatedDocument!);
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
