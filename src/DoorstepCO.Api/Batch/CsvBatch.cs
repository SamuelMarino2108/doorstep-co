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
    public static BatchOutput Process(byte[] content, BatchProcess process)
    {
        var rows = ReadRows(content, out var delimiter);
        var header = rows[0];
        process = process.For(header);
        var inputColumns = process.FindInputs(header);

        List<IReadOnlyList<string>> output = [[.. header, .. process.ResultHeaders]];
        var results = new List<(int Number, RowResult Result)>();
        for (var i = 1; i < rows.Count; i++)
        {
            if (IsBlank(rows[i]))
            {
                output.Add(rows[i]);
                continue;
            }

            string[] cells = [.. rows[i], .. Padding(header.Count - rows[i].Count)];
            var result = cells.All(string.IsNullOrWhiteSpace)
                ? RowResult.Blank(process.ResultHeaders.Count)
                : process.Evaluate([.. inputColumns.Select(column => cells[column])]);
            output.Add([.. cells, .. result.Cells.Select(FormatCell)]);
            results.Add((i + 1, result));
        }

        return new BatchOutput(Write(output, delimiter), BatchSummary.From(header[inputColumns[0]], results));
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

    private static IEnumerable<string> Padding(int count) => Enumerable.Repeat(string.Empty, Math.Max(0, count));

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
