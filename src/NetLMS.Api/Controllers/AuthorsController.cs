using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Api.Authorization;
using NetLMS.Application.Catalog;
using NetLMS.Application.Common.Paging;

namespace NetLMS.Api.Controllers;

// Without an institution in the path it is the shared catalog, which the service keeps to admins
[ApiController]
[Route("api/authors")]
[Route("api/institutions/{institutionId}/authors")]
public sealed class AuthorsController(AuthorService authors) : ControllerBase
{
    [HttpGet]
    public Task<PagedResponse<AuthorResponse>> FindAll(
        [FromRoute] long? institutionId, string? search, [FromQuery] PageRequest pageable, CancellationToken cancellationToken,
        CatalogScope scope = CatalogScope.All)
    {
        return authors.FindAllAsync(institutionId, scope, search, pageable, cancellationToken);
    }

    [HttpPost]
    [Authorize(Policy = Policies.Staff)]
    public async Task<ActionResult<AuthorResponse>> Create([FromRoute] long? institutionId, AuthorRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await authors.CreateAsync(institutionId, request, cancellationToken));
    }

    [HttpPut("{id}")]
    [Authorize(Policy = Policies.Staff)]
    public Task<AuthorResponse> Edit([FromRoute] long? institutionId, long id, AuthorRequest request, CancellationToken cancellationToken)
    {
        return authors.EditAsync(institutionId, id, request, cancellationToken);
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = Policies.Librarian)]
    public async Task<IActionResult> Delete([FromRoute] long? institutionId, long id, CancellationToken cancellationToken)
    {
        await authors.DeleteAsync(institutionId, id, cancellationToken);
        return NoContent();
    }
}
