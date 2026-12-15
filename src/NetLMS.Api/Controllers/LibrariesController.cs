using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Api.Authorization;
using NetLMS.Application.Inventory;

namespace NetLMS.Api.Controllers;

[ApiController]
[Route("api")]
public sealed class LibrariesController(LibraryService libraries) : ControllerBase
{
    [HttpGet("libraries")]
    [Authorize(Policy = Policies.Staff)]
    public Task<List<LibraryResponse>> FindAll(bool? active, long? institutionId, CancellationToken cancellationToken)
    {
        return libraries.FindAllAsync(active, institutionId, cancellationToken);
    }

    [HttpGet("libraries/{libraryId}")]
    [Authorize(Policy = Policies.Staff)]
    public Task<LibraryResponse> FindOne(long libraryId, CancellationToken cancellationToken)
    {
        return libraries.FindOneAsync(libraryId, cancellationToken);
    }

    [HttpPost("institutions/{institutionId}/libraries")]
    [Authorize(Policy = Policies.Admin)]
    public async Task<ActionResult<LibraryResponse>> Create(long institutionId, LibraryRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await libraries.CreateAsync(institutionId, request, cancellationToken));
    }

    [HttpPut("libraries/{libraryId}")]
    [Authorize(Policy = Policies.Admin)]
    public Task<LibraryResponse> Edit(long libraryId, LibraryRequest request, CancellationToken cancellationToken)
    {
        return libraries.EditAsync(libraryId, request, cancellationToken);
    }

    [HttpPatch("libraries/{libraryId}/deactivate")]
    [Authorize(Policy = Policies.Admin)]
    public Task<LibraryResponse> Deactivate(long libraryId, CancellationToken cancellationToken)
    {
        return libraries.SetActiveAsync(libraryId, false, cancellationToken);
    }

    [HttpPatch("libraries/{libraryId}/activate")]
    [Authorize(Policy = Policies.Admin)]
    public Task<LibraryResponse> Activate(long libraryId, CancellationToken cancellationToken)
    {
        return libraries.SetActiveAsync(libraryId, true, cancellationToken);
    }
}
