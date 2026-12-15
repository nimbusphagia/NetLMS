using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Api.Authorization;
using NetLMS.Application.Catalog;
using NetLMS.Application.Common.Paging;

namespace NetLMS.Api.Controllers;

// Without an institution in the path it is the shared catalog, which the service keeps to admins
[ApiController]
[Route("api/authors/{authorId}/series")]
[Route("api/institutions/{institutionId}/authors/{authorId}/series")]
public sealed class SeriesController(SeriesService series) : ControllerBase
{
    [HttpGet]
    public Task<PagedResponse<SeriesResponse>> FindAll(
        [FromRoute] long? institutionId, long authorId, string? search, [FromQuery] PageRequest pageable, CancellationToken cancellationToken,
        CatalogScope scope = CatalogScope.All)
    {
        return series.FindAllAsync(institutionId, authorId, scope, search, pageable, cancellationToken);
    }

    [HttpPost]
    [Authorize(Policy = Policies.Staff)]
    public async Task<ActionResult<SeriesResponse>> Create(
        [FromRoute] long? institutionId, long authorId, SeriesRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await series.CreateAsync(institutionId, authorId, request, cancellationToken));
    }

    [HttpPut("{id}")]
    [Authorize(Policy = Policies.Staff)]
    public Task<SeriesResponse> Edit([FromRoute] long? institutionId, long authorId, long id, SeriesRequest request, CancellationToken cancellationToken)
    {
        return series.EditAsync(institutionId, authorId, id, request, cancellationToken);
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = Policies.Librarian)]
    public async Task<IActionResult> Delete([FromRoute] long? institutionId, long authorId, long id, CancellationToken cancellationToken)
    {
        await series.DeleteAsync(institutionId, authorId, id, cancellationToken);
        return NoContent();
    }
}
