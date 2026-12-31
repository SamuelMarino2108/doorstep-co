namespace DoorstepCO.Core.Parsing;

/// <summary>
/// Decides which road each written quadrant belongs to: "Sur" always qualifies the calle and "Este" always
/// qualifies the carrera, wherever it was written. When the road type does not tell (plain avenida), the
/// quadrant stays where it was written. Repeating a quadrant is allowed; two different quadrants on the
/// same road are not.
/// </summary>
internal static class QuadrantAssignment
{
    public static bool TryAssign(
        RoadType roadType,
        IEnumerable<(Quadrant Quadrant, bool WrittenOnRoad)> written,
        out Quadrant? roadQuadrant,
        out Quadrant? crossQuadrant)
    {
        roadQuadrant = null;
        crossQuadrant = null;

        foreach (var (quadrant, writtenOnRoad) in written)
        {
            if (BelongsToRoad(quadrant, roadType, writtenOnRoad))
            {
                if (roadQuadrant is { } existing && existing != quadrant)
                {
                    return false;
                }

                roadQuadrant = quadrant;
            }
            else
            {
                if (crossQuadrant is { } existing && existing != quadrant)
                {
                    return false;
                }

                crossQuadrant = quadrant;
            }
        }

        return true;
    }

    private static bool BelongsToRoad(Quadrant quadrant, RoadType roadType, bool writtenOnRoad)
    {
        var roadIsCalle = IsCalleLike(roadType);
        if (roadIsCalle is null)
        {
            return writtenOnRoad;
        }

        var quadrantQualifiesCalle = quadrant == Quadrant.Sur;
        return quadrantQualifiesCalle == roadIsCalle.Value;
    }

    /// <summary>
    /// Whether a road runs like a calle, or <see langword="null"/> when its type does not tell.
    /// </summary>
    public static bool? IsCalleLike(RoadType roadType) => roadType switch
    {
        RoadType.Calle or RoadType.Diagonal or RoadType.AvenidaCalle => true,
        RoadType.Carrera or RoadType.Transversal or RoadType.AvenidaCarrera => false,
        _ => null,
    };
}
