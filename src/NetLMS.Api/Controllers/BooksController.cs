using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Api.Authorization;
using NetLMS.Application.Catalog;
using NetLMS.Application.Common.Paging;
using NetLMS.Application.Inventory;

namespace NetLMS.Api.Controllers;

// Without an institution in the path it is the shared catalog, which the service keeps to admins
[ApiController]
[Route("api/books")]
[Route("api/institutions/{institutionId}/books")]
public sealed class BooksController(BookService books) : ControllerBase
{
    [HttpGet]
    public Task<PagedResponse<BookResponse>> FindAll(
        [FromRoute] long? institutionId, [FromQuery] BookFilter filter, [FromQuery] PageRequest pageable, CancellationToken cancellationToken)
    {
        return books.FindAllAsync(institutionId, filter, pageable, cancellationToken);
    }

    [HttpGet("stock")]
    public Task<StockSummary> SummarizeStock([FromRoute] long? institutionId, long? libraryId, CancellationToken cancellationToken)
    {
        return books.SummarizeStockAsync(institutionId, libraryId, cancellationToken);
    }

    [HttpGet("{id}")]
    public Task<BookResponse> FindOne([FromRoute] long? institutionId, long id, CancellationToken cancellationToken)
    {
        return books.FindOneAsync(institutionId, id, cancellationToken);
    }

    [HttpPost]
    [Authorize(Policy = Policies.Staff)]
    public async Task<ActionResult<BookResponse>> Create([FromRoute] long? institutionId, BookRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await books.CreateAsync(institutionId, request, cancellationToken));
    }

    [HttpPut("{id}")]
    [Authorize(Policy = Policies.Staff)]
    public Task<BookResponse> Edit([FromRoute] long? institutionId, long id, BookRequest request, CancellationToken cancellationToken)
    {
        return books.EditAsync(institutionId, id, request, cancellationToken);
    }

    [HttpPatch("{id}/deactivate")]
    [Authorize(Policy = Policies.Staff)]
    public Task<BookResponse> Deactivate([FromRoute] long? institutionId, long id, CancellationToken cancellationToken)
    {
        return books.SetActiveAsync(institutionId, id, false, cancellationToken);
    }

    [HttpPatch("{id}/activate")]
    [Authorize(Policy = Policies.Staff)]
    public Task<BookResponse> Activate([FromRoute] long? institutionId, long id, CancellationToken cancellationToken)
    {
        return books.SetActiveAsync(institutionId, id, true, cancellationToken);
    }
}
