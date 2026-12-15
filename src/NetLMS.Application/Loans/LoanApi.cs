using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Domain.Loans;

namespace NetLMS.Application.Loans;

internal sealed class LoanApi(IAppDbContext db) : ILoanApi
{
    public async Task CreateTemplatesAsync(long organizationId, CancellationToken cancellationToken)
    {
        db.VisitorRoles.AddRange(
            new() { OrganizationId = organizationId, Name = "Student", RequiresGrade = true, MaxDays = 7, MaxActiveLoans = 5, OverdueBlockThreshold = 1 },
            new() { OrganizationId = organizationId, Name = "Teacher", MaxDays = 10, MaxActiveLoans = 5, OverdueBlockThreshold = 1 });
        db.SchoolGrades.AddRange(Enum.GetValues<GradeLevel>().SelectMany(level =>
            Enumerable.Range(1, level.LastGrade).Select(grade => new SchoolGrade { OrganizationId = organizationId, Level = level, Grade = grade })));
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task CopyTemplatesAsync(long organizationId, long institutionId, CancellationToken cancellationToken)
    {
        List<VisitorRole> roles = await db.VisitorRoles
            .Where(role => role.OrganizationId == organizationId && role.InstitutionId == null)
            .OrderBy(role => role.Id)
            .ToListAsync(cancellationToken);
        db.VisitorRoles.AddRange(roles.Select(role => role.CopyTo(institutionId)));
        db.SchoolGrades.AddRange(await db.SchoolGrades
            .Where(grade => grade.OrganizationId == organizationId && grade.InstitutionId == null)
            .Select(grade => new SchoolGrade { OrganizationId = organizationId, InstitutionId = institutionId, Level = grade.Level, Grade = grade.Grade })
            .ToListAsync(cancellationToken));
        await db.SaveChangesAsync(cancellationToken);
    }
}
