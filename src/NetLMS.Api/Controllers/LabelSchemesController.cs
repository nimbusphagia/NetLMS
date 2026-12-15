using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Api.Authorization;
using NetLMS.Application.Inventory;

namespace NetLMS.Api.Controllers;

[ApiController]
[Route("api/label-schemes")]
[Authorize(Policy = Policies.Admin)]
public sealed class LabelSchemesController(LabelSchemeService schemes) : ControllerBase
{
    [HttpGet]
    public Task<List<LabelSchemeResponse>> FindAll(CancellationToken cancellationToken)
    {
        return schemes.FindAllAsync(cancellationToken);
    }

    [HttpGet("{id}")]
    public Task<LabelSchemeResponse> FindOne(long id, CancellationToken cancellationToken)
    {
        return schemes.FindOneAsync(id, cancellationToken);
    }

    [HttpPost]
    public async Task<ActionResult<LabelSchemeResponse>> Create(LabelSchemeRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await schemes.CreateAsync(request, cancellationToken));
    }

    // A dry run counts the patterns that would change, the stuck labels left outdated and the
    // patterns that could not follow, and saves nothing
    [HttpPut("{id}")]
    public async Task<IActionResult> Edit(long id, LabelSchemeRequest request, CancellationToken cancellationToken, bool dryRun = false)
    {
        return dryRun ? Ok(await schemes.PreviewAsync(id, request, cancellationToken)) : Ok(await schemes.EditAsync(id, request, cancellationToken));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        await schemes.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
