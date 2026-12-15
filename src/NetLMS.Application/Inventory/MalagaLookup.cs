using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Domain.Catalog;

namespace NetLMS.Application.Inventory;

public sealed record MalagaCode(string Code, string Entry, string? Qualifier);

// The table's codes for a name: those of the greatest entry not after it and of its longest prefix
internal static partial class MalagaLookup
{
    public static async Task<List<MalagaCode>> CodesForAsync(this IAppDbContext db, string name, CancellationToken cancellationToken)
    {
        string key = Normalize(name);
        if (key.Length == 0)
        {
            return [];
        }
        string letter = key.StartsWith("ch", StringComparison.Ordinal) ? "Ch"
            : key.StartsWith("ll", StringComparison.Ordinal) ? "Ll"
            : key[..1].ToUpperInvariant();
        List<MalagaEntry> block = await db.MalagaEntries.Where(row => row.Letter == letter).OrderBy(row => row.Id).ToListAsync(cancellationToken);

        string? floor = null;
        string? prefix = null;
        foreach (MalagaEntry row in block)
        {
            string entry = Normalize(row.Entry);
            if (Compare(entry, key) <= 0 && (floor is null || Compare(entry, floor) > 0))
            {
                floor = entry;
            }
            if (key.StartsWith(entry, StringComparison.Ordinal) && (prefix is null || entry.Length > prefix.Length))
            {
                prefix = entry;
            }
        }
        return [.. new[] { floor, prefix }
            .OfType<string>()
            .Distinct()
            .SelectMany(chosen => block.Where(row => Normalize(row.Entry) == chosen))
            .Select(row => new MalagaCode(letter + row.Number, row.Entry, row.Qualifier))];
    }

    // Lowercase, without accents except the ñ, without apostrophes, keeping single spaces
    private static string Normalize(string text)
    {
        string lower = text.ToLowerInvariant().Replace('ñ', '\u0001');
        string plain = string.Concat(lower.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark))
            .Replace('\u0001', 'ñ')
            .Replace("'", "")
            .Replace("’", "");
        return Spaces().Replace(NonLetters().Replace(plain, " ").Trim(), " ");
    }

    // Modern order: a space before any letter, ñ right after n
    private static int Compare(string a, string b)
    {
        for (int i = 0; i < Math.Min(a.Length, b.Length); i++)
        {
            int diff = Weight(a[i]) - Weight(b[i]);
            if (diff != 0)
            {
                return diff;
            }
        }
        return a.Length - b.Length;
    }

    private static int Weight(char c)
    {
        return c == ' ' ? 0 : c == 'ñ' ? 'n' - 'a' + 2 : c <= 'n' ? c - 'a' + 1 : c - 'a' + 2;
    }

    [GeneratedRegex("[^a-zñ ]")]
    private static partial Regex NonLetters();

    [GeneratedRegex(" +")]
    private static partial Regex Spaces();
}
