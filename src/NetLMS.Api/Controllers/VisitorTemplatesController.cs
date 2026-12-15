using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Api.Authorization;
using NetLMS.Application.Loans;

namespace NetLMS.Api.Controllers;

// The organization's visitor roles and school grades, copied into each institution when it is created
[ApiController]
[Route("api/templates")]
public sealed class VisitorTemplatesController(VisitorRuleService rules) : ControllerBase
{
    [HttpGet("visitor-roles")]
    [Authorize(Policy = Policies.Admin)]
    public Task<List<VisitorRoleResponse>> FindRoles(CancellationToken cancellationToken)
    {
        return rules.FindRolesAsync(null, cancellationToken);
    }

    [HttpPost("visitor-roles")]
    [Authorize(Policy = Policies.Admin)]
    public async Task<ActionResult<VisitorRoleResponse>> CreateRole(VisitorRoleRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await rules.CreateRoleAsync(null, request, cancellationToken));
    }

    [HttpPut("visitor-roles/{id}")]
    [Authorize(Policy = Policies.Admin)]
    public Task<VisitorRoleResponse> EditRole(long id, VisitorRoleRequest request, CancellationToken cancellationToken)
    {
        return rules.EditRoleAsync(null, id, request, cancellationToken);
    }

    [HttpDelete("visitor-roles/{id}")]
    [Authorize(Policy = Policies.Admin)]
    public async Task<IActionResult> DeleteRole(long id, CancellationToken cancellationToken)
    {
        await rules.DeleteRoleAsync(null, id, cancellationToken);
        return NoContent();
    }

    [HttpGet("school-grades")]
    [Authorize(Policy = Policies.Admin)]
    public Task<List<SchoolGradeResponse>> FindGrades(CancellationToken cancellationToken)
    {
        return rules.FindGradesAsync(null, cancellationToken);
    }

    [HttpPost("school-grades")]
    [Authorize(Policy = Policies.Admin)]
    public async Task<ActionResult<SchoolGradeResponse>> CreateGrade(SchoolGradeRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await rules.CreateGradeAsync(null, request, cancellationToken));
    }

    [HttpDelete("school-grades/{id}")]
    [Authorize(Policy = Policies.Admin)]
    public async Task<IActionResult> DeleteGrade(long id, CancellationToken cancellationToken)
    {
        await rules.DeleteGradeAsync(null, id, cancellationToken);
        return NoContent();
    }
}
