using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Api.Authorization;
using NetLMS.Application.Loans;

namespace NetLMS.Api.Controllers;

[ApiController]
[Route("api/institutions/{institutionId}")]
public sealed class IncidentsController(IncidentService incidents) : ControllerBase
{
    [HttpGet("incident-types")]
    [Authorize(Policy = Policies.Staff)]
    public Task<List<IncidentTypeResponse>> FindTypes(long institutionId, CancellationToken cancellationToken)
    {
        return incidents.FindTypesAsync(institutionId, cancellationToken);
    }

    [HttpPost("incident-types")]
    [Authorize(Policy = Policies.Librarian)]
    public async Task<ActionResult<IncidentTypeResponse>> CreateType(long institutionId, IncidentTypeRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await incidents.CreateTypeAsync(institutionId, request, cancellationToken));
    }

    [HttpPut("incident-types/{id}")]
    [Authorize(Policy = Policies.Librarian)]
    public Task<IncidentTypeResponse> EditType(long institutionId, long id, IncidentTypeRequest request, CancellationToken cancellationToken)
    {
        return incidents.EditTypeAsync(institutionId, id, request, cancellationToken);
    }

    [HttpGet("visitors/{visitorId}/incidents")]
    [Authorize(Policy = Policies.Staff)]
    public Task<List<IncidentResponse>> FindByVisitor(long institutionId, long visitorId, CancellationToken cancellationToken)
    {
        return incidents.FindByVisitorAsync(institutionId, visitorId, cancellationToken);
    }

    [HttpPost("visitors/{visitorId}/incidents")]
    [Authorize(Policy = Policies.Librarian)]
    public async Task<ActionResult<IncidentResponse>> Record(long institutionId, long visitorId, IncidentRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await incidents.RecordAsync(institutionId, visitorId, request, cancellationToken));
    }

    [HttpDelete("visitors/{visitorId}/incidents/{id}")]
    [Authorize(Policy = Policies.Librarian)]
    public async Task<IActionResult> Delete(long institutionId, long visitorId, long id, CancellationToken cancellationToken)
    {
        await incidents.DeleteAsync(institutionId, visitorId, id, cancellationToken);
        return NoContent();
    }
}
