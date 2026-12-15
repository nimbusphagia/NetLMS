using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Loans;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class VisitorIncidentConfiguration : IEntityTypeConfiguration<VisitorIncident>
{
    public void Configure(EntityTypeBuilder<VisitorIncident> builder)
    {
        // Through the institution, so the visitor, the type and the library all belong to it
        builder.HasOne<Visitor>().WithMany()
            .HasForeignKey(incident => new { incident.InstitutionId, incident.VisitorId })
            .HasPrincipalKey(visitor => new { visitor.InstitutionId, visitor.Id });
        builder.HasOne(incident => incident.Type).WithMany()
            .HasForeignKey(incident => new { incident.InstitutionId, incident.TypeId })
            .HasPrincipalKey(type => new { type.InstitutionId, type.Id });
        builder.HasOne(incident => incident.Library).WithMany()
            .HasForeignKey(incident => new { incident.InstitutionId, incident.LibraryId })
            .HasPrincipalKey(library => new { library.InstitutionId, library.Id });
        builder.HasOne(incident => incident.LoanLine).WithMany().HasForeignKey(incident => incident.LoanLineId);
        builder.HasOne(incident => incident.RecordedBy).WithMany().HasForeignKey(incident => incident.RecordedById);
        builder.HasIndex(incident => new { incident.VisitorId, incident.CreatedAt });
    }
}
