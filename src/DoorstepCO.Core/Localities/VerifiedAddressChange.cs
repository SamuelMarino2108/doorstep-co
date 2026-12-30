namespace DoorstepCO.Core.Localities;

/// <summary>
/// An address already in the list whose locality would change.
/// </summary>
/// <param name="Address">The raw address text.</param>
/// <param name="From">The locality in the list.</param>
/// <param name="To">The locality in the imported rows.</param>
public sealed record VerifiedAddressChange(string Address, Locality From, Locality To);
