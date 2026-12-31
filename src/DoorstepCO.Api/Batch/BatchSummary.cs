namespace DoorstepCO.Api.Batch;

/// <summary>
/// What was found in a batch file. It holds no text of the file other than the name of a column.
/// </summary>
/// <param name="AddressColumn">Name of the column the addresses were read from.</param>
/// <param name="Rows">Number of rows processed, without the blank ones.</param>
/// <param name="CleanRows">Number of rows with nothing to review.</param>
/// <param name="Findings">What there is to review, the most frequent first.</param>
internal sealed record BatchSummary(
    string AddressColumn, int Rows, int CleanRows, IReadOnlyList<BatchFinding> Findings)
{
    private const int MaxRowsPerFinding = 10;

    /// <summary>
    /// Summarizes the results of the rows of a file, each with its number.
    /// </summary>
    public static BatchSummary From(string addressColumn, IEnumerable<(int Number, RowResult Result)> rows)
    {
        var processed = rows.Where(row => !row.Result.IsBlank).ToList();
        return new BatchSummary(
            addressColumn,
            processed.Count,
            processed.Count(row => row.Result.Findings.Count == 0),
            [
                .. processed
                    .SelectMany(row => row.Result.Findings.Distinct().Select(name => (Name: name, row.Number)))
                    .GroupBy(finding => finding.Name, finding => finding.Number)
                    .OrderByDescending(group => group.Count())
                    .ThenBy(group => group.Key, StringComparer.Ordinal)
                    .Select(group => new BatchFinding(
                        group.Key, group.Count(), [.. group.Take(MaxRowsPerFinding)])),
            ]);
    }
}
