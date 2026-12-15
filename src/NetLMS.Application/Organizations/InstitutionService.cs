using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Accounts;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Loans;
using NetLMS.Domain.Organizations;

namespace NetLMS.Application.Organizations;

// The scope check on {institutionId} has already turned other organizations' ids into 404s
public sealed class InstitutionService(IAppDbContext db, ICurrentAccount current, ILoanApi loans)
{
    public async Task<List<InstitutionResponse>> FindAllAsync(bool? active, CancellationToken cancellationToken)
    {
        if (current.InstitutionId is long own)
        {
            return [await FindOneAsync(own, cancellationToken)];
        }
        long organizationId = current.OrganizationId;
        return await db.Institutions
            .Where(institution => institution.OrganizationId == organizationId)
            .Where(institution => active == null || institution.Active == active)
            .OrderBy(institution => institution.Name)
            .Select(institution => institution.ToResponse())
            .ToListAsync(cancellationToken);
    }

    public async Task<InstitutionResponse> FindOneAsync(long id, CancellationToken cancellationToken)
    {
        return (await FindAsync(id, cancellationToken)).ToResponse();
    }

    public async Task<InstitutionResponse> CreateAsync(InstitutionRequest request, CancellationToken cancellationToken)
    {
        Institution institution = new() { OrganizationId = current.OrganizationId, Name = request.Name!.Trim(), TimeZone = ValidZone(request.TimeZone!) };
        await RequireNameAvailableAsync(institution, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Institutions.Add(institution);
        await db.SaveChangesAsync(cancellationToken);
        await loans.CopyTemplatesAsync(institution.OrganizationId, institution.Id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return institution.ToResponse();
    }

    public async Task<InstitutionResponse> EditAsync(long id, InstitutionRequest request, CancellationToken cancellationToken)
    {
        Institution institution = await FindAsync(id, cancellationToken);
        institution.TimeZone = ValidZone(request.TimeZone!);
        institution.Name = request.Name!.Trim();
        await RequireNameAvailableAsync(institution, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return institution.ToResponse();
    }

    public async Task<InstitutionResponse> SetActiveAsync(long id, bool active, CancellationToken cancellationToken)
    {
        Institution institution = await FindAsync(id, cancellationToken);
        institution.Active = active;
        await db.SaveChangesAsync(cancellationToken);
        return institution.ToResponse();
    }

    private async Task<Institution> FindAsync(long id, CancellationToken cancellationToken)
    {
        return await db.Institutions.FindAsync([id], cancellationToken) ?? throw new NotFoundException("Institution not found");
    }

    private async Task RequireNameAvailableAsync(Institution institution, CancellationToken cancellationToken)
    {
        bool taken = await db.Institutions.AnyAsync(
            other => other.OrganizationId == institution.OrganizationId && other.Name == institution.Name && other.Id != institution.Id,
            cancellationToken);
        if (taken)
        {
            throw new ConflictException("Institution name already exists");
        }
    }

    // IANA ids only: on Linux .NET would also accept Windows names
    private static string ValidZone(string timeZone)
    {
        timeZone = timeZone.Trim();
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out TimeZoneInfo? zone) || !zone.HasIanaId)
        {
            throw new BadRequestException($"Unknown time zone: {timeZone}");
        }
        return timeZone;
    }
}
