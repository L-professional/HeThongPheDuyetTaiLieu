using DocumentService.API.DTOs;
using DocumentService.API.Entities;
using DocumentService.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace DocumentService.API.Controllers;

[ApiController]
[Route("api/documents")]
public class DocumentsController : ControllerBase
{
    private readonly IDocumentService _documentService;

    public DocumentsController(IDocumentService documentService)
    {
        _documentService = documentService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(DocumentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DocumentResponse>> CreateDocument(
        [FromBody] CreateDocumentRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _documentService.CreateDocumentAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetDocumentById), new { id = created.Id }, created);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<DocumentResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DocumentResponse>>> GetDocuments(
        [FromQuery] DocumentStatus? status,
        [FromQuery] string? approverId,
        [FromQuery] string? createdBy,
        CancellationToken cancellationToken)
    {
        var documents = await _documentService.GetDocumentsAsync(
            status,
            approverId,
            createdBy,
            cancellationToken);

        return Ok(documents);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(DocumentDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DocumentDetailResponse>> GetDocumentById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var document = await _documentService.GetDocumentByIdAsync(id, cancellationToken);
        if (document is null)
        {
            return NotFound();
        }

        return Ok(document);
    }
}
