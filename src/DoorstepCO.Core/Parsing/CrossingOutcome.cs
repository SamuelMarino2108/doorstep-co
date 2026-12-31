namespace DoorstepCO.Core.Parsing;

/// <summary>
/// Result of parsing two roads that cross, written without a plate number.
/// </summary>
/// <param name="Address">The two roads, with 0 as the plate number.</param>
/// <param name="CrossType">Type of the crossing road, or <see langword="null"/> when it was not written.</param>
/// <param name="SurroundingText">Every normalized token around the crossing.</param>
internal sealed record CrossingOutcome(Address Address, RoadType? CrossType, string SurroundingText);
