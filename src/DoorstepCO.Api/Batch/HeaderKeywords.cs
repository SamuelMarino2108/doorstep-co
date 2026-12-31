using System.Text.RegularExpressions;

namespace DoorstepCO.Api.Batch;

/// <summary>
/// Words that tell what a column of a batch file holds when its header is not the exact one, e.g.
/// "Dirección destinatario" or "DIR_ENTREGA".
/// </summary>
internal static partial class HeaderKeywords
{
    private static readonly HashSet<string> _address =
        new(StringComparer.OrdinalIgnoreCase) { "direccion", "direcciones", "direc", "dir", "domicilio", "address" };

    private static readonly HashSet<string> _locality =
        new(StringComparer.OrdinalIgnoreCase) { "localidad", "localidades" };

    /// <summary>
    /// Words of columns about something else: where the shipment comes from, or addresses that are not streets.
    /// </summary>
    private static readonly HashSet<string> _other = new(StringComparer.OrdinalIgnoreCase)
    {
        "remitente", "origen", "recogida", "sender", "ip", "correo", "email", "mail", "electronica", "web", "tipo",
    };

    /// <summary>
    /// Whether a header without accents names a column like <paramref name="column"/>.
    /// </summary>
    public static bool Matches(string header, string column)
    {
        var keywords = column switch
        {
            BatchColumns.AddressHeader => _address,
            BatchColumns.LocalityHeader => _locality,
            _ => throw new ArgumentOutOfRangeException(nameof(column), column, "Unknown input header."),
        };
        var words = Words().Matches(header).Select(match => match.Value).ToList();
        return words.Any(keywords.Contains) && !words.Any(_other.Contains);
    }

    /// <summary>
    /// Matches each word, also in headers such as "DireccionDestinatario".
    /// </summary>
    [GeneratedRegex("[A-Z]?[a-z]+|[A-Z]+")]
    private static partial Regex Words();
}
