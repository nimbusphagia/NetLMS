using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Api.Authorization;
using NetLMS.Application.Catalog;
using NetLMS.Application.Common.Paging;

namespace NetLMS.Api.Controllers;

// Without an institution in the path it is the shared catalog, which the service keeps to admins
[ApiController]
[Route("api/categories/{categoryId}/subcategories")]
[Route("api/institutions/{institutionId}/categories/{categoryId}/subcategories")]
public sealed class SubcategoriesController(SubcategoryService subcategories) : ControllerBase
{
    [HttpGet]
    public Task<PagedResponse<SubcategoryResponse>> FindAll(
        [FromRoute] long? institutionId, long categoryId, string? search, [FromQuery] PageRequest pageable, CancellationToken cancellationToken,
        CatalogScope scope = CatalogScope.All)
    {
        return subcategories.FindAllAsync(institutionId, categoryId, scope, search, pageable, cancellationToken);
    }

    [HttpPost]
    [Authorize(Policy = Policies.Staff)]
    public async Task<ActionResult<SubcategoryResponse>> Create(
        [FromRoute] long? institutionId, long categoryId, SubcategoryRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await subcategories.CreateAsync(institutionId, categoryId, request, cancellationToken));
    }

    [HttpPut("{id}")]
    [Authorize(Policy = Policies.Staff)]
    public Task<SubcategoryResponse> Edit([FromRoute] long? institutionId, long categoryId, long id, SubcategoryRequest request, CancellationToken cancellationToken)
    {
        return subcategories.EditAsync(institutionId, categoryId, id, request, cancellationToken);
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = Policies.Librarian)]
    public async Task<IActionResult> Delete([FromRoute] long? institutionId, long categoryId, long id, CancellationToken cancellationToken)
    {
        await subcategories.DeleteAsync(institutionId, categoryId, id, cancellationToken);
        return NoContent();
    }
}
