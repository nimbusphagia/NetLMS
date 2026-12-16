using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NetLMS.Application;
using NetLMS.Application.Accounts;
using NetLMS.DemoSeed;
using NetLMS.Domain.Accounts;
using NetLMS.Infrastructure;
using NetLMS.Infrastructure.Persistence;

// Loads the public demo's data into ConnectionStrings:Default, migrating it first. A second run
// does nothing; with --reset it first empties the database, as the nightly reset does.
HostApplicationBuilder builder = Host.CreateApplicationBuilder();
builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
SeedClock clock = new(TimeProvider.System.GetUtcNow());
builder.Services.AddSingleton(clock);
builder.Services.AddSingleton<TimeProvider>(clock);
builder.Services.AddSingleton<SeedAccount>();
builder.Services.AddSingleton<ICurrentAccount>(provider => provider.GetRequiredService<SeedAccount>());
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.Configure<OwnerOptions>(builder.Configuration.GetSection(OwnerOptions.Section));
using IHost host = builder.Build();

ILogger logger = host.Services.GetRequiredService<ILogger<Program>>();
await using (AsyncServiceScope scope = host.Services.CreateAsyncScope())
{
    AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    if (args.Contains("--reset"))
    {
        await DemoDatabase.WipeAsync(db, CancellationToken.None);
        logger.LogInformation("Database emptied");
    }
    await scope.ServiceProvider.GetRequiredService<OwnerInitializer>().RunAsync(CancellationToken.None);
    if (await db.Institutions.AnyAsync(institution => institution.Name == DemoData.Institution))
    {
        logger.LogInformation("Already seeded");
        return;
    }
}

Account owner = await Read(db => db.Accounts.AsNoTracking().OrderBy(account => account.Id).FirstAsync(account => account.Role == AccountRole.Owner));
Seeder seeder = new(host.Services, clock, host.Services.GetRequiredService<SeedAccount>());
await new DemoSeed(seeder, owner).RunAsync();
logger.LogInformation(
    "Seeded {Books} books, {Copies} copies, {Labels} labels, {Visitors} visitors and {Loans} loans",
    await Read(db => db.Books.CountAsync()),
    await Read(db => db.Copies.CountAsync()),
    await Read(db => db.BookLabels.CountAsync()),
    await Read(db => db.Visitors.CountAsync()),
    await Read(db => db.Loans.CountAsync()));

async Task<T> Read<T>(Func<AppDbContext, Task<T>> query)
{
    await using AsyncServiceScope scope = host.Services.CreateAsyncScope();
    return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
}
