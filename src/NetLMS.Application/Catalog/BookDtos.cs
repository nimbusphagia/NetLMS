using FluentValidation;
using NetLMS.Application.Common;
using NetLMS.Application.Inventory;
using NetLMS.Domain.Catalog;

namespace NetLMS.Application.Catalog;

public sealed record BookRequest(
    string? Title,
    string? Description,
    IReadOnlyList<long>? WriterIds,
    IReadOnlyList<long>? IllustratorIds,
    IReadOnlyList<long>? TranslatorIds,
    IReadOnlyList<long>? EditorIds,
    long? PublisherId,
    long? CollectionId,
    int? CollectionVolume,
    long? SeriesId,
    int? SeriesVolume,
    long? CategoryId,
    long? SubcategoryId,
    string? Country,
    int? PublicationYear,
    int? PageCount,
    string? Isbn,
    string? DeweyNumber,
    IReadOnlyList<long>? TagIds)
{
    public string? Title { get; } = Title?.Trim();

    public string? Description { get; } = Description.TrimToNull();

    // In display order; the first writer is the book's author
    public IReadOnlyList<long> WriterIds { get; } = Distinct(WriterIds);

    public IReadOnlyList<long> IllustratorIds { get; } = Distinct(IllustratorIds);

    public IReadOnlyList<long> TranslatorIds { get; } = Distinct(TranslatorIds);

    public IReadOnlyList<long> EditorIds { get; } = Distinct(EditorIds);

    public string? Country { get; } = Country.TrimToNull()?.ToUpperInvariant();

    // 978-0-306-40615-7 is stored as 9780306406157
    public string? Isbn { get; } = Isbn.TrimToNull() is string isbn
        ? string.Concat(isbn.Where(c => !char.IsWhiteSpace(c) && c != '-')).ToUpperInvariant()
        : null;

    public string? DeweyNumber { get; } = DeweyNumber.TrimToNull();

    public IReadOnlyList<long> TagIds { get; } = Distinct(TagIds);

    public long? AuthorId => WriterIds.Count > 0 ? WriterIds[0] : null;

    public IEnumerable<(ContributorRole Role, long AuthorId)> Contributors =>
        WriterIds.Select(id => (ContributorRole.Writer, id))
            .Concat(IllustratorIds.Select(id => (ContributorRole.Illustrator, id)))
            .Concat(TranslatorIds.Select(id => (ContributorRole.Translator, id)))
            .Concat(EditorIds.Select(id => (ContributorRole.Editor, id)));

    private static long[] Distinct(IReadOnlyList<long>? ids)
    {
        return ids is null ? [] : [.. ids.Distinct()];
    }
}

public sealed record BookFilter(
    string? Search,
    long? ContributorId,
    // Narrows ContributorId, any role when absent
    ContributorRole? Role,
    long? PublisherId,
    long? CollectionId,
    long? SeriesId,
    long? CategoryId,
    long? SubcategoryId,
    // Class, division or full number: matches by prefix
    string? Dewey,
    long[]? TagIds,
    string? Country,
    bool? Active,
    CatalogScope Scope = CatalogScope.All,
    // Only books with copies in the institution, or in LibraryId when given
    bool? Stocked = null,
    // Counts only the copies in this library of the institution
    long? LibraryId = null)
{
    public string? Search { get; } = Search.TrimToNull();

    public string? Dewey { get; } = Dewey.TrimToNull();

    public string? Country { get; } = Country.TrimToNull()?.ToUpperInvariant();
}

public sealed record BookResponse(
    long Id,
    long? InstitutionId,
    string Title,
    string? Description,
    IReadOnlyList<AuthorResponse> Writers,
    IReadOnlyList<AuthorResponse> Illustrators,
    IReadOnlyList<AuthorResponse> Translators,
    IReadOnlyList<AuthorResponse> Editors,
    PublisherResponse? Publisher,
    CollectionResponse? Collection,
    int? CollectionVolume,
    SeriesResponse? Series,
    int? SeriesVolume,
    CategoryResponse? Category,
    SubcategoryResponse? Subcategory,
    string? Country,
    int? PublicationYear,
    int? PageCount,
    string? Isbn,
    string? DeweyNumber,
    IReadOnlyList<TagResponse> Tags,
    bool Active,
    // Only in an institution's listing
    CopyCount? Copies);

public static class BookMappings
{
    // Needs the book's references and contributors loaded
    public static BookResponse ToResponse(this Book book, CopyCount? copies = null)
    {
        return new(
            book.Id,
            book.InstitutionId,
            book.Title,
            book.Description,
            Contributors(book, ContributorRole.Writer),
            Contributors(book, ContributorRole.Illustrator),
            Contributors(book, ContributorRole.Translator),
            Contributors(book, ContributorRole.Editor),
            book.Publisher?.ToResponse(),
            book.Collection?.ToResponse(),
            book.CollectionVolume,
            book.Series?.ToResponse(),
            book.SeriesVolume,
            book.Category?.ToResponse(),
            book.Subcategory?.ToResponse(),
            book.Country,
            book.PublicationYear,
            book.PageCount,
            book.Isbn,
            book.DeweyNumber,
            [.. book.Tags.Select(tag => tag.ToResponse())],
            book.Active,
            copies);
    }

    private static AuthorResponse[] Contributors(Book book, ContributorRole role)
    {
        return [.. book.Contributors.Where(c => c.Role == role).OrderBy(c => c.Position).Select(c => c.Author.ToResponse())];
    }
}

internal sealed class BookRequestValidator : AbstractValidator<BookRequest>
{
    public BookRequestValidator()
    {
        RuleFor(request => request.Title).NotEmpty().WithMessage("Book title is missing").MaximumLength(255);
        RuleFor(request => request.CollectionVolume).GreaterThan(0);
        RuleFor(request => request.SeriesVolume).GreaterThan(0);
        RuleFor(request => request.Country).Matches("^[A-Z]{2}$").WithMessage("Country must be an ISO 3166 alpha-2 code");
        RuleFor(request => request.PublicationYear).InclusiveBetween(1, 2100);
        RuleFor(request => request.PageCount).GreaterThan(0);
        RuleFor(request => request.Isbn).Must(IsIsbn!).When(request => request.Isbn is not null).WithMessage("Invalid ISBN");
        RuleFor(request => request.DeweyNumber).Matches(@"^[0-9]{3}([.][0-9]+)?$").WithMessage("Dewey number must look like 863.64");
    }

    // ISBN-10 or ISBN-13, with its check digit
    private static bool IsIsbn(string isbn)
    {
        if (isbn.Length == 13 && isbn.All(char.IsAsciiDigit))
        {
            return isbn.Select((c, i) => (c - '0') * (i % 2 == 0 ? 1 : 3)).Sum() % 10 == 0;
        }
        if (isbn.Length == 10 && isbn[..9].All(char.IsAsciiDigit) && (char.IsAsciiDigit(isbn[9]) || isbn[9] == 'X'))
        {
            return isbn.Select((c, i) => (c == 'X' ? 10 : c - '0') * (10 - i)).Sum() % 11 == 0;
        }
        return false;
    }
}
