namespace DoorstepCO.Core.Localities;

/// <summary>
/// Result of reviewing the locality of an address.
/// </summary>
/// <param name="Correction">
/// Locality to use instead of the written one, or <see langword="null"/> when the written one stands or the right
/// one is unknown.
/// </param>
/// <param name="Alert">One of <see cref="LocalityAlerts"/>, or <see langword="null"/> when there is none.</param>
public sealed record LocalityAssignment(Locality? Correction, string? Alert);
