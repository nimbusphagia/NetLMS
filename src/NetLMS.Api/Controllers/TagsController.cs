using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Api.Authorization;
using NetLMS.Application.Catalog;
using NetLMS.Application.Common.Paging;

namespace NetLMS.Api.Controllers;

// Without an institution in the path it is the shared catalog, which the service keeps to admins
[ApiController]
[Route("api/tags")]
[Route("api/institutions/{institutionId}/tags")]
public sealed class TagsController(TagService tags) : ControllerBase
{
    [HttpGet]
    public Task<PagedResponse<TagResponse>> FindAll(
        [FromRoute] long? institutionId, string? search, [FromQuery] PageRequest pageable, CancellationToken cancellationToken,
        CatalogScope scope = CatalogScope.All)
    {
        return tags.FindAllAsync(institutionId, scope, search, pageable, cancellationToken);
    }

    [HttpPost]
    [Authorize(Policy = Policies.Staff)]
    public async Task<ActionResult<TagResponse>> Create([FromRoute] long? institutionId, TagRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await tags.CreateAsync(institutionId, request, cancellationToken));
    }

    [HttpPut("{id}")]
    [Authorize(Policy = Policies.Staff)]
    public Task<TagResponse> Edit([FromRoute] long? institutionId, long id, TagRequest request, CancellationToken cancellationToken)
    {
        return tags.EditAsync(institutionId, id, request, cancellationToken);
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = Policies.Librarian)]
    public async Task<IActionResult> Delete([FromRoute] long? institutionId, long id, CancellationToken cancellationToken)
    {
        await tags.DeleteAsync(institutionId, id, cancellationToken);
        return NoContent();
    }
}
