namespace DoorstepCO.Core.Localities;

/// <summary>
/// An address left out of the list of verified addresses.
/// </summary>
/// <param name="Address">The raw address text.</param>
/// <param name="Reason">Why it was left out.</param>
public sealed record SkippedAddress(string Address, SkipReason Reason);
