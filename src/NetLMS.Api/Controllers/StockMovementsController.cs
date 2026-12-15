using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Api.Authorization;
using NetLMS.Application.Common.Paging;
using NetLMS.Application.Inventory;

namespace NetLMS.Api.Controllers;

[ApiController]
[Route("api/libraries/{libraryId}")]
[Authorize(Policy = Policies.Staff)]
public sealed class StockMovementsController(StockMovementService movements) : ControllerBase
{
    [HttpGet("stock-movements")]
    public Task<PagedResponse<StockMovementSummaryResponse>> FindAll(
        long libraryId, [FromQuery] StockMovementFilter filter, [FromQuery] PageRequest pageable, CancellationToken cancellationToken)
    {
        return movements.FindAllAsync(libraryId, filter, pageable, cancellationToken);
    }

    [HttpGet("stock-movements/{movementId}")]
    public Task<StockMovementDetailResponse> FindOne(long libraryId, long movementId, CancellationToken cancellationToken)
    {
        return movements.FindOneAsync(libraryId, movementId, cancellationToken);
    }

    [HttpPost("stock-entries")]
    public async Task<ActionResult<StockEntryResponse>> RegisterEntry(long libraryId, StockEntryRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await movements.RegisterEntryAsync(libraryId, request, cancellationToken));
    }

    [HttpPost("stock-exits")]
    [Authorize(Policy = Policies.Librarian)]
    public async Task<ActionResult<StockExitResponse>> RegisterExit(long libraryId, StockExitRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await movements.RegisterExitAsync(libraryId, request, cancellationToken));
    }

    [HttpPost("stock-recoveries")]
    public async Task<ActionResult<StockEntryResponse>> RegisterRecovery(long libraryId, StockRecoveryRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await movements.RegisterRecoveryAsync(libraryId, request, cancellationToken));
    }

    [HttpPost("stock-transfers")]
    [Authorize(Policy = Policies.Librarian)]
    public async Task<ActionResult<StockTransferResponse>> RegisterTransfer(long libraryId, StockTransferRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await movements.RegisterTransferAsync(libraryId, request, cancellationToken));
    }
}
