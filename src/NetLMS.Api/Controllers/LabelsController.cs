using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using NetLMS.Api.Authorization;
using NetLMS.Application.Inventory;

namespace NetLMS.Api.Controllers;

[ApiController]
[Route("api/libraries/{libraryId}")]
[Authorize(Policy = Policies.Staff)]
public sealed class LabelsController(LabelService labels) : ControllerBase
{
    [HttpGet("books/{bookId}/label-suggestion")]
    public Task<LabelSuggestion> Suggest(long libraryId, long bookId, int? copyNumber, CancellationToken cancellationToken)
    {
        return labels.SuggestAsync(libraryId, bookId, copyNumber, cancellationToken);
    }

    [HttpGet("copies/{copyId}/label")]
    public Task<CopyLabelResponse> Get(long libraryId, long copyId, CancellationToken cancellationToken)
    {
        return labels.GetByCopyIdAsync(libraryId, copyId, cancellationToken);
    }

    // The book's label in this library, which all its copies follow
    [HttpPost("books/{bookId}/label")]
    public async Task<ActionResult<BookLabelResponse>> Create(long libraryId, long bookId, LabelRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await labels.CreateAsync(libraryId, bookId, request.Parts, cancellationToken));
    }

    [HttpGet("books/{bookId}/label")]
    public Task<BookLabelResponse> GetPattern(long libraryId, long bookId, CancellationToken cancellationToken)
    {
        return labels.GetPatternAsync(libraryId, bookId, cancellationToken);
    }

    [HttpPut("books/{bookId}/label")]
    [Authorize(Policy = Policies.Librarian)]
    public Task<BookLabelResponse> Customize(long libraryId, long bookId, LabelCustomizeRequest request, CancellationToken cancellationToken)
    {
        return labels.CustomizeAsync(libraryId, bookId, request, cancellationToken);
    }

    [HttpPost("books/{bookId}/label/refresh")]
    public Task<BookLabelResponse> Refresh(
        long libraryId, long bookId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LabelRequest? request, CancellationToken cancellationToken)
    {
        return labels.RefreshAsync(libraryId, bookId, (request ?? new(null)).Parts, cancellationToken);
    }

    [HttpGet("books/{bookId}/label/history")]
    public Task<List<BookLabelRevisionResponse>> History(long libraryId, long bookId, CancellationToken cancellationToken)
    {
        return labels.GetHistoryAsync(libraryId, bookId, cancellationToken);
    }

    [HttpPost("labels/sheet")]
    public async Task<FileContentResult> Sheet(long libraryId, LabelSheetRequest request, CancellationToken cancellationToken)
    {
        byte[] pdf = await labels.PrintSheetAsync(libraryId, request.CopyIds!, cancellationToken);
        Response.Headers.ContentDisposition = "inline; filename=\"tejuelos.pdf\"";
        return File(pdf, "application/pdf");
    }

    [HttpPost("labels/mark-placed")]
    public Task<List<CopyLabelResponse>> MarkPlaced(long libraryId, MarkPlacedRequest request, CancellationToken cancellationToken)
    {
        return labels.MarkPlacedAsync(libraryId, request.Labels!, cancellationToken);
    }
}
