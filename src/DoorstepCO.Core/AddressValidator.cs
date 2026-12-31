using DoorstepCO.Core.Normalization;
using DoorstepCO.Core.Parsing;
using DoorstepCO.Core.Validation;

namespace DoorstepCO.Core;

/// <summary>
/// Validates free-text Bogotá addresses: parses and normalizes them, detects issues and scores how likely they
/// are deliverable as written.
/// </summary>
public static class AddressValidator
{
    /// <summary>
    /// Validates a free-text address such as "cll 59 # 80-12 apto 302".
    /// </summary>
    /// <param name="input">The raw address text.</param>
    /// <returns>The parsed and normalized address, its confidence score and the issues detected.</returns>
    public static ValidationResult Validate(string input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (string.IsNullOrWhiteSpace(input))
        {
            return Result(null, [Issue(IssueCode.Empty)]);
        }

        var issues = new List<AddressIssue>();
        if (AddressTokenizer.Tokenize(input).Any(RuralKeywords.IsRural))
        {
            issues.Add(Issue(IssueCode.RuralAddress));
        }

        if (AddressParser.Parse(input) is not { } outcome)
        {
            return ValidateWithoutRoad(input, issues);
        }

        var (address, unrecognizedText, misspelledRoadType, _) = outcome;

        if (misspelledRoadType is not null)
        {
            issues.Add(Issue(IssueCode.CorrectedTypo, misspelledRoadType));
        }

        if (outcome.JoinedPlate is { } joinedPlate)
        {
            issues.Add(Issue(IssueCode.JoinedPlateNumber, joinedPlate));
        }

        var remarks = AddUnrecognizedTextIssue(issues, unrecognizedText);
        if (outcome.TextBefore is { Length: > 0 } textBefore)
        {
            issues.Add(Issue(IssueCode.TextBeforeAddress, textBefore));
            remarks = remarks is null
                ? textBefore.ToUpperInvariant()
                : $"{textBefore.ToUpperInvariant()} {remarks}";
        }

        address = address with { Remarks = remarks };

        var roadIsZero = address.Road.Number == 0 && address.Road.Name is null;
        if (roadIsZero || address.Cross.Number == 0 || address.PlateNumber == 0)
        {
            issues.Add(Issue(IssueCode.ZeroNumber));
        }

        if (AddressLimits.IsRoadNumberOutOfRange(address))
        {
            issues.Add(Issue(IssueCode.RoadNumberOutOfRange));
        }

        if (address.Road.SecondLetter is not null || address.Cross.SecondLetter is not null)
        {
            issues.Add(Issue(IssueCode.DoubleLetterRoad));
        }

        if (address.PlateNumber > AddressLimits.MaxPlateNumber)
        {
            issues.Add(Issue(IssueCode.PlateNumberOutOfRange));
        }

        if (address.Road.Name is not null)
        {
            issues.Add(Issue(IssueCode.NamedRoad));
        }

        return Result(address, issues);
    }

    /// <summary>
    /// Validates an input that is not an urban address: one made only of complements ("mz 4 casa 12") is kept as a
    /// non-standard address; anything else is unparseable.
    /// </summary>
    private static ValidationResult ValidateWithoutRoad(string input, List<AddressIssue> issues)
    {
        if (AddressParser.ParseComplements(input) is not { } parsed)
        {
            issues.Add(Issue(IssueCode.Unparseable));
            return Result(null, issues);
        }

        issues.Add(Issue(IssueCode.NonStandardAddress));
        var remarks = AddUnrecognizedTextIssue(issues, parsed.UnrecognizedText);
        return new ValidationResult(
            null,
            AddressFormatter.FormatComplements(parsed.Complements, remarks),
            IssuePenalties.ConfidenceFor(issues),
            issues);
    }

    /// <summary>
    /// Reports text left over after the address, if any, and returns it in uppercase to keep as remarks.
    /// </summary>
    private static string? AddUnrecognizedTextIssue(List<AddressIssue> issues, string unrecognizedText)
    {
        if (unrecognizedText.Length == 0)
        {
            return null;
        }

        var code = StartsWithComplementKeyword(unrecognizedText)
            ? IssueCode.IncompleteComplement
            : IssueCode.UnrecognizedText;
        issues.Add(Issue(code, unrecognizedText));
        return unrecognizedText.ToUpperInvariant();
    }

    private static bool StartsWithComplementKeyword(string text) =>
        ComplementKeywords.TryGetComplementType(text.Split(' ')[0], out _);

    private static AddressIssue Issue(IssueCode code) => new(code, IssueMessages.For(code));

    private static AddressIssue Issue(IssueCode code, string detail) =>
        new(code, IssueMessages.For(code, detail)) { Detail = detail };

    private static ValidationResult Result(Address? address, IReadOnlyList<AddressIssue> issues) =>
        new(
            address,
            address is null ? null : AddressFormatter.Format(address),
            IssuePenalties.ConfidenceFor(issues),
            issues);
}
