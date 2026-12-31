namespace DoorstepCO.Api.Batch;

/// <summary>
/// Outcome of processing a row of a batch file.
/// </summary>
/// <param name="Cells">The appended cells, one per result header.</param>
/// <param name="Findings">What there is to review in the row, as counted in the summary.</param>
internal sealed record RowResult(IReadOnlyList<BatchCell> Cells, IReadOnlyList<string> Findings)
{
    /// <summary>
    /// Whether the row had nothing to process, so it is left out of the summary.
    /// </summary>
    public bool IsBlank { get; init; }

    /// <summary>
    /// Returns the result of a row with nothing to process.
    /// </summary>
    public static RowResult Blank(int cellCount) =>
        new([.. Enumerable.Repeat(new BatchCell(string.Empty), cellCount)], []) { IsBlank = true };
}
