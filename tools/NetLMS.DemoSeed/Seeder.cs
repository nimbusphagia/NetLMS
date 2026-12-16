using Microsoft.Extensions.DependencyInjection;
using NetLMS.Application.Accounts;
using NetLMS.Application.Common;
using NetLMS.Domain.Accounts;

namespace NetLMS.DemoSeed;

// The services read the time and the signed-in account from these two, so the seed can act as any
// account at any moment of the school year
internal sealed class SeedClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow()
    {
        return Now;
    }
}

internal sealed class SeedAccount : ICurrentAccount
{
    private Account _account = null!;

    public long Id => _account.Id;

    public long OrganizationId => _account.OrganizationId;

    public long? InstitutionId => _account.InstitutionId;

    public AccountRole Role => _account.Role;

    public void Become(Account account)
    {
        _account = account;
    }
}

// Replays the school year in order: each event runs at its moment through the app's services, in a
// scope of its own as a request would, so the data is what the app itself makes
internal sealed class Seeder(IServiceProvider services, SeedClock clock, SeedAccount current)
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById(DemoData.TimeZone);

    private readonly PriorityQueue<Func<Task>, (DateTimeOffset At, long Order)> _events = new();
    private long _order;
    private DateTimeOffset _running = DateTimeOffset.MinValue;

    public DateTimeOffset Now { get; } = clock.Now;

    public DateTimeOffset Current => _running;

    public Random Random { get; } = new(42);

    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(Now, Zone).DateTime);

    // Never before the event running, so nothing is scheduled into the past
    public void At(DateTimeOffset at, Func<Task> action)
    {
        _events.Enqueue(action, (at < _running ? _running : at, _order++));
    }

    public async Task RunAsync()
    {
        while (_events.TryDequeue(out Func<Task>? action, out var when))
        {
            _running = when.At;
            clock.Now = when.At;
            await action();
        }
        clock.Now = Now;
    }

    public async Task<T> As<TService, T>(Account actor, Func<TService, CancellationToken, Task<T>> call) where TService : notnull
    {
        current.Become(actor);
        await using AsyncServiceScope scope = services.CreateAsyncScope();
        return await call(scope.ServiceProvider.GetRequiredService<TService>(), CancellationToken.None);
    }

    public async Task As<TService>(Account actor, Func<TService, CancellationToken, Task> call) where TService : notnull
    {
        current.Become(actor);
        await using AsyncServiceScope scope = services.CreateAsyncScope();
        await call(scope.ServiceProvider.GetRequiredService<TService>(), CancellationToken.None);
    }

    public async Task<T> Read<T>(Func<IAppDbContext, CancellationToken, Task<T>> query)
    {
        await using AsyncServiceScope scope = services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<IAppDbContext>(), CancellationToken.None);
    }

    // A weekday days ago, moved to the Friday before when it falls on a weekend
    public DateOnly SchoolDay(int daysAgo)
    {
        DateOnly day = Today.AddDays(-daysAgo);
        return day.AddDays(day.DayOfWeek switch { DayOfWeek.Saturday => -1, DayOfWeek.Sunday => -2, _ => 0 });
    }

    // At a school hour between 8:00 and 15:00
    public DateTimeOffset SchoolHour(DateOnly day)
    {
        return TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(new TimeOnly(8, 0)), Zone) + TimeSpan.FromMinutes(Random.Next(420));
    }

    // Never later than now
    public DateTimeOffset SchoolTime(DateOnly day)
    {
        DateTimeOffset at = SchoolHour(day);
        return at < Now ? at : Now;
    }

    public DateTimeOffset SchoolTime(int daysAgo)
    {
        return SchoolTime(SchoolDay(daysAgo));
    }

    public DateOnly DayOf(DateTimeOffset at)
    {
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, Zone).DateTime);
    }

    public T Pick<T>(IReadOnlyList<T> items)
    {
        return items[Random.Next(items.Count)];
    }
}
