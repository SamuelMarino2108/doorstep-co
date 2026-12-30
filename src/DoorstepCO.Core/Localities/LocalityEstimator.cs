using System.Globalization;

namespace DoorstepCO.Core.Localities;

/// <summary>
/// Estimates the locality of an address whose block is unknown, from the closest known block along its road or
/// along its crossing road. Roads are numbered in order, so the difference between numbers works as a distance.
/// </summary>
/// <param name="findBlocks">Returns every block of a road, written as in <see cref="AddressKey"/>.</param>
internal sealed class LocalityEstimator(Func<string, IReadOnlyList<Block>> findBlocks)
{
    /// <summary>
    /// Farther blocks are ignored: hiding real blocks showed that beyond this the estimate is right only about
    /// half of the time.
    /// </summary>
    private const double MaxDistance = 10;

    private const double LettersPerNumber = 30;
    private const double BisStep = 0.5 / LettersPerNumber;

    /// <summary>
    /// Returns the estimated locality, or <see langword="null"/> when there is nothing close enough or the
    /// possible roads of the address disagree.
    /// </summary>
    public Locality? Estimate(IReadOnlyList<AddressKey> candidates)
    {
        var localities = candidates.Select(Estimate).OfType<Locality>().Distinct().ToList();
        return localities.Count == 1 ? localities[0] : null;
    }

    private Locality? Estimate(AddressKey key)
    {
        var isCalle = key.IsCalle;
        var road = PositionOf(key.RoadDesignation, isCalle ? key.IsSouth : key.IsEast);
        var cross = PositionOf(key.Cross, isCalle ? key.IsEast : key.IsSouth);

        return AlongRoad(key.Road, isCalle, road, cross)
            .Concat(AlongRoad(key.CrossingRoad, !isCalle, cross, road))
            .Where(block => block.Distance <= MaxDistance)
            .OrderBy(block => block.Distance)
            .Select(block => (Locality?)block.Locality)
            .FirstOrDefault();
    }

    /// <summary>
    /// Measures how far the blocks of a road are from a point on it. Calle 5 and Calle 5 Sur are different roads,
    /// so only the blocks on the same side of the city count.
    /// </summary>
    private IEnumerable<(double Distance, Locality Locality)> AlongRoad(
        string road, bool isCalle, double roadPosition, double target) =>
        findBlocks(road)
            .Where(block => (isCalle ? block.IsSouth : block.IsEast) == double.IsNegative(roadPosition))
            .Select(block => (
                Math.Abs(PositionOf(block.Cross, isCalle ? block.IsEast : block.IsSouth) - target),
                block.Locality));

    /// <summary>
    /// Places a road on its axis: letters go between numbers, and Sur and Este go below zero.
    /// </summary>
    private static double PositionOf(string designation, bool isNegative)
    {
        var digits = designation.TakeWhile(char.IsAsciiDigit).Count();
        var suffix = designation[digits..];
        var isBis = suffix.Contains(AddressKey.Bis, StringComparison.Ordinal);
        var hasLetter = suffix.Length > 0 && !suffix.StartsWith(AddressKey.Bis, StringComparison.Ordinal);
        var position = int.Parse(designation[..digits], CultureInfo.InvariantCulture)
            + (hasLetter ? (suffix[0] - 'A' + 1) / LettersPerNumber : 0)
            + (isBis ? BisStep : 0);
        return isNegative ? -position : position;
    }
}
