using DoorstepCO.Api.Batch;
using DoorstepCO.Core.Localities;

namespace DoorstepCO.Api.Localities;

/// <summary>
/// Reviews the locality of each row and reports its correction and alert.
/// </summary>
internal static class LocalityProcess
{
    private const string OutputSuffix = "-localidades";

    public static BatchProcess Create(LocalityReviewer reviewer) => new(
        OutputSuffix,
        [BatchColumns.AddressHeader, BatchColumns.LocalityHeader],
        [BatchColumns.CorrectionHeader, BatchColumns.AlertsHeader],
        cells => Evaluate(reviewer, address: cells[0], locality: cells[1]))
    {
        Fallback = CreateWithoutLocality(reviewer),
    };

    /// <summary>
    /// For files without a locality column: adds it with the locality found. There is nothing to
    /// correct, so there is no correction column.
    /// </summary>
    private static BatchProcess CreateWithoutLocality(LocalityReviewer reviewer) => new(
        OutputSuffix,
        [BatchColumns.AddressHeader],
        [BatchColumns.LocalityHeader, BatchColumns.AlertsHeader],
        cells => Evaluate(reviewer, address: cells[0], locality: string.Empty));

    private static RowResult Evaluate(LocalityReviewer reviewer, string address, string locality)
    {
        if (string.IsNullOrWhiteSpace(address) && string.IsNullOrWhiteSpace(locality))
        {
            return RowResult.Blank(cellCount: 2);
        }

        var result = reviewer.Review(address, locality);
        return new RowResult(
            [
                new(result.Correction is { } correction ? LocalityNames.For(correction) : string.Empty),
                new(result.Alert ?? string.Empty),
            ],
            result.Alert is null ? [] : [result.Alert]);
    }
}
