using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Domain;
using NetLMS.Domain.Accounts;
using NetLMS.Domain.Organizations;

namespace NetLMS.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<Account, long>(options), IAppDbContext, IDataProtectionKeyContext
{
    public DbSet<Organization> Organizations => Set<Organization>();

    public DbSet<Institution> Institutions => Set<Institution>();

    public DbSet<Account> Accounts => Users;

    // The keys behind the session and CSRF cookies, so they outlive a restart
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // Case and accent insensitive, so searches and unique indexes need no lower() or unaccent
        modelBuilder.UseCollation("Latin1_General_100_CI_AI");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes().Where(type => type.ClrType.IsAssignableTo(typeof(Entity))))
        {
            modelBuilder.Entity(entityType.ClrType).Property(nameof(Entity.RowVersion)).IsRowVersion();
        }
        // Nothing is deleted in cascade; SQL Server would also reject the several cascade paths
        // that lead to an organization
        foreach (var foreignKey in modelBuilder.Model.GetEntityTypes().SelectMany(type => type.GetForeignKeys()))
        {
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(32);
    }
}
