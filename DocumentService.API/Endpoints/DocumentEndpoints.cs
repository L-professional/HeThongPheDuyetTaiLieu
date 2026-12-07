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
