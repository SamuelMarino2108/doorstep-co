namespace DoorstepCO.Core;

/// <summary>
/// A problem detected while validating an address.
/// </summary>
/// <param name="Code">Kind of problem.</param>
/// <param name="Message">Human-readable description of the problem.</param>
public sealed record AddressIssue(IssueCode Code, string Message)
{
    /// <summary>
    /// The text of the address that caused the problem, e.g. "frente al parque", or <see langword="null"/> when it
    /// is not about a specific text. It lets callers write their own message in another language.
    /// </summary>
    public string? Detail { get; init; }
}
