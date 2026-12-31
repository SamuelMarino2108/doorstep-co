namespace DoorstepCO.Core.Localities;

/// <summary>
/// A row offered to the list of verified addresses.
/// </summary>
/// <param name="Address">The raw address text.</param>
/// <param name="Locality">The written locality.</param>
/// <param name="Correction">Locality that replaces the written one, if any.</param>
/// <param name="Alert">Alert still pending review, if any.</param>
/// <param name="PostalCode">Postal code, blank when it is not known.</param>
public sealed record VerifiedAddressRow(
    string Address, string Locality, string Correction = "", string Alert = "", string PostalCode = "");
