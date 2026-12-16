using System.ComponentModel.DataAnnotations;
using DocumentService.API.DTOs;
using DocumentService.API.Entities;
using DocumentService.API.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace DocumentService.API.Endpoints;

public static class DocumentEndpoints
{
    public static IEndpointRouteBuilder MapDocumentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/documents")
            .WithTags("Documents");

        group.MapPost("/", CreateDocument)
            .WithName("CreateDocument");

        group.MapGet("/", GetDocuments)
            .WithName("GetDocuments");

        group.MapGet("/{id:guid}", GetDocumentById)
            .WithName("GetDocumentById");

        group.MapPost("/{id:guid}/submit", SubmitDocument)
            .WithName("SubmitDocument");

        group.MapPost("/{id:guid}/approve", ApproveDocument)
            .WithName("ApproveDocument");

        group.MapPost("/{id:guid}/reject", RejectDocument)
            .WithName("RejectDocument");

        return app;
    }

    private static async Task<Results<CreatedAtRoute<DocumentResponse>, ValidationProblem>> CreateDocument(
        [FromBody] CreateDocumentRequest request,
        IDocumentService documentService,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("DocumentService.API.Endpoints.DocumentEndpoints");

        if (!TryValidateRequest(request, out var validationErrors))
        {
            logger.LogWarning("CreateDocument validation failed for Title={Title}", request.Title);
            return TypedResults.ValidationProblem(validationErrors);
        }

        logger.LogInformation(
            "Handling POST /api/documents for CreatedBy={CreatedBy}, ApproverId={ApproverId}",
            request.CreatedBy,
            request.ApproverId);

        var created = await documentService.CreateDocumentAsync(request, cancellationToken);
        return TypedResults.CreatedAtRoute(created, "GetDocumentById", new { id = created.Id });
    }

    private static async Task<Ok<IReadOnlyList<DocumentResponse>>> GetDocuments(
        [FromQuery] DocumentStatus? status,
        [FromQuery] string? approverId,
        [FromQuery] string? createdBy,
        IDocumentService documentService,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("DocumentService.API.Endpoints.DocumentEndpoints");
        logger.LogInformation(
            "Handling GET /api/documents with Status={Status}, ApproverId={ApproverId}, CreatedBy={CreatedBy}",
            status,
            approverId,
            createdBy);

        var documents = await documentService.GetDocumentsAsync(
            status,
            approverId,
            createdBy,
            cancellationToken);

        return TypedResults.Ok(documents);
    }

    private static async Task<Results<Ok<DocumentDetailResponse>, NotFound>> GetDocumentById(
        Guid id,
        IDocumentService documentService,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("DocumentService.API.Endpoints.DocumentEndpoints");
        logger.LogInformation("Handling GET /api/documents/{DocumentId}", id);

        var document = await documentService.GetDocumentByIdAsync(id, cancellationToken);
        if (document is null)
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(document);
    }

    private static async Task<Results<Ok<DocumentDetailResponse>, BadRequest<ProblemDetails>, NotFound<ProblemDetails>>> SubmitDocument(
        Guid id,
        [FromBody] SubmitDocumentRequest? request,
        IDocumentService documentService,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("DocumentService.API.Endpoints.DocumentEndpoints");
        logger.LogInformation(
            "Handling POST /api/documents/{DocumentId}/submit by ActorId={ActorId}",
            id,
            request?.ActorId);

        var result = await documentService.SubmitDocumentAsync(id, request, cancellationToken);
        return MapTransitionResult(result);
    }

    private static async Task<Results<Ok<DocumentDetailResponse>, BadRequest<ProblemDetails>, NotFound<ProblemDetails>>> ApproveDocument(
        Guid id,
        [FromBody] ApproveDocumentRequest? request,
        IDocumentService documentService,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("DocumentService.API.Endpoints.DocumentEndpoints");
        logger.LogInformation(
            "Handling POST /api/documents/{DocumentId}/approve by ActorId={ActorId}",
            id,
            request?.ActorId);

        var result = await documentService.ApproveDocumentAsync(id, request, cancellationToken);
        return MapTransitionResult(result);
    }

    private static async Task<Results<Ok<DocumentDetailResponse>, BadRequest<ProblemDetails>, NotFound<ProblemDetails>>> RejectDocument(
        Guid id,
        [FromBody] RejectDocumentRequest request,
        IDocumentService documentService,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("DocumentService.API.Endpoints.DocumentEndpoints");

        if (!TryValidateRequest(request, out var validationErrors))
        {
            var detail = string.Join(" ", validationErrors.Values.SelectMany(v => v));
            logger.LogWarning("RejectDocument validation failed for DocumentId={DocumentId}: {Detail}", id, detail);
            return TypedResults.BadRequest(new ProblemDetails
            {
                Title = "Invalid rejection request",
                Status = StatusCodes.Status400BadRequest,
                Detail = detail
            });
        }

        logger.LogInformation(
            "Handling POST /api/documents/{DocumentId}/reject by ActorId={ActorId}",
            id,
            request.ActorId);

        var result = await documentService.RejectDocumentAsync(id, request, cancellationToken);
        return MapTransitionResult(result);
    }

    private static Results<Ok<DocumentDetailResponse>, BadRequest<ProblemDetails>, NotFound<ProblemDetails>> MapTransitionResult(
        DocumentTransitionResult result)
    {
        if (result.Succeeded && result.Document is not null)
        {
            return TypedResults.Ok(result.Document);
        }

        if (result.ErrorType == TransitionErrorType.NotFound)
        {
            return TypedResults.NotFound(new ProblemDetails
            {
                Title = "Document not found",
                Status = StatusCodes.Status404NotFound,
                Detail = result.ErrorMessage
            });
        }

        return TypedResults.BadRequest(new ProblemDetails
        {
            Title = "Invalid state transition",
            Status = StatusCodes.Status400BadRequest,
            Detail = result.ErrorMessage
        });
    }

    private static bool TryValidateRequest<T>(T request, out Dictionary<string, string[]> errors)
    {
        var results = new List<ValidationResult>();
        var context = new ValidationContext(request!);
        var isValid = Validator.TryValidateObject(request!, context, results, validateAllProperties: true);

        errors = results
            .SelectMany(r => (r.MemberNames.Any() ? r.MemberNames : new[] { string.Empty })
                .Select(member => new { Member = member, Message = r.ErrorMessage ?? "Invalid value." }))
            .GroupBy(x => x.Member)
            .ToDictionary(
                g => g.Key,
                g => g.Select(x => x.Message).ToArray());

        return isValid;
    }
}
