using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Domain.Catalog;

namespace NetLMS.Application.Inventory;

// The catalog data a book's label derives from
public sealed record BookLabelData(
    long BookId,
    string Title,
    long? AuthorId,
    string? AuthorFirstName,
    string? AuthorLastName,
    string? CategoryCode,
    string? SubcategoryCode,
    string? DeweyNumber,
    int? CollectionVolume,
    int? SeriesVolume);

public sealed record LabelOptions(string? Base, IReadOnlyList<string> Alternatives)
{
    public static readonly LabelOptions None = new(null, []);

    public bool Derives(string value)
    {
        return Base is not null && Canonical(value) is not null;
    }

    // The derived spelling of a value that matches, so case differences don't count as manual
    public string? Canonical(string value)
    {
        return new[] { Base }.Concat(Alternatives).FirstOrDefault(option => string.Equals(option, value, StringComparison.OrdinalIgnoreCase));
    }
}

// Derives each part's value from catalog data, plus alternatives for when two labels collide
internal static partial class LabelDeriver
{
    // Union of the articles used by NativeLMS and the former SpringLMS rule
    private static readonly HashSet<string> Articles =
        ["el", "la", "los", "las", "lo", "un", "una", "unos", "unas", "de", "del", "al", "a", "en", "y", "e", "o", "u", "con", "por", "para", "the", "an"];

    public static async Task<Dictionary<long, BookLabelData>> LoadAsync(this IAppDbContext db, IReadOnlyCollection<long> bookIds, CancellationToken cancellationToken)
    {
        return await db.Books
            .Where(book => bookIds.Contains(book.Id))
            .Select(book => new BookLabelData(
                book.Id,
                book.Title,
                book.AuthorId,
                book.Author!.FirstName,
                book.Author.LastName,
                book.Category!.Code,
                book.Subcategory!.Code,
                book.DeweyNumber,
                book.CollectionVolume,
                book.SeriesVolume))
            .ToDictionaryAsync(book => book.BookId, cancellationToken);
    }

    // Every part except the copy number, which belongs to the copy
    public static Dictionary<LabelPart, LabelOptions> Derive(BookLabelData book)
    {
        return new()
        {
            [LabelPart.Category] = Only(book.CategoryCode),
            [LabelPart.Subcategory] = Only(book.SubcategoryCode),
            [LabelPart.Dewey] = Only(book.DeweyNumber),
            [LabelPart.AuthorLetters] = AuthorLetters(book),
            [LabelPart.AuthorMalaga] = LabelOptions.None,
            [LabelPart.Title] = Title(book.Title),
            [LabelPart.CollectionVolume] = Only(book.CollectionVolume?.ToString(CultureInfo.InvariantCulture)),
            [LabelPart.SeriesVolume] = Only(book.SeriesVolume?.ToString(CultureInfo.InvariantCulture)),
        };
    }

    // The author's surname, or the title without its leading articles when there is no author
    public static string MalagaName(BookLabelData book)
    {
        if (book.AuthorId is not null)
        {
            return book.AuthorLastName ?? book.AuthorFirstName ?? "";
        }
        string[] words = Whitespace().Split(book.Title.Trim());
        int start = 0;
        while (start < words.Length - 1 && Articles.Contains(NonLetters().Replace(words[start].ToLowerInvariant(), "")))
        {
            start++;
        }
        return string.Join(' ', words[start..]);
    }

    private static LabelOptions Only(string? value)
    {
        return value is null ? LabelOptions.None : new(value, []);
    }

    private static LabelOptions AuthorLetters(BookLabelData book)
    {
        List<string> words = SignificantWords(book.AuthorLastName ?? book.AuthorFirstName);
        if (words.Count == 0)
        {
            return LabelOptions.None;
        }
        string joined = string.Concat(words);
        return new(Letters(joined, 3), DistinctFrom(Letters(joined, 3), Letters(joined, 4)));
    }

    // "Yo, robot" -> YOR; alternatives start at the 2nd or 3rd significant word
    private static LabelOptions Title(string title)
    {
        List<string> words = SignificantWords(title);
        if (words.Count == 0)
        {
            return LabelOptions.None;
        }
        string @base = Letters(string.Concat(words), 3);
        List<string> alternatives = [];
        for (int start = 1; start <= 2 && start < words.Count; start++)
        {
            alternatives.AddRange(DistinctFrom(@base, Letters(string.Concat(words[start..]), 3)));
        }
        return new(@base, [.. alternatives.Distinct()]);
    }

    private static List<string> DistinctFrom(string @base, string candidate)
    {
        return candidate == @base ? [] : [candidate];
    }

    // Lowercase words without accents; all of them if every word is an article
    private static List<string> SignificantWords(string? text)
    {
        if (text is null)
        {
            return [];
        }
        string plain = string.Concat(text.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark))
            .ToLowerInvariant();
        List<string> all = [.. NonAlphanumerics().Split(plain).Where(word => word.Length > 0)];
        List<string> significant = [.. all.Where(word => !Articles.Contains(word))];
        return significant.Count == 0 ? all : significant;
    }

    private static string Letters(string text, int length)
    {
        return text[..Math.Min(length, text.Length)].ToUpperInvariant();
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"[^\p{L}]")]
    private static partial Regex NonLetters();

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlphanumerics();
}
