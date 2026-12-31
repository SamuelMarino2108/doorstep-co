namespace DoorstepCO.Core.Localities;

/// <summary>
/// An address already in the list whose locality or postal code would change.
/// </summary>
/// <param name="Address">The raw address text.</param>
/// <param name="From">The locality in the list.</param>
/// <param name="To">The locality in the imported rows.</param>
/// <param name="FromPostalCode">The postal code in the list, if any.</param>
/// <param name="ToPostalCode">The postal code after the import, if any.</param>
public sealed record VerifiedAddressChange(
    string Address, Locality From, Locality To, string? FromPostalCode = null, string? ToPostalCode = null);
