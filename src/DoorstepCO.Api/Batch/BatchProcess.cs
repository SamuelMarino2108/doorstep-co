namespace DoorstepCO.Api.Batch;

/// <summary>
/// What is done to each row of a batch file.
/// </summary>
/// <param name="OutputSuffix">Suffix added to the name of the file.</param>
/// <param name="InputHeaders">Columns the file must have.</param>
/// <param name="ResultHeaders">Columns appended to the file.</param>
/// <param name="Evaluate">
/// Computes the result of a row from its input cells, one per input header.
/// </param>
internal sealed record BatchProcess(
    string OutputSuffix,
    IReadOnlyList<string> InputHeaders,
    IReadOnlyList<string> ResultHeaders,
    Func<IReadOnlyList<string>, RowResult> Evaluate)
{
    /// <summary>
    /// What to do instead with a file that lacks one of the input columns, or <see langword="null"/> to reject it.
    /// </summary>
    public BatchProcess? Fallback { get; init; }

    /// <summary>
    /// Name of the column to read the addresses from, or <see langword="null"/> to find it by its name.
    /// </summary>
    public string? AddressColumn { get; init; }

    /// <summary>
    /// Returns the process that fits the columns of a file: this one or its fallback.
    /// </summary>
    public BatchProcess For(IReadOnlyList<string> headers) =>
        Fallback is not null && InputHeaders.Any(name => BatchColumns.FindInput(headers, name, AddressColumn) < 0)
            ? (Fallback with { AddressColumn = AddressColumn }).For(headers)
            : this;

    /// <summary>
    /// Returns the position of each input column, or throws when one is missing.
    /// </summary>
    public IReadOnlyList<int> FindInputs(IReadOnlyList<string> headers) =>
        BatchColumns.FindAll(headers, InputHeaders, AddressColumn);
}
