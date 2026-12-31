namespace DoorstepCO.Core.Localities;

/// <summary>
/// Result of reviewing the locality of an address.
/// </summary>
/// <param name="Correction">
/// Name to use instead of the written locality, or <see langword="null"/> when the written one stands. It is the
/// name of a locality, <see cref="LocalityNames.Soacha"/>, or <see cref="LocalityNames.Bogota"/> when the locality
/// is not known. When the address cannot be located, it repeats the only locality written anywhere in the row.
/// </param>
/// <param name="Alert">One of <see cref="LocalityAlerts"/>, or <see langword="null"/> when there is none.</param>
/// <param name="PostalCode">
/// Postal code of the plate, the block or the crossing, or <see langword="null"/> when none of them is known.
/// </param>
public sealed record LocalityAssignment(string? Correction, string? Alert, string? PostalCode = null);
