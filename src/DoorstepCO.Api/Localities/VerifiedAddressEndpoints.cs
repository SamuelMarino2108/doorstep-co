using System.Globalization;
using DoorstepCO.Api.Batch;
using DoorstepCO.Core.Localities;

namespace DoorstepCO.Api.Localities;

/// <summary>
/// Endpoints to search and extend the verified addresses. They are mapped only where the list is enabled.
/// </summary>
internal static class VerifiedAddressEndpoints
{
    private const string Route = "/verified-addresses";
    private const string Tag = "Verified addresses";
    private const int MaxSearchResults = 100;

    public static void MapVerifiedAddresses(this WebApplication app, VerifiedAddressStore store)
    {
        app.MapGet(Route, (string? search) => ApiErrors.Handle(() => Results.Ok(Search(store, search))))
            .WithName("SearchVerifiedAddresses")
            .WithTags(Tag)
            .Produces<IEnumerable<VerifiedAddressItem>>();

        app.MapPost(Route, (VerifiedAddressRequest request, bool confirm = false) => ApiErrors.Handle(() =>
                Import(store, [ToRow(request)], confirm)))
            .WithName("AddVerifiedAddress")
            .WithTags(Tag)
            .WithDescription("Without confirm=true, only returns what would change.")
            .Produces<VerifiedImportSummary>();

        app.MapPost(Route + "/batch", (IFormFile file, CancellationToken cancellationToken, bool confirm = false) =>
                ApiErrors.HandleAsync(async () =>
                {
                    var content = await BatchFile.ReadUploadAsync(file, cancellationToken);
                    return Import(store, VerifiedAddressRows.Read(file.FileName, content), confirm);
                }))
            .WithName("AddVerifiedAddresses")
            .WithTags(Tag)
            .WithDescription("Upload a .csv or .xlsx file with DIRECCION, LOCALIDAD and, optionally, CODIGO POSTAL "
                + "columns. Rows with a text in ALERTAS are skipped. Without confirm=true, only returns what would change.")
            .DisableAntiforgery()
            .Produces<VerifiedImportSummary>()
            .ProducesProblem(StatusCodes.Status400BadRequest);
    }

    private static VerifiedAddressRow ToRow(VerifiedAddressRequest request) => new(
        request.Address ?? string.Empty,
        request.Locality ?? string.Empty,
        PostalCode: request.PostalCode ?? string.Empty);

    private static IResult Import(
        VerifiedAddressStore store, IReadOnlyList<VerifiedAddressRow> rows, bool confirm) =>
        Results.Ok(VerifiedImportSummary.From(store.Import(rows, confirm), confirm));

    private static List<VerifiedAddressItem> Search(VerifiedAddressStore store, string? search)
    {
        var entries = store.Load();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var identity = VerifiedAddresses.IdentityOf(search);
            entries =
            [
                .. entries.Where(entry =>
                    CultureInfo.InvariantCulture.CompareInfo.IndexOf(
                        entry.Address, search.Trim(), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0
                    || VerifiedAddresses.IdentityOf(entry.Address) == identity),
            ];
        }

        return entries
            .Take(MaxSearchResults)
            .Select(entry => new VerifiedAddressItem(
                entry.Address, LocalityNames.For(entry.Locality), entry.PostalCode))
            .ToList();
    }
}
