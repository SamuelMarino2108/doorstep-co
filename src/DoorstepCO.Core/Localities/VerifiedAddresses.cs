using DoorstepCO.Core.Parsing;

namespace DoorstepCO.Core.Localities;

/// <summary>
/// Addresses whose locality was verified by a person, looked up regardless of how they are written.
/// </summary>
public sealed class VerifiedAddresses
{
    private readonly Dictionary<string, VerifiedAddressEntry> _entries = new(StringComparer.Ordinal);

    /// <summary>
    /// Initializes a new instance of the <see cref="VerifiedAddresses"/> class.
    /// </summary>
    /// <param name="entries">Addresses and their verified localities. The last one wins when repeated.</param>
    public VerifiedAddresses(IEnumerable<VerifiedAddressEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        foreach (var entry in entries)
        {
            _entries[IdentityOf(entry.Address)] = entry;
        }
    }

    /// <summary>
    /// Finds the verified entry of an address.
    /// </summary>
    /// <param name="address">The raw address text.</param>
    /// <returns>The verified entry, or <see langword="null"/> when the address is not in the list.</returns>
    public VerifiedAddressEntry? Find(string address) => _entries.GetValueOrDefault(IdentityOf(address));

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
