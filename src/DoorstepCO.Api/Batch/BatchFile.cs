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

    public static ProcessedFile Process(string fileName, byte[] content, BatchProcess process)
    {
        var extension = Path.GetExtension(fileName);
        var outputName = Path.GetFileNameWithoutExtension(fileName) + process.OutputSuffix + extension;

        if (string.Equals(extension, CsvExtension, StringComparison.OrdinalIgnoreCase))
        {
            return new ProcessedFile(CsvBatch.Process(content, process), CsvContentType, outputName);
        }

        if (string.Equals(extension, XlsxExtension, StringComparison.OrdinalIgnoreCase))
        {
            return new ProcessedFile(XlsxBatch.Process(content, process), XlsxContentType, outputName);
        }

        throw new BatchFileException(BatchError.UnsupportedFileType);
    }
}
