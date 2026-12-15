using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Common.Paging;
using NetLMS.Domain.Loans;

namespace NetLMS.Application.Loans;

public sealed class VisitorService(IAppDbContext db, VisitorRuleService rules)
{
    private static readonly SortFields<Visitor> Sort = new SortFields<Visitor>()
        .Add("id", visitor => visitor.Id)
        .Add("name", visitor => visitor.Name);

    public async Task<PagedResponse<VisitorResponse>> FindAllAsync(
        long institutionId, VisitorFilter filter, PageRequest page, CancellationToken cancellationToken)
    {
        IQueryable<Visitor> query = WithRules(db.Visitors)
            .Where(visitor => visitor.InstitutionId == institutionId && visitor.Active == filter.Active)
            .Where(visitor => filter.RoleId == null || visitor.RoleId == filter.RoleId)
            .Where(visitor => filter.GradeId == null || visitor.GradeId == filter.GradeId);
        if (filter.Search is string search)
        {
            query = query.Where(visitor => visitor.Name.Contains(search));
        }
        PagedResponse<Visitor> visitors = await query.SortBy(page, Sort, "name", "id").ToPageAsync(page, cancellationToken);
        return visitors.Map(visitor => visitor.ToResponse());
    }

    public async Task<VisitorResponse> FindOneAsync(long institutionId, long id, CancellationToken cancellationToken)
    {
        return (await FindAsync(institutionId, id, cancellationToken)).ToResponse();
    }

    public async Task<VisitorResponse> CreateAsync(long institutionId, VisitorRequest request, CancellationToken cancellationToken)
    {
        Visitor visitor = new() { InstitutionId = institutionId, Name = request.Name! };
        await ApplyAsync(visitor, request, cancellationToken);
        db.Visitors.Add(visitor);
        await db.SaveChangesAsync(cancellationToken);
        return visitor.ToResponse();
    }

    public async Task<VisitorResponse> EditAsync(long institutionId, long id, VisitorRequest request, CancellationToken cancellationToken)
    {
        Visitor visitor = await FindAsync(institutionId, id, cancellationToken);
        await ApplyAsync(visitor, request, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return visitor.ToResponse();
    }

    public async Task<VisitorResponse> SetActiveAsync(long institutionId, long id, bool active, CancellationToken cancellationToken)
    {
        Visitor visitor = await FindAsync(institutionId, id, cancellationToken);
        visitor.Active = active;
        await RequireNameAvailableAsync(visitor, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return visitor.ToResponse();
    }

    private async Task ApplyAsync(Visitor visitor, VisitorRequest request, CancellationToken cancellationToken)
    {
        VisitorRole role = await rules.FindRoleAsync(visitor.InstitutionId, request.RoleId!.Value, cancellationToken);
        visitor.Grade = (role.RequiresGrade, request.GradeId) switch
        {
            (false, null) => null,
            (false, _) => throw new BadRequestException("Visitors with this role do not have a school grade"),
            (true, null) => throw new BadRequestException("Visitors with this role must have a school grade"),
            (true, long gradeId) => await rules.FindGradeAsync(visitor.InstitutionId, gradeId, cancellationToken),
        };
        visitor.Role = role;
        visitor.Name = request.Name!;
        await RequireNameAvailableAsync(visitor, cancellationToken);
    }

    private static IQueryable<Visitor> WithRules(IQueryable<Visitor> visitors)
    {
        return visitors.Include(visitor => visitor.Role).Include(visitor => visitor.Grade);
    }

    private async Task<Visitor> FindAsync(long institutionId, long id, CancellationToken cancellationToken)
    {
        return await WithRules(db.Visitors).FirstOrDefaultAsync(visitor => visitor.Id == id && visitor.InstitutionId == institutionId, cancellationToken)
            ?? throw new NotFoundException("Visitor not found");
    }

    // Only active visitors need a name their grade does not repeat
    private async Task RequireNameAvailableAsync(Visitor visitor, CancellationToken cancellationToken)
    {
        if (!visitor.Active)
        {
            return;
        }
        long? gradeId = visitor.Grade?.Id;
        bool taken = await db.Visitors.AnyAsync(
            other => other.InstitutionId == visitor.InstitutionId && other.GradeId == gradeId && other.Name == visitor.Name
                && other.Active && other.Id != visitor.Id,
            cancellationToken);
        if (taken)
        {
            throw new ConflictException(gradeId is null
                ? $"Another active visitor without a grade is already named \"{visitor.Name}\"; rename one of them"
                : $"Another active student in this grade is already named \"{visitor.Name}\"; rename one of them");
        }
    }
}
