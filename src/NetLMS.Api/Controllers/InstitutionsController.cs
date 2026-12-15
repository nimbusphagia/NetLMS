using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Api.Authorization;
using NetLMS.Application.Organizations;

namespace NetLMS.Api.Controllers;

[ApiController]
[Route("api/institutions")]
public sealed class InstitutionsController(InstitutionService institutions) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = Policies.Staff)]
    public Task<List<InstitutionResponse>> FindAll(bool? active, CancellationToken cancellationToken)
    {
        return institutions.FindAllAsync(active, cancellationToken);
    }

    [HttpGet("{institutionId}")]
    [Authorize(Policy = Policies.Staff)]
    public Task<InstitutionResponse> FindOne(long institutionId, CancellationToken cancellationToken)
    {
        return institutions.FindOneAsync(institutionId, cancellationToken);
    }

    [HttpPost]
    [Authorize(Policy = Policies.Admin)]
    public async Task<ActionResult<InstitutionResponse>> Create(InstitutionRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await institutions.CreateAsync(request, cancellationToken));
    }

    [HttpPut("{institutionId}")]
    [Authorize(Policy = Policies.Admin)]
    public Task<InstitutionResponse> Edit(long institutionId, InstitutionRequest request, CancellationToken cancellationToken)
    {
        return institutions.EditAsync(institutionId, request, cancellationToken);
    }

    [HttpPatch("{institutionId}/deactivate")]
    [Authorize(Policy = Policies.Admin)]
    public Task<InstitutionResponse> Deactivate(long institutionId, CancellationToken cancellationToken)
    {
        return institutions.SetActiveAsync(institutionId, false, cancellationToken);
    }

    [HttpPatch("{institutionId}/activate")]
    [Authorize(Policy = Policies.Admin)]
    public Task<InstitutionResponse> Activate(long institutionId, CancellationToken cancellationToken)
    {
        return institutions.SetActiveAsync(institutionId, true, cancellationToken);
    }
}
