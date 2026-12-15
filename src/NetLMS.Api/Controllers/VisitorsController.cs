using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Api.Authorization;
using NetLMS.Application.Common.Paging;
using NetLMS.Application.Loans;

namespace NetLMS.Api.Controllers;

[ApiController]
[Route("api/institutions/{institutionId}/visitors")]
[Authorize(Policy = Policies.Staff)]
public sealed class VisitorsController(VisitorService visitors) : ControllerBase
{
    [HttpGet]
    public Task<PagedResponse<VisitorResponse>> FindAll(
        long institutionId, [FromQuery] VisitorFilter filter, long? loansLibraryId, [FromQuery] PageRequest pageable, CancellationToken cancellationToken)
    {
        return visitors.FindAllAsync(institutionId, filter, loansLibraryId, pageable, cancellationToken);
    }

    [HttpGet("summary")]
    public Task<VisitorCountResponse> Summarize(long institutionId, [FromQuery] VisitorFilter filter, CancellationToken cancellationToken)
    {
        return visitors.SummarizeAsync(institutionId, filter, cancellationToken);
    }

    [HttpGet("{id}")]
    public Task<VisitorDetailResponse> FindOne(long institutionId, long id, CancellationToken cancellationToken)
    {
        return visitors.FindOneAsync(institutionId, id, cancellationToken);
    }

    [HttpPost]
    public async Task<ActionResult<VisitorResponse>> Create(long institutionId, VisitorRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await visitors.CreateAsync(institutionId, request, cancellationToken));
    }

    [HttpPut("{id}")]
    public Task<VisitorResponse> Edit(long institutionId, long id, VisitorRequest request, CancellationToken cancellationToken)
    {
        return visitors.EditAsync(institutionId, id, request, cancellationToken);
    }

    [HttpPatch("{id}/deactivate")]
    public Task<VisitorResponse> Deactivate(long institutionId, long id, CancellationToken cancellationToken)
    {
        return visitors.SetActiveAsync(institutionId, id, false, cancellationToken);
    }

    [HttpPatch("{id}/activate")]
    public Task<VisitorResponse> Activate(long institutionId, long id, CancellationToken cancellationToken)
    {
        return visitors.SetActiveAsync(institutionId, id, true, cancellationToken);
    }
}
