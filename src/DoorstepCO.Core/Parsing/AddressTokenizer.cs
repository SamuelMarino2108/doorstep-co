using System.Globalization;
using System.Text;
using DoorstepCO.Core.Normalization;

namespace DoorstepCO.Core.Parsing;

/// <summary>
/// Splits a raw address into lowercase, accent-free tokens: runs of letters, runs of digits,
/// and the symbols <see cref="NumberSign"/> and <see cref="Dash"/>. Any other character separates tokens.
/// </summary>
internal static class AddressTokenizer
{
    public const string NumberSign = "#";
    public const string Dash = "-";

    private const char Comma = ',';
    private const char DegreeSign = '°';
    private const char OrdinalIndicator = 'º';

    public static IReadOnlyList<string> Tokenize(string input) => Tokenize(input, out _);

    /// <summary>
    /// Like <see cref="Tokenize(string)"/>, and also returns the positions of the tokens written right after a
    /// comma: it separates parts of the address, so it never joins a crossing road to its plate number.
    /// </summary>
    public static IReadOnlyList<string> Tokenize(string input, out IReadOnlySet<int> afterComma)
    {
        var tokens = new List<string>();
        var commas = new HashSet<int>();
        var current = new StringBuilder();
        var currentKind = CharKind.Separator;
        var followsDigit = false;

        foreach (var c in Normalize(input))
        {
            var kind = Classify(c);
            if (kind != currentKind || kind == CharKind.Symbol)
            {
                Flush(current, tokens, followsDigit);
                followsDigit = currentKind == CharKind.Digit;
                currentKind = kind;
            }

            if (c == Comma)
            {
                commas.Add(tokens.Count);
            }

            if (kind != CharKind.Separator)
            {
                current.Append(c);
            }
        }

        Flush(current, tokens, followsDigit);
        afterComma = commas;
        return tokens;
    }

    private static string Normalize(string input)
    {
        var decomposed = input
            .Replace(DegreeSign, 'o')
            .Replace(OrdinalIndicator, 'o')
            .ToLowerInvariant()
            .Normalize(NormalizationForm.FormD);

        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }

    private static CharKind Classify(char c) => c switch
    {
        _ when char.IsAsciiLetter(c) => CharKind.Letter,
        _ when char.IsAsciiDigit(c) => CharKind.Digit,
        _ when c == NumberSign[0] || c == Dash[0] => CharKind.Symbol,
        _ => CharKind.Separator,
    };

    /// <summary>
    /// Adds the current token. <paramref name="followsDigit"/> tells whether it was written right after a digit.
    /// </summary>
    private static void Flush(StringBuilder current, List<string> tokens, bool followsDigit)
    {
        if (current.Length == 0)
        {
            return;
        }

        var token = current.ToString();
        current.Clear();
        if (tokens.Count > 0 && char.IsAsciiDigit(tokens[^1][0]) && BisKeywords.TrySplit(token, out var parts))
        {
            tokens.AddRange(parts);
        }
        else if (followsDigit && PlateSeparatorKeywords.TrySplit(token, out parts))
        {
            tokens.AddRange(parts);
        }
        else
        {
            tokens.Add(token);
        }
    }

    private enum CharKind
    {
        Separator,
        Letter,
        Digit,
        Symbol,
    }
}
