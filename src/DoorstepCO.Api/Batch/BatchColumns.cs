using System.Globalization;
using System.Text;

namespace DoorstepCO.Api.Batch;

/// <summary>
/// Names of the columns read from and added to batch files, and how they are located.
/// </summary>
internal static class BatchColumns
{
    public const string AddressHeader = "DIRECCION";
    public const string LocalityHeader = "LOCALIDAD";
    public const string CorrectionHeader = "ARREGLO";
    public const string AlertsHeader = "ALERTAS";
    public const string PostalCodeHeader = "CODIGO POSTAL";
    public const string NormalizedHeader = "NORMALIZADA";
    public const string ConfidenceHeader = "CONFIANZA";
    public const string IssuesHeader = "PROBLEMAS";

    /// <summary>
    /// Returns the position of each required header, or throws when one is missing.
    /// </summary>
    public static IReadOnlyList<int> FindAll(
        IReadOnlyList<string> headers, IReadOnlyList<string> required, string? addressColumn = null) =>
        [.. required.Select(name => FindInput(headers, name, addressColumn) is var column and >= 0
            ? column
            : throw new BatchFileException(ErrorForMissing(name), NamesIn(headers)))];

    /// <summary>
    /// Returns the position of an input column, or -1 when it is missing: the one chosen by the user, the one with
    /// the exact name or the only one with a similar name. Throws when several could hold the address. When
    /// several could hold the locality, none is used.
    /// </summary>
    public static int FindInput(IReadOnlyList<string> headers, string name, string? addressColumn = null)
    {
        if (name == AddressHeader && !string.IsNullOrWhiteSpace(addressColumn))
        {
            return Find(headers, RemoveAccents(addressColumn.Trim()));
        }

        if (Find(headers, name) is var exact and >= 0)
        {
            return exact;
        }

        var similar = Enumerable.Range(0, headers.Count)
            .Where(i => HeaderKeywords.Matches(RemoveAccents(headers[i]), name))
            .ToList();
        return similar.Count switch
        {
            1 => similar[0],
            > 1 when name == AddressHeader => throw new BatchFileException(
                BatchError.AmbiguousAddressColumn, NamesIn(similar.Select(i => headers[i]))),
            _ => -1,
        };
    }

    /// <summary>
    /// Returns the position of a header, ignoring case and accents, or -1 when it is missing.
    /// </summary>
    public static int Find(IReadOnlyList<string> headers, string name)
    {
        for (var i = 0; i < headers.Count; i++)
        {
            if (string.Equals(RemoveAccents(headers[i].Trim()), name, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    private static List<string> NamesIn(IEnumerable<string> headers) =>
        [.. headers.Select(header => header.Trim()).Where(header => header.Length > 0).Distinct()];

    private static BatchError ErrorForMissing(string header) => header switch
    {
        AddressHeader => BatchError.MissingAddressColumn,
        LocalityHeader => BatchError.MissingLocalityColumn,
        _ => throw new ArgumentOutOfRangeException(nameof(header), header, "Unknown input header."),
    };

    private static string RemoveAccents(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var c in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }
}
