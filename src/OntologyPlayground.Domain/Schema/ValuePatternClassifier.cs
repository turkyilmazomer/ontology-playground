using System.Collections.Frozen;
using System.Globalization;
using System.Text.RegularExpressions;

namespace OntologyPlayground.Domain.Schema;

/// <summary>
/// Detects the dominant <see cref="ValuePattern"/> of a column from a sample of its distinct non-null values.
/// A pattern is reported when at least <see cref="MatchThreshold"/> of the sampled values match it.
/// </summary>
public static partial class ValuePatternClassifier
{
    /// <summary>Minimum share of sampled values that must match a pattern.</summary>
    public const double MatchThreshold = 0.95;

    private const int CodeLength = 3;

    private static readonly string[] DateFormats =
        ["yyyy-MM-dd", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm:ss.fff", "yyyy-MM-ddTHH:mm:ssK"];

    private static readonly FrozenSet<string> CountryCodes = IsoCountryCodes.All;

    /// <summary>Classifies a column.</summary>
    /// <param name="columnName">The column name (used for identifier detection).</param>
    /// <param name="isPrimaryKey">Whether the column is (part of) the primary key.</param>
    /// <param name="sampleValues">Distinct non-null values rendered as text.</param>
    /// <returns>The detected pattern.</returns>
    public static ValuePattern Classify(string columnName, bool isPrimaryKey, IReadOnlyCollection<string> sampleValues)
    {
        if (sampleValues.Count == 0)
        {
            return ValuePattern.None;
        }

        if (Matches(sampleValues, value => EmailRegex().IsMatch(value)))
        {
            return ValuePattern.Email;
        }

        if (Matches(sampleValues, IsIsoDate))
        {
            return ValuePattern.Date;
        }

        if (Matches(sampleValues, CountryCodes.Contains))
        {
            return ValuePattern.IsoCountryCode;
        }

        if (Matches(sampleValues, IsThreeLetterCode))
        {
            return ValuePattern.ThreeLetterCode;
        }

        return LooksLikeIdentifier(columnName, isPrimaryKey) && Matches(sampleValues, IsPositiveInteger)
            ? ValuePattern.NumericId
            : ValuePattern.None;
    }

    private static bool Matches(IReadOnlyCollection<string> values, Func<string, bool> predicate) =>
        values.Count(predicate) >= values.Count * MatchThreshold;

    private static bool IsIsoDate(string value) =>
        DateTime.TryParseExact(value, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    private static bool IsThreeLetterCode(string value) =>
        value.Length == CodeLength && value.All(char.IsAsciiLetterUpper);

    private static bool IsPositiveInteger(string value) =>
        long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number > 0;

    private static bool LooksLikeIdentifier(string columnName, bool isPrimaryKey) =>
        isPrimaryKey
        || columnName.EndsWith("id", StringComparison.OrdinalIgnoreCase)
        || columnName.EndsWith("_no", StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[A-Za-z]{2,}$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex EmailRegex();
}
