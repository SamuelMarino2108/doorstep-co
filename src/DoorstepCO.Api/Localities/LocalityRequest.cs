namespace DoorstepCO.Api.Localities;

/// <summary>
/// An address and the locality written next to it.
/// </summary>
/// <param name="Address">The raw address text, e.g. "cll 59 # 80-12 apto 302".</param>
/// <param name="Locality">The written locality, or <see langword="null"/> when it is not known.</param>
public sealed record LocalityRequest(string? Address, string? Locality);
