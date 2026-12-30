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
    public const string NormalizedHeader = "NORMALIZADA";
    public const string ConfidenceHeader = "CONFIANZA";
    public const string IssuesHeader = "PROBLEMAS";

    /// <summary>
    /// Returns the position of each required header, or throws when one is missing.
    /// </summary>
    public static IReadOnlyList<int> FindAll(IReadOnlyList<string> headers, IReadOnlyList<string> required) =>
        [.. required.Select(name => Find(headers, name) is var column and >= 0
            ? column
            : throw new BatchFileException(ErrorForMissing(name)))];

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
