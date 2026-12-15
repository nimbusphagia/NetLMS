using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;

namespace NetLMS.Application.Loans;

// Loans count days in the time zone of the library's institution
internal static class LibraryTime
{
    public static async Task<TimeZoneInfo> ZoneOfLibraryAsync(this IAppDbContext db, long libraryId, CancellationToken cancellationToken)
    {
        string zone = await db.Libraries
            .Where(library => library.Id == libraryId)
            .Join(db.Institutions, library => library.InstitutionId, institution => institution.Id, (_, institution) => institution.TimeZone)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Library not found");
        return TimeZoneInfo.FindSystemTimeZoneById(zone);
    }

    public static DateOnly Today(DateTimeOffset now, TimeZoneInfo zone)
    {
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
    }

    public static DateTimeOffset StartOfDay(DateOnly day, TimeZoneInfo zone)
    {
        DateTime midnight = day.ToDateTime(TimeOnly.MinValue);
        // Where clocks jump forward at midnight, the day starts at the hour that exists
        if (zone.IsInvalidTime(midnight))
        {
            midnight = midnight.AddHours(1);
        }
        return TimeZoneInfo.ConvertTimeToUtc(midnight, zone);
    }
}
