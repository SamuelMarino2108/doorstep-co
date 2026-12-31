namespace DoorstepCO.Api.Localities;

/// <summary>
/// A verified address whose locality or postal code changes, as reported by the API.
/// </summary>
/// <param name="Address">The raw address text.</param>
/// <param name="From">Name of the locality in the list.</param>
/// <param name="To">Name of the new locality.</param>
/// <param name="FromPostalCode">Postal code in the list, or <see langword="null"/>.</param>
/// <param name="ToPostalCode">New postal code, or <see langword="null"/>.</param>
public sealed record VerifiedAddressChangeItem(
    string Address, string From, string To, string? FromPostalCode, string? ToPostalCode);
