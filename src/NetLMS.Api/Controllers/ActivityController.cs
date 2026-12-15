using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Api.Authorization;
using NetLMS.Application.Loans;

namespace NetLMS.Api.Controllers;

// Loans, returns and stock movements by day, for a calendar heatmap
[ApiController]
[Route("api/libraries/{libraryId}/activity")]
[Authorize(Policy = Policies.Staff)]
public sealed class ActivityController(ActivityService activity) : ControllerBase
{
    [HttpGet]
    public Task<List<ActivityDayResponse>> FindByDay(long libraryId, DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        return activity.FindByDayAsync(libraryId, from, to, cancellationToken);
    }
}
