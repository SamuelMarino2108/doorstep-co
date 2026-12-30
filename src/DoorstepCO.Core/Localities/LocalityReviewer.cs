using DoorstepCO.Core.Parsing;

namespace DoorstepCO.Core.Localities;

/// <summary>
/// Reviews the locality written next to an address against verified addresses and official plates.
/// </summary>
/// <param name="findPlates">
/// Returns every plate at the crossing of a road and a crossing road, written as in <see cref="AddressKey"/>,
/// with and without Sur and Este.
/// </param>
/// <param name="findBlocks">
/// Returns every block of a road, written as in <see cref="AddressKey"/>, with and without Sur and Este.
/// </param>
/// <param name="verified">Addresses that take precedence over the plates, if any.</param>
public sealed class LocalityReviewer(
    Func<string, string, IReadOnlyList<Plate>> findPlates,
    Func<string, IReadOnlyList<Block>> findBlocks,
    VerifiedAddresses? verified = null)
{
    private static readonly LocalityAssignment _nothingToReview = new(null, null);

    private readonly LocalityEstimator _estimator = new(findBlocks);

    /// <summary>
    /// Reviews one row. The first rule that applies wins.
    /// </summary>
    /// <param name="address">The raw address text.</param>
    /// <param name="writtenLocality">The written locality. "BOGOTA", blank and unknown names mean it is not known.</param>
    /// <returns>The correction and the alert for the row.</returns>
    public LocalityAssignment Review(string? address, string? writtenLocality)
    {
        address ??= string.Empty;
        Locality? written = LocalityNames.TryParse(writtenLocality, out var parsed) ? parsed : null;

        if (address.Length > 0 && verified?.Find(address) is { } verifiedLocality)
        {
            return Resolve(verifiedLocality, written, alert: null);
        }

        var text = string.Join(' ', AddressTokenizer.Tokenize(address));
        var writtenPlace = string.Join(' ', AddressTokenizer.Tokenize(writtenLocality ?? string.Empty));
        IReadOnlyList<Locality> named = [.. LocalityNames.FindIn(text).Union(LocalityNames.FindIn(writtenPlace))];
        if (AddressParser.Parse(address) is not { } outcome)
        {
            var isElsewhere = MunicipalityKeywords.AppearIn(text) || MunicipalityKeywords.AppearIn(writtenPlace);
            return new(named.Count == 1 && !isElsewhere ? named[0] : null, LocalityAlerts.IncompleteAddress);
        }

        if (MunicipalityKeywords.AppearIn(outcome.SurroundingText) || MunicipalityKeywords.AppearIn(writtenPlace))
        {
            return new(null, LocalityAlerts.OtherMunicipality);
        }

        var candidates = AddressKey.CandidatesFor(outcome.Address);
        if (FindBlock(candidates) is not var (key, plates))
        {
            return ReviewUnknownBlock(candidates, named);
        }

        var exact = plates.FirstOrDefault(plate => plate.Number == key.PlateNumber && IsSameSide(plate, key));
        return exact is null
            ? ReviewMissingPlate(key, plates, written, named)
            : ReviewPlate(exact, plates, written, LocalityNames.FindIn(outcome.SurroundingText));
    }

    private static LocalityAssignment ReviewPlate(
        Plate exact, IReadOnlyList<Plate> plates, Locality? written, IEnumerable<Locality> named)
    {
        if (written is not null
            && written != exact.Locality
            && plates.Any(plate => plate.Number == exact.Number && plate.Locality == written))
        {
            return new(null, LocalityAlerts.CheckQuadrant);
        }

        if (named.Any(locality => locality != exact.Locality))
        {
            return new(null, LocalityAlerts.LocalityMismatch);
        }

        if (exact.IsAmbiguous)
        {
            return new(written is null ? exact.Locality : null, LocalityAlerts.LocalityBoundary);
        }

        var isReplaced = written is not null && written != exact.Locality;
        return Resolve(exact.Locality, written, isReplaced ? LocalityAlerts.DifferentLocality : null);
    }

    private LocalityAssignment ReviewMissingPlate(
        AddressKey key, IReadOnlyList<Plate> plates, Locality? written, IReadOnlyList<Locality> named)
    {
        var otherVersions = plates
            .Where(plate => plate.Number == key.PlateNumber && KeepsQuadrants(plate, key))
            .Select(plate => plate.Locality)
            .Distinct()
            .ToList();
        if (otherVersions.Count == 1)
        {
            return Resolve(otherVersions[0], written, LocalityAlerts.CheckQuadrant);
        }

        if (FindNearest(plates.Where(plate => IsSameSide(plate, key)), key) is { } nearest)
        {
            return Resolve(nearest.Locality, written, LocalityAlerts.PlateNotFound);
        }

        return FindForgottenQuadrant(key, plates) is { } found && named.All(locality => locality == found)
            ? Resolve(found, written, LocalityAlerts.CheckQuadrant)
            : ReviewUnknownBlock([key], named);
    }

    /// <summary>
    /// Finds the locality of a block that only exists with a Sur or Este that was not written.
    /// </summary>
    private static Locality? FindForgottenQuadrant(AddressKey key, IReadOnlyList<Plate> plates)
    {
        var localities = plates
            .Where(plate => KeepsQuadrants(plate, key))
            .GroupBy(plate => (plate.IsSouth, plate.IsEast))
            .Select(side => FindNearest(side, key)!.Locality)
            .Distinct()
            .ToList();
        return localities.Count == 1 ? localities[0] : null;
    }

    /// <summary>
    /// Finds the closest plate, preferring those on the same side of the road (odd or even).
    /// </summary>
    private static Plate? FindNearest(IEnumerable<Plate> plates, AddressKey key) =>
        plates
            .OrderBy(plate => (plate.Number - key.PlateNumber) % 2 == 0 ? 0 : 1)
            .ThenBy(plate => Math.Abs(plate.Number - key.PlateNumber))
            .ThenBy(plate => plate.Number)
            .FirstOrDefault();

    /// <summary>
    /// Trusts the only locality that was written, in its column or in the address, and estimates it when there is
    /// none. It is returned even when it was already in its column: nothing else backs it, so it is worth showing.
    /// </summary>
    private LocalityAssignment ReviewUnknownBlock(
        IReadOnlyList<AddressKey> candidates, IReadOnlyList<Locality> named) =>
        new(
            named.Count switch
            {
                0 => _estimator.Estimate(candidates),
                1 => named[0],
                _ => null,
            },
            LocalityAlerts.AddressNotFound);

    /// <summary>
    /// Finds the plates of the only candidate that exists. When both a calle and a carrera do, the one that has
    /// the exact plate is chosen; if that does not settle it, the address is not found.
    /// </summary>
    private (AddressKey Key, IReadOnlyList<Plate> Plates)? FindBlock(IReadOnlyList<AddressKey> candidates)
    {
        var blocks = candidates
            .Select(key => (Key: key, Plates: findPlates(key.Road, key.Cross)))
            .Where(block => block.Plates.Count > 0)
            .ToList();
        if (blocks.Count > 1)
        {
            blocks = blocks
                .Where(block => block.Plates.Any(plate =>
                    plate.Number == block.Key.PlateNumber && IsSameSide(plate, block.Key)))
                .ToList();
        }

        return blocks.Count == 1 ? blocks[0] : null;
    }

    private static bool IsSameSide(Plate plate, AddressKey key) =>
        plate.IsSouth == key.IsSouth && plate.IsEast == key.IsEast;

    /// <summary>
    /// Whether the plate has every quadrant that was written. People often forget Sur or Este, but hardly ever
    /// make them up, so a plate without them is another address.
    /// </summary>
    private static bool KeepsQuadrants(Plate plate, AddressKey key) =>
        (plate.IsSouth || !key.IsSouth) && (plate.IsEast || !key.IsEast);

    private static LocalityAssignment Resolve(Locality found, Locality? written, string? alert) =>
        found == written ? _nothingToReview with { Alert = alert } : new(found, alert);
}
