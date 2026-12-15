using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Api.Authorization;
using NetLMS.Application.Catalog;
using NetLMS.Application.Common.Paging;

namespace NetLMS.Api.Controllers;

// Without an institution in the path it is the shared catalog, which the service keeps to admins
[ApiController]
[Route("api/publishers")]
[Route("api/institutions/{institutionId}/publishers")]
public sealed class PublishersController(PublisherService publishers) : ControllerBase
{
    [HttpGet]
    public Task<PagedResponse<PublisherResponse>> FindAll(
        [FromRoute] long? institutionId, string? search, [FromQuery] PageRequest pageable, CancellationToken cancellationToken,
        CatalogScope scope = CatalogScope.All)
    {
        return publishers.FindAllAsync(institutionId, scope, search, pageable, cancellationToken);
    }

    [HttpPost]
    [Authorize(Policy = Policies.Staff)]
    public async Task<ActionResult<PublisherResponse>> Create([FromRoute] long? institutionId, PublisherRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await publishers.CreateAsync(institutionId, request, cancellationToken));
    }

    [HttpPut("{id}")]
    [Authorize(Policy = Policies.Staff)]
    public Task<PublisherResponse> Edit([FromRoute] long? institutionId, long id, PublisherRequest request, CancellationToken cancellationToken)
    {
        return publishers.EditAsync(institutionId, id, request, cancellationToken);
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = Policies.Librarian)]
    public async Task<IActionResult> Delete([FromRoute] long? institutionId, long id, CancellationToken cancellationToken)
    {
        await publishers.DeleteAsync(institutionId, id, cancellationToken);
        return NoContent();
    }
}
