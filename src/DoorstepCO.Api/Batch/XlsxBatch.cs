using ClosedXML.Excel;

namespace DoorstepCO.Api.Batch;

/// <summary>
/// Processes the rows of the first worksheet of an Excel (.xlsx) file.
/// </summary>
internal static class XlsxBatch
{
    /// <summary>
    /// Returns the workbook with the result columns appended to the right of the used range of its first
    /// worksheet. The first non-empty row is the header row; everything else in the workbook is kept.
    /// </summary>
    public static byte[] Process(byte[] content, BatchProcess process)
    {
        using var workbook = Open(content);
        var sheet = workbook.Worksheet(1);
        var headerRow = sheet.FirstRowUsed() ?? throw new BatchFileException(BatchError.EmptyFile);

        var headerCells = headerRow.CellsUsed().ToList();
        string[] headers = [.. headerCells.Select(cell => cell.GetFormattedString())];
        process = process.For(headers);
        var inputColumns = BatchColumns
            .FindAll(headers, process.InputHeaders)
            .Select(index => headerCells[index].Address.ColumnNumber)
            .ToList();
        var firstResultColumn = sheet.LastColumnUsed()!.ColumnNumber() + 1;
        for (var i = 0; i < process.ResultHeaders.Count; i++)
        {
            var header = headerRow.Cell(firstResultColumn + i);
            header.Value = process.ResultHeaders[i];
            header.Style = headerCells[^1].Style;
        }

        var lastRow = sheet.LastRowUsed()!.RowNumber();
        for (var row = headerRow.RowNumber() + 1; row <= lastRow; row++)
        {
            var results = process.Evaluate(
                [.. inputColumns.Select(column => sheet.Cell(row, column).GetFormattedString())]);
            for (var i = 0; i < results.Count; i++)
            {
                SetIfNotEmpty(sheet, row, firstResultColumn + i, results[i]);
            }
        }

        using var output = new MemoryStream();
        workbook.SaveAs(output);
        return output.ToArray();
    }

    /// <summary>
    /// Reads every row of the first worksheet as text, starting at the first non-empty one.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<string>> ReadRows(byte[] content)
    {
        using var workbook = Open(content);
        var range = workbook.Worksheet(1).RangeUsed() ?? throw new BatchFileException(BatchError.EmptyFile);
        return [.. range.Rows().Select(row => row.Cells().Select(cell => cell.GetFormattedString()).ToArray())];
    }

    private static void SetIfNotEmpty(IXLWorksheet sheet, int row, int column, BatchCell cell)
    {
        if (cell.Number is { } number)
        {
            sheet.Cell(row, column).Value = number;
        }
        else if (cell.Text.Length > 0)
        {
            sheet.Cell(row, column).Value = cell.Text;
        }
    }

    private static XLWorkbook Open(byte[] content)
    {
        try
        {
            return new XLWorkbook(new MemoryStream(content));
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            throw new BatchFileException(BatchError.UnreadableFile);
        }
    }
}
