using DoorstepCO.Core.Parsing;

namespace DoorstepCO.Core.Localities;

/// <summary>
/// Addresses whose locality was verified by a person, looked up regardless of how they are written.
/// </summary>
public sealed class VerifiedAddresses
{
    private readonly Dictionary<string, Locality> _localities = new(StringComparer.Ordinal);

    /// <summary>
    /// Initializes a new instance of the <see cref="VerifiedAddresses"/> class.
    /// </summary>
    /// <param name="entries">Addresses and their verified localities. The last one wins when repeated.</param>
    public VerifiedAddresses(IEnumerable<KeyValuePair<string, Locality>> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        foreach (var (address, locality) in entries)
        {
            _localities[IdentityOf(address)] = locality;
        }
    }

    /// <summary>
    /// Finds the verified locality of an address.
    /// </summary>
    /// <param name="address">The raw address text.</param>
    /// <returns>The verified locality, or <see langword="null"/> when the address is not in the list.</returns>
    public Locality? Find(string address) =>
        _localities.TryGetValue(IdentityOf(address), out var locality) ? locality : null;

    /// <summary>
    /// Returns a text that is the same for every way of writing an address: its key, without complements, or the
    /// whole normalized text when the address cannot be read.
    /// </summary>
    /// <param name="address">The raw address text.</param>
    /// <returns>The identity of the address.</returns>
    public static string IdentityOf(string address)
    {
        ArgumentNullException.ThrowIfNull(address);

        var keys = AddressParser.Parse(address) is { } outcome ? AddressKey.CandidatesFor(outcome.Address) : [];
        return keys.Count > 0
            ? string.Join('|', keys)
            : string.Join(' ', AddressTokenizer.Tokenize(address).Where(token => char.IsLetterOrDigit(token[0])));
    }
}
