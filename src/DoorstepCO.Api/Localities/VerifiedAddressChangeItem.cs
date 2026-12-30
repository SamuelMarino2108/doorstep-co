namespace DoorstepCO.Api.Localities;

/// <summary>
/// A verified address whose locality changes, as reported by the API.
/// </summary>
/// <param name="Address">The raw address text.</param>
/// <param name="From">Name of the locality in the list.</param>
/// <param name="To">Name of the new locality.</param>
public sealed record VerifiedAddressChangeItem(string Address, string From, string To);
