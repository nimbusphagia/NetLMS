using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Api.Authorization;
using NetLMS.Application.Loans;

namespace NetLMS.Api.Controllers;

[ApiController]
[Route("api/institutions/{institutionId}")]
public sealed class VisitorRulesController(VisitorRuleService rules) : ControllerBase
{
    [HttpGet("visitor-roles")]
    [Authorize(Policy = Policies.Staff)]
    public Task<List<VisitorRoleResponse>> FindRoles(long institutionId, CancellationToken cancellationToken)
    {
        return rules.FindRolesAsync(institutionId, cancellationToken);
    }

    [HttpPost("visitor-roles")]
    [Authorize(Policy = Policies.Librarian)]
    public async Task<ActionResult<VisitorRoleResponse>> CreateRole(long institutionId, VisitorRoleRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await rules.CreateRoleAsync(institutionId, request, cancellationToken));
    }

    [HttpPut("visitor-roles/{id}")]
    [Authorize(Policy = Policies.Librarian)]
    public Task<VisitorRoleResponse> EditRole(long institutionId, long id, VisitorRoleRequest request, CancellationToken cancellationToken)
    {
        return rules.EditRoleAsync(institutionId, id, request, cancellationToken);
    }

    [HttpDelete("visitor-roles/{id}")]
    [Authorize(Policy = Policies.Librarian)]
    public async Task<IActionResult> DeleteRole(long institutionId, long id, CancellationToken cancellationToken)
    {
        await rules.DeleteRoleAsync(institutionId, id, cancellationToken);
        return NoContent();
    }

    [HttpGet("school-grades")]
    [Authorize(Policy = Policies.Staff)]
    public Task<List<SchoolGradeResponse>> FindGrades(long institutionId, CancellationToken cancellationToken)
    {
        return rules.FindGradesAsync(institutionId, cancellationToken);
    }

    [HttpPost("school-grades")]
    [Authorize(Policy = Policies.Librarian)]
    public async Task<ActionResult<SchoolGradeResponse>> CreateGrade(long institutionId, SchoolGradeRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await rules.CreateGradeAsync(institutionId, request, cancellationToken));
    }

    [HttpDelete("school-grades/{id}")]
    [Authorize(Policy = Policies.Librarian)]
    public async Task<IActionResult> DeleteGrade(long institutionId, long id, CancellationToken cancellationToken)
    {
        await rules.DeleteGradeAsync(institutionId, id, cancellationToken);
        return NoContent();
    }
}
