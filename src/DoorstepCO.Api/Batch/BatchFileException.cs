namespace DoorstepCO.Api.Batch;

/// <summary>
/// Thrown when an uploaded batch file cannot be processed.
/// </summary>
public sealed class BatchFileException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BatchFileException"/> class.
    /// </summary>
    /// <param name="error">Reason why the file cannot be processed.</param>
    /// <param name="columns">Columns of the file to choose from, when the error is about a column.</param>
    public BatchFileException(BatchError error, IReadOnlyList<string>? columns = null)
        : base(MessageFor(error))
    {
        Error = error;
        Columns = columns ?? [];
    }

    /// <summary>
    /// Reason why the file cannot be processed.
    /// </summary>
    public BatchError Error { get; }

    /// <summary>
    /// Columns of the file to choose from; empty when the error is not about a column.
    /// </summary>
    public IReadOnlyList<string> Columns { get; }

    private static string MessageFor(BatchError error) => error switch
    {
        BatchError.EmptyFile => "The file is empty.",
        BatchError.MissingAddressColumn => $"The file has no {BatchColumns.AddressHeader} column.",
        BatchError.AmbiguousAddressColumn => "Several columns could hold the address.",
        BatchError.MissingLocalityColumn => $"The file has no {BatchColumns.LocalityHeader} column.",
        BatchError.UnreadableFile => "The file could not be read as a spreadsheet.",
        BatchError.UnsupportedFileType => "Only .csv and .xlsx files are supported.",
        BatchError.FileTooLarge => $"The file is larger than {BatchFile.MaxSizeInBytes / (1024 * 1024)} MB.",
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, null),
    };
}
