using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Api.Authorization;
using NetLMS.Application.Common.Paging;
using NetLMS.Application.Loans;

namespace NetLMS.Api.Controllers;

[ApiController]
[Route("api/libraries/{libraryId}/loans")]
[Authorize(Policy = Policies.Staff)]
public sealed class LoansController(LoanService loans) : ControllerBase
{
    [HttpGet]
    public Task<PagedResponse<LoanSummaryResponse>> FindAll(
        long libraryId, [FromQuery] LoanFilter filter, [FromQuery] PageRequest pageable, CancellationToken cancellationToken)
    {
        return loans.FindAllAsync(libraryId, filter, pageable, cancellationToken);
    }

    [HttpGet("summary")]
    public Task<LoanCountResponse> Summarize(long libraryId, CancellationToken cancellationToken)
    {
        return loans.SummarizeAsync(libraryId, cancellationToken);
    }

    [HttpGet("{loanId}")]
    public Task<LoanDetailResponse> FindOne(long libraryId, long loanId, CancellationToken cancellationToken)
    {
        return loans.FindOneAsync(libraryId, loanId, cancellationToken);
    }

    [HttpPost]
    public async Task<ActionResult<LoanResponse>> Create(long libraryId, LoanRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await loans.CreateAsync(libraryId, request, cancellationToken));
    }

    [HttpPost("{loanId}/resolutions")]
    public Task<LoanDetailResponse> Resolve(long libraryId, long loanId, LoanResolutionRequest request, CancellationToken cancellationToken)
    {
        return loans.ResolveAsync(libraryId, loanId, request, cancellationToken);
    }
}
