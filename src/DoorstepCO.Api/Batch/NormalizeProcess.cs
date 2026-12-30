using DoorstepCO.Core;

namespace DoorstepCO.Api.Batch;

/// <summary>
/// Normalizes the address of each row and reports its confidence and issues.
/// </summary>
internal static class NormalizeProcess
{
    private const string OutputSuffix = "-normalizada";
    private const string IssueSeparator = "; ";

    private static readonly BatchCell[] _blank = [new(string.Empty), new(string.Empty), new(string.Empty)];

    public static readonly BatchProcess Instance = new(
        OutputSuffix,
        [BatchColumns.AddressHeader],
        [BatchColumns.NormalizedHeader, BatchColumns.ConfidenceHeader, BatchColumns.IssuesHeader],
        cells => Evaluate(cells[0]));

    private static BatchCell[] Evaluate(string address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return _blank;
        }

        var result = AddressValidator.Validate(address);
        return
        [
            new(result.Normalized ?? string.Empty),
            new(string.Empty, result.Confidence),
            new(string.Join(IssueSeparator, result.Issues.Select(issue => issue.Message))),
        ];
    }
}
