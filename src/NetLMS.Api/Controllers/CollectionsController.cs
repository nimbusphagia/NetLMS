using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Api.Authorization;
using NetLMS.Application.Catalog;
using NetLMS.Application.Common.Paging;

namespace NetLMS.Api.Controllers;

// Without an institution in the path it is the shared catalog, which the service keeps to admins
[ApiController]
[Route("api/publishers/{publisherId}/collections")]
[Route("api/institutions/{institutionId}/publishers/{publisherId}/collections")]
public sealed class CollectionsController(CollectionService collections) : ControllerBase
{
    [HttpGet]
    public Task<PagedResponse<CollectionResponse>> FindAll(
        [FromRoute] long? institutionId, long publisherId, string? search, [FromQuery] PageRequest pageable, CancellationToken cancellationToken,
        CatalogScope scope = CatalogScope.All)
    {
        return collections.FindAllAsync(institutionId, publisherId, scope, search, pageable, cancellationToken);
    }

    [HttpPost]
    [Authorize(Policy = Policies.Staff)]
    public async Task<ActionResult<CollectionResponse>> Create(
        [FromRoute] long? institutionId, long publisherId, CollectionRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await collections.CreateAsync(institutionId, publisherId, request, cancellationToken));
    }

    [HttpPut("{id}")]
    [Authorize(Policy = Policies.Staff)]
    public Task<CollectionResponse> Edit([FromRoute] long? institutionId, long publisherId, long id, CollectionRequest request, CancellationToken cancellationToken)
    {
        return collections.EditAsync(institutionId, publisherId, id, request, cancellationToken);
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = Policies.Librarian)]
    public async Task<IActionResult> Delete([FromRoute] long? institutionId, long publisherId, long id, CancellationToken cancellationToken)
    {
        await collections.DeleteAsync(institutionId, publisherId, id, cancellationToken);
        return NoContent();
    }
}
