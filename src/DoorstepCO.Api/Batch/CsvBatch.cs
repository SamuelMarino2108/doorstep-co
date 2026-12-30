using System.Globalization;
using System.Text;

namespace DoorstepCO.Api.Batch;

/// <summary>
/// Processes the rows of a CSV file.
/// </summary>
internal static class CsvBatch
{
    private const int Windows1252CodePage = 1252;
    private const string NumberFormat = "0.00";

    private static readonly UTF8Encoding _strictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private static readonly UTF8Encoding _utf8WithBom = new(encoderShouldEmitUTF8Identifier: true);

    /// <summary>
    /// Returns the file with the result columns appended, encoded as UTF-8 with BOM so Excel shows accents
    /// correctly. The delimiter of the original file is kept.
    /// </summary>
    public static byte[] Process(byte[] content, BatchProcess process)
    {
        var rows = ReadRows(content, out var delimiter);
        var header = rows[0];
        process = process.For(header);
        var inputColumns = BatchColumns.FindAll(header, process.InputHeaders);

        List<IReadOnlyList<string>> output = [[.. header, .. process.ResultHeaders]];
        foreach (var row in rows.Skip(1))
        {
            output.Add(IsBlank(row) ? row : ProcessRow(row, header.Count, inputColumns, process));
        }

        return Write(output, delimiter);
    }

    /// <summary>
    /// Reads every row, the header first.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<string>> ReadRows(byte[] content, out char delimiter)
    {
        var text = Decode(content);
        delimiter = CsvFormat.DetectDelimiter(text);
        var rows = CsvFormat.Parse(text, delimiter);
        return rows.Count > 0 ? rows : throw new BatchFileException(BatchError.EmptyFile);
    }

    public static byte[] Write(IEnumerable<IReadOnlyList<string>> rows, char delimiter) =>
        [.. _utf8WithBom.GetPreamble(), .. _utf8WithBom.GetBytes(CsvFormat.Write(rows, delimiter))];

    private static IReadOnlyList<string> ProcessRow(
        IReadOnlyList<string> row, int headerCount, IReadOnlyList<int> inputColumns, BatchProcess process)
    {
        var padding = Enumerable.Repeat(string.Empty, Math.Max(0, headerCount - row.Count));
        string[] cells = [.. row, .. padding];
        var results = process.Evaluate([.. inputColumns.Select(column => cells[column])]);
        return [.. cells, .. results.Select(FormatCell)];
    }

    private static string FormatCell(BatchCell cell) =>
        cell.Number?.ToString(NumberFormat, CultureInfo.InvariantCulture) ?? cell.Text;

    private static bool IsBlank(IReadOnlyList<string> row) => row.Count == 1 && row[0].Length == 0;

    private static string Decode(byte[] content)
    {
        var preamble = _utf8WithBom.Preamble;
        if (content.AsSpan().StartsWith(preamble))
        {
            return _utf8WithBom.GetString(content, preamble.Length, content.Length - preamble.Length);
        }

        try
        {
            return _strictUtf8.GetString(content);
        }
        catch (DecoderFallbackException)
        {
            return CodePagesEncodingProvider.Instance.GetEncoding(Windows1252CodePage)!.GetString(content);
        }
    }
}
