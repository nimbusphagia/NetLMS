using FluentValidation;
using NetLMS.Application.Common;
using NetLMS.Domain.Inventory;
using NetLMS.Domain.Loans;

namespace NetLMS.Application.Loans;

public sealed record IncidentTypeRequest(string? Name, int? Weight, bool Serious, bool? Active)
{
    public string? Name { get; } = Name?.Trim();

    public bool? Active { get; } = Active ?? true;

    public void ApplyTo(VisitorIncidentType type)
    {
        type.Name = Name!;
        type.Weight = Weight!.Value;
        type.Serious = Serious;
        type.Active = Active!.Value;
    }
}

public sealed record IncidentTypeResponse(long Id, string Name, int Weight, bool Serious, bool Active);

// The library is the loan's when there is one; without either, the incident counts for the whole institution
public sealed record IncidentRequest(long? TypeId, long? LoanLineId, long? LibraryId, string? Notes)
{
    public string? Notes { get; } = Notes.TrimToNull();
}

public sealed record LibraryRef(long Id, string Name);

public sealed record IncidentResponse(
    long Id, IncidentTypeResponse Type, long? LoanLineId, LibraryRef? Library, long RecordedById, string RecordedByName, string? Notes, DateTimeOffset CreatedAt);

public static class IncidentMappings
{
    public static IncidentTypeResponse ToResponse(this VisitorIncidentType type)
    {
        return new(type.Id, type.Name, type.Weight, type.Serious, type.Active);
    }

    public static IncidentResponse ToResponse(this VisitorIncident incident)
    {
        return new(
            incident.Id,
            incident.Type.ToResponse(),
            incident.LoanLineId,
            incident.Library?.ToRef(),
            incident.RecordedById,
            incident.RecordedBy.FullName,
            incident.Notes,
            incident.CreatedAt);
    }

    public static LibraryRef ToRef(this Library library)
    {
        return new(library.Id, library.Name);
    }
}

internal sealed class IncidentTypeRequestValidator : AbstractValidator<IncidentTypeRequest>
{
    public IncidentTypeRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().WithMessage("Incident type name is missing").MaximumLength(255);
        RuleFor(request => request.Weight).NotNull().WithMessage("Weight is missing").GreaterThan(0);
    }
}

internal sealed class IncidentRequestValidator : AbstractValidator<IncidentRequest>
{
    public IncidentRequestValidator()
    {
        RuleFor(request => request.TypeId).NotNull().WithMessage("Incident type is missing");
    }
}
