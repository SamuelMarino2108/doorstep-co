using DoorstepCO.Core;

namespace DoorstepCO.Api.Batch;

/// <summary>
/// Normalizes the address of each row and reports its confidence and issues.
/// </summary>
internal static class NormalizeProcess
{
    private const string OutputSuffix = "-normalizada";
    private const string IssueSeparator = "; ";

    public static readonly BatchProcess Instance = new(
        OutputSuffix,
        [BatchColumns.AddressHeader],
        [BatchColumns.NormalizedHeader, BatchColumns.ConfidenceHeader, BatchColumns.IssuesHeader],
        cells => Evaluate(cells[0]));

    private static RowResult Evaluate(string address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return RowResult.Blank(cellCount: 3);
        }

        var result = AddressValidator.Validate(address);
        return new RowResult(
            [
                new(result.Normalized ?? string.Empty),
                new(string.Empty, result.Confidence),
                new(string.Join(IssueSeparator, result.Issues.Select(IssueTexts.For))),
            ],
            [.. result.Issues.Select(issue => issue.Code.ToString())]);
    }
}
