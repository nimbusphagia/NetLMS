using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Api.Authorization;
using NetLMS.Application.Common.Paging;
using NetLMS.Application.Inventory;

namespace NetLMS.Api.Controllers;

[ApiController]
[Route("api/libraries/{libraryId}/shelves")]
[Authorize(Policy = Policies.Staff)]
public sealed class ShelvesController(ShelfService shelves) : ControllerBase
{
    [HttpGet]
    public Task<List<ShelfResponse>> FindAll(long libraryId, CancellationToken cancellationToken)
    {
        return shelves.FindAllAsync(libraryId, cancellationToken);
    }

    [HttpGet("{shelfId}")]
    public Task<ShelfResponse> FindOne(long libraryId, long shelfId, CancellationToken cancellationToken)
    {
        return shelves.FindOneAsync(libraryId, shelfId, cancellationToken);
    }

    [HttpGet("{shelfId}/copies")]
    public Task<PagedResponse<CopyResponse>> FindCopies(
        long libraryId, long shelfId, [FromQuery] ShelfCopyFilter filter, [FromQuery] PageRequest pageable, CancellationToken cancellationToken)
    {
        return shelves.FindCopiesAsync(libraryId, shelfId, filter, pageable, cancellationToken);
    }

    [HttpPost]
    [Authorize(Policy = Policies.Librarian)]
    public async Task<ActionResult<ShelfResponse>> Create(long libraryId, ShelfRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await shelves.CreateAsync(libraryId, request, cancellationToken));
    }

    [HttpPut("{shelfId}")]
    [Authorize(Policy = Policies.Librarian)]
    public Task<ShelfResponse> Edit(long libraryId, long shelfId, ShelfRequest request, CancellationToken cancellationToken)
    {
        return shelves.EditAsync(libraryId, shelfId, request, cancellationToken);
    }

    [HttpPatch("{shelfId}/default")]
    [Authorize(Policy = Policies.Librarian)]
    public Task<ShelfResponse> MakeDefault(long libraryId, long shelfId, CancellationToken cancellationToken)
    {
        return shelves.MakeDefaultAsync(libraryId, shelfId, cancellationToken);
    }

    [HttpDelete("{shelfId}")]
    [Authorize(Policy = Policies.Librarian)]
    public async Task<IActionResult> Delete(long libraryId, long shelfId, CancellationToken cancellationToken)
    {
        await shelves.DeleteAsync(libraryId, shelfId, cancellationToken);
        return NoContent();
    }
}
