using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Api.Authorization;
using NetLMS.Application.Common.Paging;
using NetLMS.Application.Inventory;

namespace NetLMS.Api.Controllers;

[ApiController]
[Route("api/libraries/{libraryId}")]
[Authorize(Policy = Policies.Staff)]
public sealed class CopiesController(CopyService copies) : ControllerBase
{
    [HttpGet("copies")]
    public Task<PagedResponse<CopyResponse>> FindAll(
        long libraryId, [FromQuery] CopyFilter filter, [FromQuery] PageRequest pageable, CancellationToken cancellationToken)
    {
        return copies.FindAllAsync(libraryId, filter, pageable, cancellationToken);
    }

    // The whole library's copies by label state, not just a page of them
    [HttpGet("copies/label-summary")]
    public Task<LabelCountResponse> SummarizeLabels(long libraryId, CancellationToken cancellationToken)
    {
        return copies.SummarizeLabelsAsync(libraryId, cancellationToken);
    }

    [HttpGet("copies/{copyId}")]
    public Task<CopyResponse> FindOne(long libraryId, long copyId, CancellationToken cancellationToken)
    {
        return copies.FindOneAsync(libraryId, copyId, cancellationToken);
    }

    [HttpPost("copies/move")]
    public Task<List<CopyResponse>> Move(long libraryId, CopyMoveRequest request, CancellationToken cancellationToken)
    {
        return copies.MoveAsync(libraryId, request, cancellationToken);
    }

    [HttpPost("copies/{copyId}/damage")]
    [Authorize(Policy = Policies.Librarian)]
    public Task<CopyResponse> Damage(long libraryId, long copyId, CopyConditionRequest request, CancellationToken cancellationToken)
    {
        return copies.DamageAsync(libraryId, copyId, request.Reason!, cancellationToken);
    }

    [HttpPost("copies/{copyId}/repair")]
    [Authorize(Policy = Policies.Librarian)]
    public Task<CopyResponse> Repair(long libraryId, long copyId, CopyConditionRequest request, CancellationToken cancellationToken)
    {
        return copies.RepairAsync(libraryId, copyId, request.Reason!, cancellationToken);
    }

    [HttpGet("copies/{copyId}/condition-events")]
    public Task<List<CopyConditionEventResponse>> ConditionHistory(long libraryId, long copyId, CancellationToken cancellationToken)
    {
        return copies.ConditionHistoryAsync(libraryId, copyId, cancellationToken);
    }

    // A book's stock in this library
    [HttpGet("books/{bookId}/stock")]
    public Task<CopyCount> CountBook(long libraryId, long bookId, CancellationToken cancellationToken)
    {
        return copies.CountBookAsync(libraryId, bookId, cancellationToken);
    }
}
