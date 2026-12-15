using Microsoft.AspNetCore.Mvc;
using NetLMS.Application.Catalog;
using NetLMS.Application.Common.Paging;

namespace NetLMS.Api.Controllers;

// Global reference data, read-only for every organization
[ApiController]
[Route("api/dewey-tags")]
public sealed class DeweyTagsController(DeweyTagService deweyTags) : ControllerBase
{
    [HttpGet]
    public Task<PagedResponse<DeweyTagResponse>> FindAll(string? search, [FromQuery] PageRequest pageable, CancellationToken cancellationToken)
    {
        return deweyTags.FindAllAsync(search, pageable, cancellationToken);
    }

    [HttpGet("{id}")]
    public Task<DeweyTagResponse> FindOne(long id, CancellationToken cancellationToken)
    {
        return deweyTags.FindOneAsync(id, cancellationToken);
    }
}
