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
    public static BatchOutput Process(byte[] content, BatchProcess process)
    {
        using var workbook = Open(content);
        var sheet = workbook.Worksheet(1);
        var headerRow = sheet.FirstRowUsed() ?? throw new BatchFileException(BatchError.EmptyFile);

        var headerCells = headerRow.CellsUsed().ToList();
        string[] headers = [.. headerCells.Select(cell => cell.GetFormattedString())];
        process = process.For(headers);
        var inputHeaders = process.FindInputs(headers);
        var inputColumns = inputHeaders
            .Select(index => headerCells[index].Address.ColumnNumber)
            .ToList();
        var firstResultColumn = sheet.LastColumnUsed()!.ColumnNumber() + 1;
        for (var i = 0; i < process.ResultHeaders.Count; i++)
        {
            var header = headerRow.Cell(firstResultColumn + i);
            header.Value = process.ResultHeaders[i];
            header.Style = headerCells[^1].Style;
        }

        var results = new List<(int Number, RowResult Result)>();
        var lastRow = sheet.LastRowUsed()!.RowNumber();
        for (var row = headerRow.RowNumber() + 1; row <= lastRow; row++)
        {
            var result = HasData(sheet.Row(row))
                ? process.Evaluate([.. inputColumns.Select(column => sheet.Cell(row, column).GetFormattedString())])
                : RowResult.Blank(process.ResultHeaders.Count);
            for (var i = 0; i < result.Cells.Count; i++)
            {
                SetIfNotEmpty(sheet, row, firstResultColumn + i, result.Cells[i]);
            }

            results.Add((row, result));
        }

        using var output = new MemoryStream();
        workbook.SaveAs(output);
        return new BatchOutput(output.ToArray(), BatchSummary.From(headers[inputHeaders[0]], results));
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

    /// <summary>
    /// Whether someone wrote something in the row. Formulas alone do not count: they are often copied below the data.
    /// </summary>
    private static bool HasData(IXLRow row) =>
        row.CellsUsed().Any(cell => !cell.HasFormula && !string.IsNullOrWhiteSpace(cell.GetFormattedString()));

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
