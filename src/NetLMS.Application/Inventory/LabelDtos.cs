using FluentValidation;
using NetLMS.Domain.Catalog;
using NetLMS.Domain.Inventory;

namespace NetLMS.Application.Inventory;

public sealed record LabelSchemeRequest(string? Name, LabelLayout? Layout)
{
    public string? Name { get; } = Name?.Trim();
}

public sealed record LabelSchemeAssignRequest(long? LabelSchemeId);

public sealed record LabelSchemeResponse(long Id, string Name, bool Template, LabelLayout Layout);

// Parts left out take their derived value
public sealed record LabelRequest(IReadOnlyDictionary<LabelPart, string?>? Parts)
{
    public IReadOnlyDictionary<LabelPart, string?> Parts { get; } = Parts ?? new Dictionary<LabelPart, string?>();
}

public sealed record LabelCustomizeRequest(IReadOnlyDictionary<LabelPart, string?>? Parts, string? ChangeReason)
{
    public IReadOnlyDictionary<LabelPart, string?> Parts { get; } = Parts ?? new Dictionary<LabelPart, string?>();

    public string? ChangeReason { get; } = ChangeReason?.Trim();
}

public sealed record LabelSheetRequest(IReadOnlyList<long?>? CopyIds);

// Each copy with the text printed for it, so a pattern that changed since is noticed
public sealed record MarkPlacedRequest(IReadOnlyList<PlacedLabel?>? Labels);

public sealed record PlacedLabel(long? CopyId, string? Text);

public sealed record BookLabelResponse(
    long Id, long BookId, string BookName, long SchemeId, IReadOnlyDictionary<LabelPart, LabelValue> Parts, string Code, int Revision, bool Outdated);

public sealed record BookLabelRevisionResponse(
    long Id, int RevisionNumber, long SchemeId, IReadOnlyDictionary<LabelPart, LabelValue> Parts, string Code, string ChangedBy, string? ChangeReason, DateTimeOffset CreatedAt);

// Derived from what is stuck on the copy and what its book's pattern gives for its number
public enum LabelState
{
    // The book has no label pattern in the library yet
    NoPattern,
    Unlabelled,
    Labelled,

    // The stuck label no longer matches; PlacedText tells which one to replace
    Outdated,
}

// Text is what the copy should show; PlacedText what it shows
public sealed record CopyLabelResponse(
    long CopyId, long BookId, int CopyNumber, LabelState State, string? Text, string? PlacedText, DateTimeOffset? PlacedAt, string? PlacedBy);

// The library's copies by the state their labels show, counted like the list filtered by it
public sealed record LabelCountResponse(long NoPattern, long Unlabelled, long Labelled, long Outdated);

// What a change does to labels: book patterns that took it, copies whose stuck label it leaves
// outdated, and patterns that could not follow it (a missing part or a taken code) and wait a refresh
public sealed record LabelImpact(int Changed, int Outdated, int Unresolved)
{
    public static readonly LabelImpact None = new(0, 0, 0);

    public LabelImpact Plus(LabelImpact other)
    {
        return new(Changed + other.Changed, Outdated + other.Outdated, Unresolved + other.Unresolved);
    }
}

// What the book's next copy would print, part by part. A book with a pattern in the library
// (Existing) shows it; otherwise the values a new pattern would take under the library's scheme.
public sealed record LabelSuggestion(
    long SchemeId, bool Existing, IReadOnlyList<PartSuggestion> Parts, int CopyNumber, string Text, bool Collides, IReadOnlyList<LabelPart> Missing);

// Value is what is used when the part is not sent: the pattern's, else the base
public sealed record PartSuggestion(
    LabelPart Part,
    bool Required,
    bool Editable,
    string? Value,
    LabelOrigin? Origin,
    string? Base,
    IReadOnlyList<string> Alternatives,
    IReadOnlyList<MalagaOption> Malaga);

// Only suggestions: the librarian picks, shortens or writes the code
public sealed record MalagaOption(string Code, MalagaSource Source, string? Entry, string? Qualifier);

public enum MalagaSource
{
    // Codes on other labels of the same author in this library
    AuthorLabels,
    Table,
}

internal sealed class LabelSchemeRequestValidator : AbstractValidator<LabelSchemeRequest>
{
    public LabelSchemeRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().WithMessage("Scheme name is missing").MaximumLength(255);
        RuleFor(request => request.Layout).NotNull().WithMessage("Layout is missing");
        RuleFor(request => request.Layout!.Lines).NotEmpty().When(request => request.Layout is not null);
        RuleForEach(request => request.Layout!.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.Separator).MaximumLength(5);
            line.RuleFor(l => l.Parts).NotEmpty();
            line.RuleForEach(l => l.Parts).ChildRules(rule => rule.RuleFor(r => r.Prefix).MaximumLength(10));
        }).When(request => request.Layout?.Lines is not null);
    }
}

internal sealed class LabelSchemeAssignRequestValidator : AbstractValidator<LabelSchemeAssignRequest>
{
    public LabelSchemeAssignRequestValidator()
    {
        RuleFor(request => request.LabelSchemeId).NotNull().WithMessage("Label scheme id is missing");
    }
}

internal sealed class LabelRequestValidator : AbstractValidator<LabelRequest>
{
    public LabelRequestValidator()
    {
        RuleForEach(request => request.Parts.Values).MaximumLength(50).OverridePropertyName("parts");
    }
}

internal sealed class LabelCustomizeRequestValidator : AbstractValidator<LabelCustomizeRequest>
{
    public LabelCustomizeRequestValidator()
    {
        RuleForEach(request => request.Parts.Values).MaximumLength(50).OverridePropertyName("parts");
        RuleFor(request => request.ChangeReason).NotEmpty().WithMessage("A change reason is required");
    }
}

internal sealed class LabelSheetRequestValidator : AbstractValidator<LabelSheetRequest>
{
    public LabelSheetRequestValidator()
    {
        RuleFor(request => request.CopyIds).NotEmpty().WithMessage("At least one copy is required");
        RuleForEach(request => request.CopyIds).NotNull();
    }
}

internal sealed class MarkPlacedRequestValidator : AbstractValidator<MarkPlacedRequest>
{
    public MarkPlacedRequestValidator()
    {
        RuleFor(request => request.Labels).NotEmpty().WithMessage("At least one label is required");
        RuleForEach(request => request.Labels).NotNull().ChildRules(label =>
        {
            label.RuleFor(l => l!.CopyId).NotNull().WithMessage("Copy id is missing");
            label.RuleFor(l => l!.Text).NotEmpty().WithMessage("The printed text is missing");
        });
    }
}
