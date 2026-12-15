using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Accounts;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Domain.Accounts;
using NetLMS.Domain.Inventory;
using NetLMS.Domain.Loans;

namespace NetLMS.Application.Loans;

public sealed class IncidentService(IAppDbContext db, ICurrentAccount current)
{
    public async Task<List<IncidentTypeResponse>> FindTypesAsync(long institutionId, CancellationToken cancellationToken)
    {
        return await db.VisitorIncidentTypes
            .Where(type => type.InstitutionId == institutionId)
            .OrderBy(type => type.Name)
            .Select(type => type.ToResponse())
            .ToListAsync(cancellationToken);
    }

    public async Task<IncidentTypeResponse> CreateTypeAsync(long institutionId, IncidentTypeRequest request, CancellationToken cancellationToken)
    {
        VisitorIncidentType type = new() { InstitutionId = institutionId, Name = request.Name! };
        request.ApplyTo(type);
        await RequireTypeNameAvailableAsync(type, cancellationToken);
        db.VisitorIncidentTypes.Add(type);
        await db.SaveChangesAsync(cancellationToken);
        return type.ToResponse();
    }

    public async Task<IncidentTypeResponse> EditTypeAsync(long institutionId, long id, IncidentTypeRequest request, CancellationToken cancellationToken)
    {
        VisitorIncidentType type = await FindTypeAsync(institutionId, id, cancellationToken);
        request.ApplyTo(type);
        await RequireTypeNameAvailableAsync(type, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return type.ToResponse();
    }

    public async Task<List<IncidentResponse>> FindByVisitorAsync(long institutionId, long visitorId, CancellationToken cancellationToken)
    {
        await RequireVisitorAsync(institutionId, visitorId, cancellationToken);
        List<VisitorIncident> incidents = await db.VisitorIncidents
            .Include(incident => incident.Type)
            .Include(incident => incident.Library)
            .Include(incident => incident.RecordedBy)
            .Where(incident => incident.VisitorId == visitorId)
            .OrderByDescending(incident => incident.CreatedAt)
            .ThenByDescending(incident => incident.Id)
            .ToListAsync(cancellationToken);
        return [.. incidents.Select(incident => incident.ToResponse())];
    }

    public async Task<IncidentResponse> RecordAsync(long institutionId, long visitorId, IncidentRequest request, CancellationToken cancellationToken)
    {
        await RequireVisitorAsync(institutionId, visitorId, cancellationToken);
        VisitorIncidentType type = await FindTypeAsync(institutionId, request.TypeId!.Value, cancellationToken);
        if (!type.Active)
        {
            throw new ConflictException("This incident type is inactive");
        }
        LoanLine? line = request.LoanLineId is long lineId
            ? await db.LoanLines.Include(line => line.Loan.Library).FirstOrDefaultAsync(line => line.Id == lineId && line.Loan.LoanedToId == visitorId, cancellationToken)
                ?? throw new NotFoundException("Loan line not found for this visitor")
            : null;
        Library? library = line?.Loan.Library ?? (request.LibraryId is long libraryId
            ? await db.Libraries.FirstOrDefaultAsync(library => library.Id == libraryId && library.InstitutionId == institutionId, cancellationToken)
                ?? throw new NotFoundException("Library not found")
            : null);
        if (request.LibraryId is not null && library!.Id != request.LibraryId)
        {
            throw new BadRequestException("The loan line belongs to another library");
        }
        Account actor = await db.Accounts.FindAsync([current.Id], cancellationToken) ?? throw new NotFoundException("Account not found");

        VisitorIncident incident = new()
        {
            InstitutionId = institutionId,
            VisitorId = visitorId,
            Type = type,
            LoanLine = line,
            Library = library,
            RecordedBy = actor,
            Notes = request.Notes,
        };
        db.VisitorIncidents.Add(incident);
        await db.SaveChangesAsync(cancellationToken);
        return incident.ToResponse();
    }

    public async Task DeleteAsync(long institutionId, long visitorId, long id, CancellationToken cancellationToken)
    {
        VisitorIncident incident = await db.VisitorIncidents
            .FirstOrDefaultAsync(incident => incident.Id == id && incident.VisitorId == visitorId && incident.InstitutionId == institutionId, cancellationToken)
            ?? throw new NotFoundException("Incident not found");
        db.VisitorIncidents.Remove(incident);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<VisitorIncidentType> FindTypeAsync(long institutionId, long id, CancellationToken cancellationToken)
    {
        return await db.VisitorIncidentTypes.FirstOrDefaultAsync(type => type.Id == id && type.InstitutionId == institutionId, cancellationToken)
            ?? throw new NotFoundException("Incident type not found");
    }

    private async Task RequireVisitorAsync(long institutionId, long visitorId, CancellationToken cancellationToken)
    {
        if (!await db.Visitors.AnyAsync(visitor => visitor.Id == visitorId && visitor.InstitutionId == institutionId, cancellationToken))
        {
            throw new NotFoundException("Visitor not found");
        }
    }

    private async Task RequireTypeNameAvailableAsync(VisitorIncidentType type, CancellationToken cancellationToken)
    {
        bool taken = await db.VisitorIncidentTypes.AnyAsync(
            other => other.InstitutionId == type.InstitutionId && other.Name == type.Name && other.Id != type.Id,
            cancellationToken);
        if (taken)
        {
            throw new ConflictException("Incident type name already exists");
        }
    }
}
