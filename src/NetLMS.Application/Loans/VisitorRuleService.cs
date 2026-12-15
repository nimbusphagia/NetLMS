using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Accounts;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Domain.Loans;

namespace NetLMS.Application.Loans;

// Visitor roles and school grades of an institution, or the organization's templates when the
// institution is null
public sealed class VisitorRuleService(IAppDbContext db, ICurrentAccount current)
{
    public async Task<List<VisitorRoleResponse>> FindRolesAsync(long? institutionId, CancellationToken cancellationToken)
    {
        return await Roles(institutionId).OrderBy(role => role.Id).Select(role => role.ToResponse()).ToListAsync(cancellationToken);
    }

    public async Task<VisitorRoleResponse> CreateRoleAsync(long? institutionId, VisitorRoleRequest request, CancellationToken cancellationToken)
    {
        VisitorRole role = new() { OrganizationId = current.OrganizationId, InstitutionId = institutionId, Name = request.Name! };
        request.ApplyTo(role);
        await RequireRoleNameAvailableAsync(role, cancellationToken);
        db.VisitorRoles.Add(role);
        await db.SaveChangesAsync(cancellationToken);
        return role.ToResponse();
    }

    public async Task<VisitorRoleResponse> EditRoleAsync(long? institutionId, long id, VisitorRoleRequest request, CancellationToken cancellationToken)
    {
        VisitorRole role = await FindRoleAsync(institutionId, id, cancellationToken);
        if (role.RequiresGrade != request.RequiresGrade && await db.Visitors.AnyAsync(visitor => visitor.RoleId == id, cancellationToken))
        {
            throw new ConflictException("Visitors already have this role; create a new role to change whether it needs a grade");
        }
        request.ApplyTo(role);
        await RequireRoleNameAvailableAsync(role, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return role.ToResponse();
    }

    public async Task DeleteRoleAsync(long? institutionId, long id, CancellationToken cancellationToken)
    {
        VisitorRole role = await FindRoleAsync(institutionId, id, cancellationToken);
        if (await db.Visitors.AnyAsync(visitor => visitor.RoleId == id, cancellationToken))
        {
            throw new ConflictException("Visitors have this role, so it cannot be deleted");
        }
        db.VisitorRoles.Remove(role);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<SchoolGradeResponse>> FindGradesAsync(long? institutionId, CancellationToken cancellationToken)
    {
        return await Grades(institutionId)
            .OrderBy(grade => grade.Level)
            .ThenBy(grade => grade.Grade)
            .Select(grade => grade.ToResponse())
            .ToListAsync(cancellationToken);
    }

    public async Task<SchoolGradeResponse> CreateGradeAsync(long? institutionId, SchoolGradeRequest request, CancellationToken cancellationToken)
    {
        GradeLevel level = request.Level!.Value;
        if (request.Grade > level.LastGrade)
        {
            throw new BadRequestException($"{level.ToString().ToUpperInvariant()} grades go from 1 to {level.LastGrade}");
        }
        if (await Grades(institutionId).AnyAsync(grade => grade.Level == level && grade.Grade == request.Grade, cancellationToken))
        {
            throw new ConflictException("School grade already exists");
        }
        SchoolGrade grade = new() { OrganizationId = current.OrganizationId, InstitutionId = institutionId, Level = level, Grade = request.Grade!.Value };
        db.SchoolGrades.Add(grade);
        await db.SaveChangesAsync(cancellationToken);
        return grade.ToResponse();
    }

    public async Task DeleteGradeAsync(long? institutionId, long id, CancellationToken cancellationToken)
    {
        SchoolGrade grade = await FindGradeAsync(institutionId, id, cancellationToken);
        if (await db.Visitors.AnyAsync(visitor => visitor.GradeId == id, cancellationToken))
        {
            throw new ConflictException("Visitors are in this grade, so it cannot be deleted");
        }
        db.SchoolGrades.Remove(grade);
        await db.SaveChangesAsync(cancellationToken);
    }

    internal async Task<VisitorRole> FindRoleAsync(long? institutionId, long id, CancellationToken cancellationToken)
    {
        return await Roles(institutionId).FirstOrDefaultAsync(role => role.Id == id, cancellationToken)
            ?? throw new NotFoundException("Visitor role not found");
    }

    internal async Task<SchoolGrade> FindGradeAsync(long? institutionId, long id, CancellationToken cancellationToken)
    {
        return await Grades(institutionId).FirstOrDefaultAsync(grade => grade.Id == id, cancellationToken)
            ?? throw new NotFoundException("School grade not found");
    }

    private IQueryable<VisitorRole> Roles(long? institutionId)
    {
        long organizationId = current.OrganizationId;
        return db.VisitorRoles.Where(role => role.OrganizationId == organizationId && role.InstitutionId == institutionId);
    }

    private IQueryable<SchoolGrade> Grades(long? institutionId)
    {
        long organizationId = current.OrganizationId;
        return db.SchoolGrades.Where(grade => grade.OrganizationId == organizationId && grade.InstitutionId == institutionId);
    }

    private async Task RequireRoleNameAvailableAsync(VisitorRole role, CancellationToken cancellationToken)
    {
        if (await Roles(role.InstitutionId).AnyAsync(other => other.Name == role.Name && other.Id != role.Id, cancellationToken))
        {
            throw new ConflictException("Visitor role name already exists");
        }
    }
}
