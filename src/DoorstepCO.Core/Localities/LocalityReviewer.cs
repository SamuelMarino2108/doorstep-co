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
    /// <returns>The correction, the alert and the postal code for the row.</returns>
    public LocalityAssignment Review(string? address, string? writtenLocality)
    {
        address ??= string.Empty;
        Locality? written = LocalityNames.TryParse(writtenLocality, out var parsed) ? parsed : null;

        if (address.Length > 0 && verified?.Find(address) is { } entry)
        {
            return Resolve(
                entry.Locality, written, alert: null, entry.PostalCode ?? FindPostalCode(address, entry.Locality));
        }

        var result = Locate(address, written, writtenLocality);
        return result is { Alert: null, PostalCode: { } code } && !IsPostalCodeOf(result.Correction, written, code)
            ? result with { Alert = LocalityAlerts.CheckPostalCode }
            : result;
    }

    private static bool IsPostalCodeOf(string? correction, Locality? written, string code) =>
        (LocalityNames.TryParse(correction, out var corrected) ? corrected : written) is { } locality
        && PostalCodes.IsIn(code, locality);

    /// <summary>
    /// Finds the postal code of a verified address that was saved without it, only when its plate has the
    /// verified locality.
    /// </summary>
    private string? FindPostalCode(string address, Locality locality) =>
        Locate(address, written: null, writtenLocality: null) is { Alert: null } found
        && found.Correction == LocalityNames.For(locality)
            ? found.PostalCode
            : null;

    private LocalityAssignment Locate(string address, Locality? written, string? writtenLocality)
    {
        var text = string.Join(' ', AddressTokenizer.Tokenize(address));
        var writtenPlace = string.Join(' ', AddressTokenizer.Tokenize(writtenLocality ?? string.Empty));
        IReadOnlyList<Locality> named = [.. LocalityNames.FindIn(text).Union(LocalityNames.FindIn(writtenPlace))];
        if (AddressParser.Parse(address) is not { } outcome)
        {
            if (AddressParser.ParseCrossing(address) is { } crossing
                && ReviewCrossing(crossing, written, writtenPlace, named) is { } reviewed)
            {
                return reviewed;
            }

            return MunicipalityKeywords.AppearIn(text) || MunicipalityKeywords.AppearIn(writtenPlace)
                ? ReviewElsewhere(text, writtenPlace) with { Alert = LocalityAlerts.IncompleteAddress }
                : Unlocated(named.Count == 1 ? named[0] : null, LocalityAlerts.IncompleteAddress);
        }

        if (MunicipalityKeywords.AppearIn(outcome.SurroundingText) || MunicipalityKeywords.AppearIn(writtenPlace))
        {
            return ReviewElsewhere(outcome.SurroundingText, writtenPlace);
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

    /// <summary>
    /// Reviews an address that is only two roads, from the plates at their crossing. Returns
    /// <see langword="null"/> when the crossing is unknown.
    /// </summary>
    private LocalityAssignment? ReviewCrossing(
        CrossingOutcome crossing, Locality? written, string writtenPlace, IReadOnlyList<Locality> named)
    {
        if (MunicipalityKeywords.AppearIn(crossing.SurroundingText) || MunicipalityKeywords.AppearIn(writtenPlace))
        {
            return ReviewElsewhere(crossing.SurroundingText, writtenPlace);
        }

        if (FindCrossing(crossing) is not var (key, plates))
        {
            return null;
        }

        var localities = plates
            .Where(plate => IsSameSide(plate, key))
            .GroupBy(plate => plate.Locality)
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key)
            .Select(group => group.Key)
            .ToList();
        if (localities.Count == 0)
        {
            return FindForgottenQuadrant(key, plates) is var (forgotten, forgottenCode)
                && named.All(locality => locality == forgotten)
                ? Resolve(forgotten, written, LocalityAlerts.CheckQuadrant, forgottenCode)
                : null;
        }

        if (written is { } value && !localities.Contains(value) && plates.Any(plate => plate.Locality == value))
        {
            return new(null, LocalityAlerts.CheckQuadrant);
        }

        var likeliest = written is { } known && localities.Contains(known) ? known : localities[0];
        if (LocalityNames.FindIn(crossing.SurroundingText).Any(locality => !localities.Contains(locality)))
        {
            return Found(likeliest, LocalityAlerts.LocalityMismatch, CodeIn(likeliest));
        }

        if (localities.Count == 1)
        {
            return Resolve(localities[0], written, alert: null, CodeIn(localities[0]));
        }

        if (named.Count == 1 && localities.Contains(named[0]))
        {
            return Resolve(named[0], written, LocalityAlerts.LocalityBoundary, CodeIn(named[0]));
        }

        return Resolve(likeliest, written, LocalityAlerts.LocalityBoundary, CodeIn(likeliest));

        string? CodeIn(Locality locality) =>
            SharedPostalCode(plates.Where(plate => IsSameSide(plate, key) && plate.Locality == locality));
    }

    /// <summary>
    /// Finds the plates along both roads of the only possible crossing that exists.
    /// </summary>
    private (AddressKey Key, IReadOnlyList<Plate> Plates)? FindCrossing(CrossingOutcome crossing)
    {
        var crossIsCalle = crossing.CrossType is { } type ? QuadrantAssignment.IsCalleLike(type) : null;
        var hasKnownReverse = crossing.CrossType is not (RoadType.Diagonal or RoadType.Transversal);
        var found = new List<(AddressKey Key, IReadOnlyList<Plate> Plates)>();
        foreach (var key in AddressKey.CandidatesFor(crossing.Address).Where(key => key.IsCalle != crossIsCalle))
        {
            var reversed = hasKnownReverse ? key.Reversed : null;
            IReadOnlyList<Plate> plates =
            [
                .. findPlates(key.Road, key.Cross),
                .. reversed is null ? [] : findPlates(reversed.Road, reversed.Cross),
            ];
            if (plates.Count > 0)
            {
                found.Add((key, plates));
            }
        }

        return found.Count == 1 ? found[0] : null;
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
            return Found(exact.Locality, LocalityAlerts.LocalityMismatch, exact.PostalCode);
        }

        if (exact.IsAmbiguous)
        {
            return Resolve(
                written ?? exact.Locality,
                written,
                LocalityAlerts.LocalityBoundary,
                written is null || written == exact.Locality ? exact.PostalCode : null);
        }

        var isReplaced = written is not null && written != exact.Locality;
        return Resolve(exact.Locality, written, isReplaced ? LocalityAlerts.DifferentLocality : null, exact.PostalCode);
    }

    private LocalityAssignment ReviewMissingPlate(
        AddressKey key, IReadOnlyList<Plate> plates, Locality? written, IReadOnlyList<Locality> named)
    {
        var otherVersions = plates
            .Where(plate => plate.Number == key.PlateNumber && KeepsQuadrants(plate, key))
            .ToList();
        if (otherVersions.Select(plate => plate.Locality).Distinct().Count() == 1)
        {
            return Resolve(
                otherVersions[0].Locality, written, LocalityAlerts.CheckQuadrant, SharedPostalCode(otherVersions));
        }

        if (FindNearest(plates.Where(plate => IsSameSide(plate, key)), key) is { } nearest)
        {
            return Resolve(nearest.Locality, written, LocalityAlerts.PlateNotFound, nearest.PostalCode);
        }

        return FindForgottenQuadrant(key, plates) is var (found, code) && named.All(locality => locality == found)
            ? Resolve(found, written, LocalityAlerts.CheckQuadrant, code)
            : ReviewUnknownBlock([key], named);
    }

    /// <summary>
    /// Finds the locality and postal code of a block that only exists with a Sur or Este that was not written.
    /// </summary>
    private static (Locality Locality, string? PostalCode)? FindForgottenQuadrant(
        AddressKey key, IReadOnlyList<Plate> plates)
    {
        var nearest = plates
            .Where(plate => KeepsQuadrants(plate, key))
            .GroupBy(plate => (plate.IsSouth, plate.IsEast))
            .Select(side => FindNearest(side, key)!)
            .ToList();
        return nearest.Select(plate => plate.Locality).Distinct().Count() == 1
            ? (nearest[0].Locality, SharedPostalCode(nearest))
            : null;
    }

    /// <summary>
    /// Returns the postal code that all the plates have, or <see langword="null"/> when they differ.
    /// </summary>
    private static string? SharedPostalCode(IEnumerable<Plate> plates)
    {
        var codes = plates.Select(plate => plate.PostalCode).Distinct().ToList();
        return codes.Count == 1 ? codes[0] : null;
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
        Unlocated(
            named.Count switch
            {
                0 => _estimator.Estimate(candidates),
                1 => named[0],
                _ => null,
            },
            LocalityAlerts.AddressNotFound);

    /// <summary>
    /// Reviews a row that names another municipality. Only Soacha is written back.
    /// </summary>
    private static LocalityAssignment ReviewElsewhere(string text, string writtenPlace) =>
        new(
            MunicipalityKeywords.IsSoachaIn(text) || MunicipalityKeywords.IsSoachaIn(writtenPlace)
                ? LocalityNames.Soacha
                : LocalityNames.Bogota,
            LocalityAlerts.OtherMunicipality);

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

    private static LocalityAssignment Resolve(
        Locality found, Locality? written, string? alert, string? postalCode) =>
        found == written
            ? _nothingToReview with { Alert = alert, PostalCode = postalCode }
            : Found(found, alert, postalCode);

    private static LocalityAssignment Found(Locality locality, string? alert, string? postalCode) =>
        new(LocalityNames.For(locality), alert, postalCode);

    /// <summary>
    /// The result of an address that is not located: its best known locality or, without one, only the city.
    /// </summary>
    private static LocalityAssignment Unlocated(Locality? locality, string alert) =>
        locality is { } known ? Found(known, alert, postalCode: null) : new(LocalityNames.Bogota, alert);
}
