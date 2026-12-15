using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Api.Authorization;
using NetLMS.Application.Catalog;
using NetLMS.Application.Common.Paging;

namespace NetLMS.Api.Controllers;

// Without an institution in the path it is the shared catalog, which the service keeps to admins
[ApiController]
[Route("api/categories")]
[Route("api/institutions/{institutionId}/categories")]
public sealed class CategoriesController(CategoryService categories) : ControllerBase
{
    [HttpGet]
    public Task<PagedResponse<CategoryResponse>> FindAll(
        [FromRoute] long? institutionId, string? search, [FromQuery] PageRequest pageable, CancellationToken cancellationToken,
        CatalogScope scope = CatalogScope.All)
    {
        return categories.FindAllAsync(institutionId, scope, search, pageable, cancellationToken);
    }

    [HttpPost]
    [Authorize(Policy = Policies.Staff)]
    public async Task<ActionResult<CategoryResponse>> Create([FromRoute] long? institutionId, CategoryRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await categories.CreateAsync(institutionId, request, cancellationToken));
    }

    [HttpPut("{id}")]
    [Authorize(Policy = Policies.Staff)]
    public Task<CategoryResponse> Edit([FromRoute] long? institutionId, long id, CategoryRequest request, CancellationToken cancellationToken)
    {
        return categories.EditAsync(institutionId, id, request, cancellationToken);
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = Policies.Librarian)]
    public async Task<IActionResult> Delete([FromRoute] long? institutionId, long id, CancellationToken cancellationToken)
    {
        await categories.DeleteAsync(institutionId, id, cancellationToken);
        return NoContent();
    }
}
