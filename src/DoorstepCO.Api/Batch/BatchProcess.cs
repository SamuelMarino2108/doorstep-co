namespace DoorstepCO.Api.Batch;

/// <summary>
/// What is done to each row of a batch file.
/// </summary>
/// <param name="OutputSuffix">Suffix added to the name of the file.</param>
/// <param name="InputHeaders">Columns the file must have.</param>
/// <param name="ResultHeaders">Columns appended to the file.</param>
/// <param name="Evaluate">
/// Computes the appended cells of a row, one per result header, from its input cells, one per input header.
/// </param>
internal sealed record BatchProcess(
    string OutputSuffix,
    IReadOnlyList<string> InputHeaders,
    IReadOnlyList<string> ResultHeaders,
    Func<IReadOnlyList<string>, IReadOnlyList<BatchCell>> Evaluate)
{
    /// <summary>
    /// What to do instead with a file that lacks one of the input columns, or <see langword="null"/> to reject it.
    /// </summary>
    public BatchProcess? Fallback { get; init; }

    /// <summary>
    /// Returns the process that fits the columns of a file: this one or its fallback.
    /// </summary>
    public BatchProcess For(IReadOnlyList<string> headers) =>
        Fallback is not null && InputHeaders.Any(name => BatchColumns.Find(headers, name) < 0)
            ? Fallback.For(headers)
            : this;
}
