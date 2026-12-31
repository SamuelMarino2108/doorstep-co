namespace DoorstepCO.Api.Batch;

/// <summary>
/// Processes an uploaded file, choosing the format from its extension.
/// </summary>
internal static class BatchFile
{
    public const int MaxSizeInBytes = 10 * 1024 * 1024;

    private const string CsvExtension = ".csv";
    private const string XlsxExtension = ".xlsx";
    private const string CsvContentType = "text/csv";
    private const string XlsxContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>
    /// Reads the content of an uploaded file, or throws when it is too large.
    /// </summary>
    public static async Task<byte[]> ReadUploadAsync(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length > MaxSizeInBytes)
        {
            throw new BatchFileException(BatchError.FileTooLarge);
        }

        using var stream = new MemoryStream();
        await file.CopyToAsync(stream, cancellationToken);
        return stream.ToArray();
    }

    /// <summary>
    /// Reads every row of the file as text, the header first.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<string>> ReadRows(string fileName, byte[] content)
    {
        var extension = Path.GetExtension(fileName);
        if (string.Equals(extension, CsvExtension, StringComparison.OrdinalIgnoreCase))
        {
            return CsvBatch.ReadRows(content, out _);
        }

        return string.Equals(extension, XlsxExtension, StringComparison.OrdinalIgnoreCase)
            ? XlsxBatch.ReadRows(content)
            : throw new BatchFileException(BatchError.UnsupportedFileType);
    }

    public static ProcessedFile Process(string fileName, byte[] content, BatchProcess process)
    {
        var extension = Path.GetExtension(fileName);
        var outputName = Path.GetFileNameWithoutExtension(fileName) + process.OutputSuffix + extension;

        if (string.Equals(extension, CsvExtension, StringComparison.OrdinalIgnoreCase))
        {
            var output = CsvBatch.Process(content, process);
            return new ProcessedFile(output.Content, CsvContentType, outputName, output.Summary);
        }

        if (string.Equals(extension, XlsxExtension, StringComparison.OrdinalIgnoreCase))
        {
            var output = XlsxBatch.Process(content, process);
            return new ProcessedFile(output.Content, XlsxContentType, outputName, output.Summary);
        }

        throw new BatchFileException(BatchError.UnsupportedFileType);
    }
}
