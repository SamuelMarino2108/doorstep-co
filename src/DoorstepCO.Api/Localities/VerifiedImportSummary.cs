using DoorstepCO.Core.Localities;

namespace DoorstepCO.Api.Localities;

/// <summary>
/// What an import does, or did, to the list of verified addresses.
/// </summary>
/// <param name="Saved">Whether the import was confirmed; otherwise nothing was written.</param>
/// <param name="Added">Addresses that were not in the list.</param>
/// <param name="Changed">Addresses whose locality or postal code changes.</param>
/// <param name="UnchangedCount">How many addresses were already in the list.</param>
/// <param name="Skipped">Rows left out, with the reason.</param>
public sealed record VerifiedImportSummary(
    bool Saved,
    IReadOnlyList<VerifiedAddressItem> Added,
    IReadOnlyList<VerifiedAddressChangeItem> Changed,
    int UnchangedCount,
    IReadOnlyList<SkippedAddress> Skipped)
{
    internal static VerifiedImportSummary From(VerifiedAddressImport import, bool saved) => new(
        saved,
        [.. import.Added.Select(entry => new VerifiedAddressItem(
            entry.Address, LocalityNames.For(entry.Locality), entry.PostalCode))],
        [.. import.Changed.Select(change => new VerifiedAddressChangeItem(
            change.Address,
            LocalityNames.For(change.From),
            LocalityNames.For(change.To),
            change.FromPostalCode,
            change.ToPostalCode))],
        import.UnchangedCount,
        import.Skipped);
}
