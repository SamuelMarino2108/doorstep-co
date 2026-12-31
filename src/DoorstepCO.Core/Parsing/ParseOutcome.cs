namespace DoorstepCO.Core.Parsing;

/// <summary>
/// Result of parsing an address that may have unrecognized text around it.
/// </summary>
/// <param name="Address">The recognized part of the address.</param>
/// <param name="UnrecognizedText">The normalized tokens left over after the address, separated by spaces.</param>
/// <param name="MisspelledRoadType">
/// The road type word as written when it was a corrected typo ("carrerra"), or <see langword="null"/>.
/// </param>
/// <param name="SurroundingText">
/// Every normalized token around the address and its complements, including cities and departments.
/// </param>
internal sealed record ParseOutcome(
    Address Address, string UnrecognizedText, string? MisspelledRoadType, string SurroundingText)
{
    /// <summary>
    /// The normalized words before the address that were not recognized, separated by spaces.
    /// </summary>
    public string TextBefore { get; init; } = string.Empty;

    /// <summary>
    /// The digits as written when the crossing road and the plate number were together ("8012"), or
    /// <see langword="null"/>.
    /// </summary>
    public string? JoinedPlate { get; init; }
}
