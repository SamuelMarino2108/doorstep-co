using DoorstepCO.Api.Batch;
using DoorstepCO.Core.Localities;

namespace DoorstepCO.Api.Localities;

/// <summary>
/// Reads rows of verified addresses from a file: DIRECCION and LOCALIDAD, and the ARREGLO, ALERTAS and
/// CODIGO POSTAL columns of a file returned by the locality review, when present.
/// </summary>
internal static class VerifiedAddressRows
{
    public static IReadOnlyList<VerifiedAddressRow> Read(string fileName, byte[] content)
    {
        var rows = BatchFile.ReadRows(fileName, content);
        var header = rows[0];
        var required = BatchColumns.FindAll(header, [BatchColumns.AddressHeader, BatchColumns.LocalityHeader]);
        var correction = BatchColumns.Find(header, BatchColumns.CorrectionHeader);
        var alerts = BatchColumns.Find(header, BatchColumns.AlertsHeader);
        var postalCode = BatchColumns.Find(header, BatchColumns.PostalCodeHeader);

        return
        [
            .. rows.Skip(1)
                .Select(row => new VerifiedAddressRow(
                    CellAt(row, required[0]),
                    CellAt(row, required[1]),
                    CellAt(row, correction),
                    CellAt(row, alerts),
                    CellAt(row, postalCode)))
                .Where(row => !string.IsNullOrWhiteSpace(row.Address)),
        ];
    }

    private static string CellAt(IReadOnlyList<string> row, int column) =>
        column >= 0 && column < row.Count ? row[column] : string.Empty;
}
