using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Accounts;
using NetLMS.Application.Catalog;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Common.Paging;
using NetLMS.Domain.Accounts;
using NetLMS.Domain.Catalog;
using NetLMS.Domain.Inventory;

namespace NetLMS.Application.Inventory;

// A book's pattern in a library (BookLabel) holds every decision: the scheme, the part values and
// the code. A copy only stores the label stuck on it; what it should show is the pattern with its
// number, so changing a pattern never touches copies and their state is always derived.
public sealed partial class LabelService(IAppDbContext db, ICurrentAccount current, TimeProvider time, CatalogAccess catalog, ILabelSheet sheet)
{
    private const string InitialReason = "Initial label";
    private const string AutoReason = "Updated automatically";
    private const string RefreshedReason = "Refreshed";

    // A pattern rebuilt with its library's current scheme and catalog data, before it is applied
    private sealed record Recomposition(LabelScheme Scheme, Dictionary<LabelPart, LabelValue> Parts, List<LabelPart> Missing);

    private bool IsLibrarian => current.Role <= AccountRole.Librarian;

    // Suggestion

    public async Task<LabelSuggestion> SuggestAsync(long libraryId, long bookId, int? copyNumber, CancellationToken cancellationToken)
    {
        if (copyNumber < 1)
        {
            throw new BadRequestException("Copy number must be positive");
        }
        int number = copyNumber ?? await db.NextCopyNumberAsync(libraryId, bookId, cancellationToken);
        Library library = await UsableBookLibraryAsync(libraryId, bookId, cancellationToken);
        BookLabel? pattern = await db.BookLabels.FirstOrDefaultAsync(pattern => pattern.LibraryId == libraryId && pattern.BookId == bookId, cancellationToken);
        LabelLayout layout = pattern?.Layout ?? library.LabelScheme.Layout;
        BookLabelData book = (await db.LoadAsync([bookId], cancellationToken))[bookId];
        Dictionary<LabelPart, LabelOptions> options = LabelDeriver.Derive(book);

        List<PartSuggestion> parts = [];
        List<LabelPart> missing = [];
        Dictionary<LabelPart, LabelValue> chosen = [];
        foreach (PartRule rule in WritableRules(layout))
        {
            LabelOptions found = options[rule.Part];
            LabelValue? value = pattern is not null ? pattern.Parts.GetValueOrDefault(rule.Part) : BaseOf(found);
            if (value is not null)
            {
                chosen[rule.Part] = value;
            }
            else if (rule.Required)
            {
                missing.Add(rule.Part);
            }
            parts.Add(new(
                rule.Part,
                rule.Required,
                rule.Editable,
                value?.Value,
                value?.Origin,
                found.Base,
                found.Alternatives,
                rule.Part == LabelPart.AuthorMalaga ? await MalagaOptionsAsync(libraryId, book, cancellationToken) : []));
        }
        bool collides = pattern is null && await ClashesAsync(libraryId, bookId, layout, chosen, [number], cancellationToken);
        return new(pattern?.SchemeId ?? library.LabelSchemeId, pattern is not null, parts, number, LabelText.Compose(layout, chosen, number), collides, missing);
    }

    // Patterns

    public async Task<BookLabelResponse> CreateAsync(long libraryId, long bookId, IReadOnlyDictionary<LabelPart, string?> requested, CancellationToken cancellationToken)
    {
        Library library = await UsableBookLibraryAsync(libraryId, bookId, cancellationToken);
        if (await db.BookLabels.AnyAsync(pattern => pattern.LibraryId == libraryId && pattern.BookId == bookId, cancellationToken))
        {
            throw new ConflictException("The book already has a label in this library; a librarian can customize it");
        }
        List<int> numbers = await db.Copies.OnShelves()
            .Where(copy => copy.LibraryId == libraryId && copy.BookId == bookId)
            .Select(copy => copy.Iteration)
            .ToListAsync(cancellationToken);
        await CreatePatternAsync(library, bookId, requested, numbers, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return await GetPatternAsync(libraryId, bookId, cancellationToken);
    }

    // For copies registered with label parts: the first ones create the pattern, later ones follow
    // it. Not saved: the entry saves it with its copies.
    internal async Task<BookLabel> EnsurePatternAsync(
        Library library, long bookId, IReadOnlyDictionary<LabelPart, string?> requested, IReadOnlyList<int> numbers, CancellationToken cancellationToken)
    {
        BookLabel? pattern = await db.BookLabels.FirstOrDefaultAsync(pattern => pattern.LibraryId == library.Id && pattern.BookId == bookId, cancellationToken);
        if (pattern is null)
        {
            return await CreatePatternAsync(library, bookId, requested, numbers, cancellationToken);
        }
        foreach (var (part, value) in Clean(requested))
        {
            if (!string.Equals(pattern.Parts.GetValueOrDefault(part)?.Value, value, StringComparison.OrdinalIgnoreCase))
            {
                throw new BadRequestException("Every copy of the book follows its label in this library; a librarian can change it for all of them");
            }
        }
        return pattern;
    }

    public async Task<BookLabelResponse> GetPatternAsync(long libraryId, long bookId, CancellationToken cancellationToken)
    {
        BookLabel pattern = await FindPatternAsync(libraryId, bookId, cancellationToken);
        string title = await db.Books.Where(book => book.Id == bookId).Select(book => book.Title).FirstAsync(cancellationToken);
        return new(pattern.Id, bookId, title, pattern.SchemeId, pattern.Parts, pattern.Code, pattern.Revision, pattern.Outdated);
    }

    public async Task<List<BookLabelRevisionResponse>> GetHistoryAsync(long libraryId, long bookId, CancellationToken cancellationToken)
    {
        BookLabel pattern = await FindPatternAsync(libraryId, bookId, cancellationToken);
        return await db.BookLabelRevisions
            .Where(revision => revision.BookLabelId == pattern.Id)
            .OrderByDescending(revision => revision.RevisionNumber)
            .Select(revision => new BookLabelRevisionResponse(
                revision.Id, revision.RevisionNumber, revision.SchemeId, revision.Parts, revision.Code, revision.ChangedBy.FullName, revision.ChangeReason, revision.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    // A librarian's change of the book's label; copies with the old one stuck become outdated
    public async Task<BookLabelResponse> CustomizeAsync(long libraryId, long bookId, LabelCustomizeRequest request, CancellationToken cancellationToken)
    {
        BookLabel pattern = await FindPatternAsync(libraryId, bookId, cancellationToken);
        LabelScheme scheme = await SchemeOfLibraryAsync(libraryId, cancellationToken);
        Dictionary<LabelPart, LabelOptions> options = await OptionsAsync(bookId, cancellationToken);
        Dictionary<LabelPart, LabelValue> parts = Resolve(scheme.Layout, options, request.Parts, []);
        if (pattern.Follows(scheme, parts) && !pattern.Outdated)
        {
            throw new BadRequestException("The new label is the same as the current one");
        }
        List<Copy> copies = await ActiveCopiesAsync(pattern, cancellationToken);
        await RequireFreeAsync(pattern, scheme, parts, options, Numbers(copies), cancellationToken);
        Change(pattern, copies, scheme, parts, request.ChangeReason);
        await db.SaveChangesAsync(cancellationToken);
        return await GetPatternAsync(libraryId, bookId, cancellationToken);
    }

    // Settles an outdated pattern: it takes its recomposition, with the parts sent replacing values
    // under the creation rules (for example, an alternative when the code collides)
    public async Task<BookLabelResponse> RefreshAsync(long libraryId, long bookId, IReadOnlyDictionary<LabelPart, string?> requested, CancellationToken cancellationToken)
    {
        BookLabel pattern = await FindPatternAsync(libraryId, bookId, cancellationToken);
        if (!pattern.Outdated)
        {
            throw new BadRequestException("The book's label is up to date; a librarian can customize it");
        }
        Dictionary<LabelPart, LabelOptions> options = await OptionsAsync(bookId, cancellationToken);
        Recomposition recomposition = Recompose(pattern, await SchemeOfLibraryAsync(libraryId, cancellationToken), options);
        Dictionary<LabelPart, LabelValue> parts = Resolve(recomposition.Scheme.Layout, options, requested, recomposition.Parts);
        List<Copy> copies = await ActiveCopiesAsync(pattern, cancellationToken);
        await RequireFreeAsync(pattern, recomposition.Scheme, parts, options, Numbers(copies), cancellationToken);
        Change(pattern, copies, recomposition.Scheme, parts, RefreshedReason);
        await db.SaveChangesAsync(cancellationToken);
        return await GetPatternAsync(libraryId, bookId, cancellationToken);
    }

    // Recomposition. Each changed pattern is saved before the next one checks its code against the
    // others, so the caller holds a transaction.

    internal Task<LabelImpact> RecomposeBooksAsync(IReadOnlyCollection<long> bookIds, CancellationToken cancellationToken)
    {
        return RecomposeAllAsync(db.BookLabels.Where(pattern => bookIds.Contains(pattern.BookId)), cancellationToken);
    }

    internal Task<LabelImpact> RecomposeSchemeAsync(long schemeId, CancellationToken cancellationToken)
    {
        return RecomposeAllAsync(db.BookLabels.Where(pattern => pattern.Library.LabelSchemeId == schemeId), cancellationToken);
    }

    internal Task<LabelImpact> RecomposeLibraryAsync(long libraryId, CancellationToken cancellationToken)
    {
        return RecomposeAllAsync(db.BookLabels.Where(pattern => pattern.LibraryId == libraryId), cancellationToken);
    }

    private async Task<LabelImpact> RecomposeAllAsync(IQueryable<BookLabel> query, CancellationToken cancellationToken)
    {
        List<BookLabel> patterns = await query.Include(pattern => pattern.Library).ThenInclude(library => library.LabelScheme).ToListAsync(cancellationToken);
        long[] bookIds = [.. patterns.Select(pattern => pattern.BookId).Distinct()];
        Dictionary<long, BookLabelData> books = await db.LoadAsync(bookIds, cancellationToken);
        ILookup<(long, long), Copy> copies = (await db.Copies.OnShelves().Where(copy => bookIds.Contains(copy.BookId)).ToListAsync(cancellationToken))
            .ToLookup(copy => (copy.LibraryId, copy.BookId));
        LabelImpact impact = LabelImpact.None;
        foreach (BookLabel pattern in patterns)
        {
            impact = impact.Plus(await RecomposeAsync(
                pattern, LabelDeriver.Derive(books[pattern.BookId]), [.. copies[(pattern.LibraryId, pattern.BookId)]], cancellationToken));
        }
        return impact;
    }

    // A pattern that cannot take its recomposition keeps its parts, so its copies stay coherent,
    // and is marked outdated until a refresh or a librarian settles it
    private async Task<LabelImpact> RecomposeAsync(
        BookLabel pattern, Dictionary<LabelPart, LabelOptions> options, List<Copy> copies, CancellationToken cancellationToken)
    {
        Recomposition recomposition = Recompose(pattern, pattern.Library.LabelScheme, options);
        LabelImpact impact = LabelImpact.None;
        if (pattern.Follows(recomposition.Scheme, recomposition.Parts))
        {
            // The data that outdated it came back
            pattern.Outdated = false;
        }
        else if (recomposition.Missing.Count > 0
            || await ClashesAsync(pattern.LibraryId, pattern.BookId, recomposition.Scheme.Layout, recomposition.Parts, Numbers(copies), cancellationToken))
        {
            impact = pattern.Outdated ? LabelImpact.None : new(0, 0, 1);
            pattern.Outdated = true;
        }
        else
        {
            impact = Change(pattern, copies, recomposition.Scheme, recomposition.Parts, AutoReason);
        }
        await db.SaveChangesAsync(cancellationToken);
        return impact;
    }

    // Derived values that are still the base or an alternative stay, other derived values take the
    // new base, manual values stay; parts the scheme dropped go and new ones take their base
    private static Recomposition Recompose(BookLabel pattern, LabelScheme scheme, Dictionary<LabelPart, LabelOptions> options)
    {
        Dictionary<LabelPart, LabelValue> parts = [];
        List<LabelPart> missing = [];
        foreach (PartRule rule in WritableRules(scheme.Layout))
        {
            LabelOptions found = options[rule.Part];
            LabelValue? kept = pattern.Parts.GetValueOrDefault(rule.Part);
            LabelValue? value = kept is not null && (kept.Origin == LabelOrigin.Manual || found.Derives(kept.Value)) ? kept : BaseOf(found);
            if (value is not null)
            {
                parts[rule.Part] = value;
            }
            else if (rule.Required)
            {
                missing.Add(rule.Part);
            }
        }
        return new(scheme, parts, missing);
    }

    // The pattern takes the parts, already checked to be free; copies are its active ones
    private LabelImpact Change(BookLabel pattern, List<Copy> copies, LabelScheme scheme, Dictionary<LabelPart, LabelValue> parts, string? reason)
    {
        List<Copy> labelled = [.. copies.Where(copy => pattern.TextFor(copy.Iteration) == copy.PlacedText)];
        pattern.SetParts(scheme, parts);
        pattern.Outdated = false;
        pattern.Revision++;
        WriteRevision(pattern, reason);
        return new(1, labelled.Count(copy => pattern.TextFor(copy.Iteration) != copy.PlacedText), 0);
    }

    // Copies

    // By copy id; copies of several libraries are fine
    internal async Task<Dictionary<long, CopyLabelResponse>> LabelsOfAsync(IReadOnlyCollection<Copy> copies, CancellationToken cancellationToken)
    {
        long[] libraryIds = [.. copies.Select(copy => copy.LibraryId).Distinct()];
        long[] bookIds = [.. copies.Select(copy => copy.BookId).Distinct()];
        long[] placerIds = [.. copies.Select(copy => copy.PlacedById).OfType<long>().Distinct()];
        Dictionary<(long, long), BookLabel> patterns = copies.Count == 0 ? [] : (await db.BookLabels
                .Where(pattern => libraryIds.Contains(pattern.LibraryId) && bookIds.Contains(pattern.BookId))
                .ToListAsync(cancellationToken))
            .ToDictionary(pattern => (pattern.LibraryId, pattern.BookId));
        Dictionary<long, string> placers = placerIds.Length == 0 ? [] : await db.Accounts
            .Where(account => placerIds.Contains(account.Id))
            .ToDictionaryAsync(account => account.Id, account => account.FullName, cancellationToken);
        return copies.ToDictionary(copy => copy.Id, copy => LabelOf(copy, patterns.GetValueOrDefault((copy.LibraryId, copy.BookId)), placers));
    }

    // Needs the copies' book and shelf loaded
    internal async Task<List<CopyResponse>> ToResponsesAsync(IReadOnlyList<Copy> copies, CancellationToken cancellationToken)
    {
        Dictionary<long, CopyLabelResponse> found = await LabelsOfAsync(copies, cancellationToken);
        return [.. copies.Select(copy => copy.ToResponse(found[copy.Id]))];
    }

    internal async Task<PagedResponse<CopyResponse>> ToResponsesAsync(PagedResponse<Copy> copies, CancellationToken cancellationToken)
    {
        return new(await ToResponsesAsync(copies.Content, cancellationToken), copies.Page);
    }

    public async Task<CopyLabelResponse> GetByCopyIdAsync(long libraryId, long copyId, CancellationToken cancellationToken)
    {
        Copy copy = await db.Copies.FirstOrDefaultAsync(copy => copy.Id == copyId && copy.LibraryId == libraryId, cancellationToken)
            ?? throw new NotFoundException("Copy not found in this library");
        return (await LabelsOfAsync([copy], cancellationToken))[copyId];
    }

    // Nothing changes until its labels are marked placed
    public async Task<byte[]> PrintSheetAsync(long libraryId, IReadOnlyList<long?> copyIds, CancellationToken cancellationToken)
    {
        long[] ids = [.. copyIds.Select(id => id!.Value)];
        if (ids.Distinct().Count() != ids.Length)
        {
            throw new BadRequestException("A copy appears more than once");
        }
        Dictionary<long, Copy> copies = await db.Copies.Where(copy => ids.Contains(copy.Id)).ToDictionaryAsync(copy => copy.Id, cancellationToken);
        Dictionary<long, BookLabel> patterns = await RequireLabellableAsync(libraryId, ids.Length, [.. copies.Values], cancellationToken);
        List<LabelSheetEntry> entries = [.. ids.Select(id => copies[id]).Select(copy => new LabelSheetEntry(copy.Id, patterns[copy.BookId].LinesFor(copy.Iteration)))];
        DateTimeOffset printedAt = TimeZoneInfo.ConvertTime(time.GetUtcNow(), await db.ZoneOfLibraryAsync(libraryId, cancellationToken));
        return sheet.Render(entries, $"Impreso el {printedAt:yyyy-MM-dd HH:mm}  ·  {entries.Count} tejuelos");
    }

    public async Task<List<CopyLabelResponse>> MarkPlacedAsync(long libraryId, IReadOnlyList<PlacedLabel?> placed, CancellationToken cancellationToken)
    {
        Dictionary<long, string> texts = [];
        foreach (PlacedLabel label in placed.OfType<PlacedLabel>())
        {
            if (!texts.TryAdd(label.CopyId!.Value, label.Text!.Trim()))
            {
                throw new BadRequestException($"Copy {label.CopyId} appears more than once");
            }
        }
        List<Copy> copies = await db.Copies.Where(copy => texts.Keys.Contains(copy.Id)).OrderBy(copy => copy.Id).ToListAsync(cancellationToken);
        Dictionary<long, BookLabel> patterns = await RequireLabellableAsync(libraryId, texts.Count, copies, cancellationToken);
        List<Copy> changing = [];
        foreach (Copy copy in copies)
        {
            string expected = patterns[copy.BookId].TextFor(copy.Iteration);
            if (expected != texts[copy.Id])
            {
                throw new ConflictException($"Copy {copy.Id}: its label changed to {expected}; print it again");
            }
            if (expected != copy.PlacedText)
            {
                changing.Add(copy);
            }
        }
        if (changing.Count > 0)
        {
            // Cleared first, so copies swapping texts within the batch never meet the unique index
            await db.InTransactionAsync(commit: true, async () =>
            {
                changing.ForEach(copy => copy.ClearPlaced());
                await db.SaveChangesAsync(cancellationToken);
                DateTimeOffset now = time.GetUtcNow();
                changing.ForEach(copy => copy.Place(texts[copy.Id], now, current.Id));
                return await db.SaveChangesAsync(cancellationToken);
            }, cancellationToken);
        }
        Dictionary<long, CopyLabelResponse> labels = await LabelsOfAsync(copies, cancellationToken);
        return [.. copies.Select(copy => labels[copy.Id])];
    }

    // Helpers

    private static CopyLabelResponse LabelOf(Copy copy, BookLabel? pattern, Dictionary<long, string> placers)
    {
        string? text = pattern?.TextFor(copy.Iteration);
        LabelState state = pattern is null ? LabelState.NoPattern
            : copy.PlacedText is null ? LabelState.Unlabelled
            : copy.PlacedText == text ? LabelState.Labelled
            : LabelState.Outdated;
        return new(
            copy.Id,
            copy.BookId,
            copy.Iteration,
            state,
            text,
            copy.PlacedText,
            copy.PlacedAt,
            copy.PlacedById is long placer ? placers.GetValueOrDefault(placer) : null);
    }

    // The copies, on this library's shelves, with their books' patterns by book id. A pattern
    // waiting a refresh is about to change its text, so a label for it would be wasted.
    private async Task<Dictionary<long, BookLabel>> RequireLabellableAsync(long libraryId, int requested, List<Copy> copies, CancellationToken cancellationToken)
    {
        if (copies.Count != requested || copies.Any(copy => copy.LibraryId != libraryId))
        {
            throw new NotFoundException("Some copies were not found in this library");
        }
        if (copies.Any(copy => copy.Status is not (CopyStatus.Available or CopyStatus.OnLoan)))
        {
            throw new BadRequestException("Only copies on the shelves can be labelled");
        }
        long[] bookIds = [.. copies.Select(copy => copy.BookId).Distinct()];
        Dictionary<long, BookLabel> patterns = await db.BookLabels
            .Where(pattern => pattern.LibraryId == libraryId && bookIds.Contains(pattern.BookId))
            .ToDictionaryAsync(pattern => pattern.BookId, cancellationToken);
        foreach (Copy copy in copies)
        {
            BookLabel pattern = patterns.GetValueOrDefault(copy.BookId)
                ?? throw new BadRequestException($"Copy {copy.Id}: the book has no label in this library");
            if (pattern.Outdated)
            {
                throw new BadRequestException($"Copy {copy.Id}: the book's label needs a refresh first");
            }
        }
        return patterns;
    }

    private async Task<BookLabel> CreatePatternAsync(
        Library library, long bookId, IReadOnlyDictionary<LabelPart, string?> requested, IReadOnlyList<int> numbers, CancellationToken cancellationToken)
    {
        LabelScheme scheme = await SchemeOfLibraryAsync(library.Id, cancellationToken);
        Dictionary<LabelPart, LabelOptions> options = await OptionsAsync(bookId, cancellationToken);
        Dictionary<LabelPart, LabelValue> parts = Resolve(scheme.Layout, options, requested, []);
        BookLabel pattern = new() { LibraryId = library.Id, BookId = bookId };
        await RequireFreeAsync(pattern, scheme, parts, options, numbers, cancellationToken);
        pattern.SetParts(scheme, parts);
        db.BookLabels.Add(pattern);
        WriteRevision(pattern, InitialReason);
        return pattern;
    }

    // Applies the scheme's rules to the values sent. A value that is the base or an alternative is
    // derived; any other is manual, allowed only on editable parts and to librarians. Parts not sent
    // take the kept value, else the base.
    private Dictionary<LabelPart, LabelValue> Resolve(
        LabelLayout layout, Dictionary<LabelPart, LabelOptions> options, IReadOnlyDictionary<LabelPart, string?> requested, Dictionary<LabelPart, LabelValue> kept)
    {
        Dictionary<LabelPart, string> sent = Clean(requested);
        List<PartRule> rules = WritableRules(layout);
        foreach (LabelPart part in sent.Keys.Where(part => rules.All(rule => rule.Part != part)))
        {
            throw new BadRequestException($"The library's label scheme has no writable part {part}");
        }
        Dictionary<LabelPart, LabelValue> parts = [];
        List<LabelPart> missing = [];
        bool missingNeedsLibrarian = false;
        foreach (PartRule rule in rules)
        {
            LabelOptions found = options[rule.Part];
            LabelValue? resolved;
            if (!sent.TryGetValue(rule.Part, out string? value))
            {
                resolved = kept.TryGetValue(rule.Part, out LabelValue? keep) ? keep : BaseOf(found);
            }
            else if (found.Derives(value))
            {
                resolved = new(found.Canonical(value)!, LabelOrigin.Derived);
            }
            else if (!rule.Editable)
            {
                throw new BadRequestException($"{rule.Part} is not editable; use its derived value or an alternative");
            }
            else if (!IsLibrarian)
            {
                throw new ForbiddenException(ErrorCodes.Requires(nameof(AccountRole.Librarian)), $"Only a librarian can write its own value for {rule.Part}");
            }
            else
            {
                resolved = new(value, LabelOrigin.Manual);
            }
            if (resolved is not null)
            {
                parts[rule.Part] = resolved;
            }
            else if (rule.Required)
            {
                missing.Add(rule.Part);
                missingNeedsLibrarian |= rule.Editable && !IsLibrarian;
            }
        }
        if (missingNeedsLibrarian)
        {
            throw new ForbiddenException(
                ErrorCodes.Requires(nameof(AccountRole.Librarian)), $"Required parts without a derived value need a librarian: {string.Join(", ", missing)}");
        }
        if (missing.Count > 0)
        {
            throw new BadRequestException($"Required label parts have no value: {string.Join(", ", missing)}");
        }
        return parts;
    }

    // Whether the parts would give the book a code another book of the library has, or, for one of
    // these copy numbers, a text stuck on a copy of another book, even an outdated one
    private async Task<bool> ClashesAsync(
        long libraryId, long bookId, LabelLayout layout, Dictionary<LabelPart, LabelValue> parts, IReadOnlyList<int> copyNumbers, CancellationToken cancellationToken)
    {
        string code = LabelText.Compose(layout, parts, null);
        if (await db.BookLabels.AnyAsync(pattern => pattern.LibraryId == libraryId && pattern.Code == code && pattern.BookId != bookId, cancellationToken))
        {
            return true;
        }
        string[] texts = [.. copyNumbers.Select(number => LabelText.Compose(layout, parts, number))];
        return texts.Length > 0 && await db.Copies.OnShelves()
            .AnyAsync(copy => copy.LibraryId == libraryId && copy.BookId != bookId && texts.Contains(copy.PlacedText), cancellationToken);
    }

    private async Task RequireFreeAsync(
        BookLabel pattern,
        LabelScheme scheme,
        Dictionary<LabelPart, LabelValue> parts,
        Dictionary<LabelPart, LabelOptions> options,
        IReadOnlyList<int> copyNumbers,
        CancellationToken cancellationToken)
    {
        if (!await ClashesAsync(pattern.LibraryId, pattern.BookId, scheme.Layout, parts, copyNumbers, cancellationToken))
        {
            return;
        }
        Dictionary<LabelPart, IReadOnlyList<string>> alternatives = WritableRules(scheme.Layout)
            .Where(rule => options[rule.Part].Alternatives.Count > 0)
            .ToDictionary(rule => rule.Part, rule => options[rule.Part].Alternatives);
        throw new ConflictException(
            ErrorCodes.Conflict,
            $"Another book of this library already has the label {LabelText.Compose(scheme.Layout, parts, null)}",
            new Dictionary<string, object?> { ["alternatives"] = alternatives });
    }

    // The author's codes in this library, then the table. A Dewey number with decimals also gets
    // the one-digit form of each table code (Malaga rule 5: C4 besides C45).
    private async Task<List<MalagaOption>> MalagaOptionsAsync(long libraryId, BookLabelData book, CancellationToken cancellationToken)
    {
        List<MalagaOption> found = [];
        if (book.AuthorId is long authorId)
        {
            var labels = await db.BookLabels
                .Where(pattern => pattern.LibraryId == libraryId && pattern.Book.AuthorId == authorId)
                .Select(pattern => new { pattern.Id, pattern.Parts, pattern.Book.DeweyNumber })
                .ToListAsync(cancellationToken);
            found.AddRange(labels
                .Where(label => label.Parts.ContainsKey(LabelPart.AuthorMalaga))
                .OrderByDescending(label => label.DeweyNumber == book.DeweyNumber)
                .ThenByDescending(label => label.Id)
                .Select(label => label.Parts[LabelPart.AuthorMalaga].Value)
                .Distinct()
                .Select(code => new MalagaOption(code, MalagaSource.AuthorLabels, null, null)));
        }
        bool decimals = book.DeweyNumber?.Contains('.') == true;
        foreach (MalagaCode code in await db.CodesForAsync(LabelDeriver.MalagaName(book), cancellationToken))
        {
            found.Add(new(code.Code, MalagaSource.Table, code.Entry, code.Qualifier));
            string shortCode = ShortMalaga().Replace(code.Code, "$1");
            if (decimals && shortCode != code.Code)
            {
                found.Add(new(shortCode, MalagaSource.Table, code.Entry, code.Qualifier));
            }
        }
        return [.. found.Distinct()];
    }

    private async Task<Library> UsableBookLibraryAsync(long libraryId, long bookId, CancellationToken cancellationToken)
    {
        Library library = await db.Libraries.Include(library => library.LabelScheme).FirstAsync(library => library.Id == libraryId, cancellationToken);
        if (!await catalog.Visible(db.Books, library.InstitutionId).AnyAsync(book => book.Id == bookId, cancellationToken))
        {
            throw new NotFoundException("Book not found");
        }
        return library;
    }

    private Task<LabelScheme> SchemeOfLibraryAsync(long libraryId, CancellationToken cancellationToken)
    {
        return db.Libraries.Where(library => library.Id == libraryId).Select(library => library.LabelScheme).FirstAsync(cancellationToken);
    }

    private async Task<Dictionary<LabelPart, LabelOptions>> OptionsAsync(long bookId, CancellationToken cancellationToken)
    {
        return LabelDeriver.Derive((await db.LoadAsync([bookId], cancellationToken))[bookId]);
    }

    private async Task<BookLabel> FindPatternAsync(long libraryId, long bookId, CancellationToken cancellationToken)
    {
        return await db.BookLabels.FirstOrDefaultAsync(pattern => pattern.LibraryId == libraryId && pattern.BookId == bookId, cancellationToken)
            ?? throw new NotFoundException("The book has no label in this library");
    }

    private Task<List<Copy>> ActiveCopiesAsync(BookLabel pattern, CancellationToken cancellationToken)
    {
        return db.Copies.OnShelves().Where(copy => copy.LibraryId == pattern.LibraryId && copy.BookId == pattern.BookId).ToListAsync(cancellationToken);
    }

    private void WriteRevision(BookLabel pattern, string? reason)
    {
        db.BookLabelRevisions.Add(new()
        {
            BookLabel = pattern,
            RevisionNumber = pattern.Revision,
            SchemeId = pattern.SchemeId,
            Parts = pattern.Parts,
            Code = pattern.Code,
            ChangedById = current.Id,
            ChangeReason = reason,
        });
    }

    // The copy number belongs to the copy, so it is never sent or stored as a part
    private static List<PartRule> WritableRules(LabelLayout layout)
    {
        return [.. layout.Rules().Where(rule => rule.Part != LabelPart.CopyNumber)];
    }

    private static LabelValue? BaseOf(LabelOptions options)
    {
        return options.Base is null ? null : new(options.Base, LabelOrigin.Derived);
    }

    private static Dictionary<LabelPart, string> Clean(IReadOnlyDictionary<LabelPart, string?> requested)
    {
        return requested.Where(part => !string.IsNullOrWhiteSpace(part.Value)).ToDictionary(part => part.Key, part => part.Value!.Trim());
    }

    private static List<int> Numbers(List<Copy> copies)
    {
        return [.. copies.Select(copy => copy.Iteration)];
    }

    [GeneratedRegex(@"^(\D+\d)\d+$")]
    private static partial Regex ShortMalaga();
}
