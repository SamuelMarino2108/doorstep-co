using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using DoorstepCO.Core.Normalization;
using DoorstepCO.Core.Parsing;
using DoorstepCO.Core.Validation;

namespace DoorstepCO.Core;

/// <summary>
/// Parses free-text Bogotá addresses into structured components.
/// </summary>
public static class AddressParser
{
    private const int MinJoinedDigits = 4;
    private const int JoinedPlateFactor = 100;

    /// <summary>
    /// Tries to parse a free-text address such as "cll 59 # 80-12".
    /// </summary>
    /// <param name="input">The raw address text.</param>
    /// <param name="address">The parsed address, or <see langword="null"/> when parsing fails.</param>
    /// <returns><see langword="true"/> when the input was parsed; otherwise <see langword="false"/>.</returns>
    public static bool TryParse(string input, [NotNullWhen(true)] out Address? address)
    {
        if (Parse(input) is { UnrecognizedText.Length: 0, TextBefore.Length: 0 } outcome)
        {
            address = outcome.Address;
            return true;
        }

        address = null;
        return false;
    }

    /// <summary>
    /// Like <see cref="TryParse(string, out Address?)"/>, but tolerates unrecognized text around the address: it
    /// returns the recognized part and the normalized tokens that were left over, or <see langword="null"/> when
    /// the input has no address.
    /// </summary>
    internal static ParseOutcome? Parse(string input)
    {
        var tokens = AddressTokenizer.Tokenize(input, out var afterComma);
        return ParseFrom(tokens, afterComma, start: 0) ?? ParseAfterOtherText(tokens, afterComma);
    }

    /// <summary>
    /// Finds an address written after other text ("cc el roble calle 59 # 80-12"). The first road with a number
    /// decides: when it is incomplete, a later one is not taken for the address. Words such as "calle" inside a
    /// name ("conjunto calle real") have no number and are skipped.
    /// </summary>
    private static ParseOutcome? ParseAfterOtherText(IReadOnlyList<string> tokens, IReadOnlySet<int> afterComma)
    {
        for (var start = 0; start < tokens.Count; start++)
        {
            string? misspelled = null;
            if (!TryMatchRoadType(tokens, start, out _, ref misspelled))
            {
                continue;
            }

            if (start > 0 && ParseFrom(tokens, afterComma, start) is { Address.Road.Name: null } outcome)
            {
                return AddTextBefore(outcome, [.. tokens.Take(start)]);
            }

            var next = start + 1;
            SkipIf(tokens, ref next, PlateSeparatorKeywords.IsPlateSeparator);
            if (TryReadNumber(tokens, ref next, out _) || TryMatchRoadType(tokens, next, out _, ref misspelled))
            {
                return null;
            }
        }

        return null;
    }

    private static ParseOutcome AddTextBefore(ParseOutcome outcome, IReadOnlyList<string> before)
    {
        var stop = ComplementReader.ReadValid(before, 0, out var complements);
        return outcome with
        {
            Address = outcome.Address with { Complements = [.. complements, .. outcome.Address.Complements] },
            TextBefore = JoinWords(before.Skip(stop).Take(LocationSuffixStart(before, stop) - stop)),
            SurroundingText = JoinWords([.. before.Skip(stop), .. outcome.SurroundingText.Split(' ')]),
        };
    }

    private static string JoinWords(IEnumerable<string> tokens) =>
        string.Join(' ', tokens.Where(token => token.Length > 0 && char.IsLetterOrDigit(token[0])));

    private static ParseOutcome? ParseFrom(IReadOnlyList<string> tokens, IReadOnlySet<int> afterComma, int start)
    {
        var position = start;

        var quadrants = new List<(Quadrant Quadrant, bool WrittenOnRoad)>();

        string? misspelledRoadType = null;
        if (!TryReadRoadType(tokens, ref position, out var roadType, ref misspelledRoadType)
            || !TryReadRoad(tokens, ref position, ref roadType, quadrants, out var road))
        {
            return null;
        }

        ReadQuadrants(tokens, ref position, writtenOnRoad: true, quadrants);
        SkipSeparators(tokens, ref position);

        string? joinedPlate = null;
        if (!TryReadCrossAndPlate(tokens, afterComma, ref position, quadrants, out var cross, out var plateNumber)
            && !TryReadJoinedPlate(tokens, ref position, out cross, out plateNumber, out joinedPlate))
        {
            return null;
        }

        ReadQuadrants(tokens, ref position, writtenOnRoad: false, quadrants);

        var stop = ComplementReader.ReadValid(tokens, position, out var complements);

        if (!QuadrantAssignment.TryAssign(roadType, quadrants, out var roadQuadrant, out var crossQuadrant))
        {
            return null;
        }

        var unrecognizedText = UnrecognizedTail(tokens, stop);
        var address = new Address(
            roadType,
            road with { Quadrant = roadQuadrant },
            cross with { Quadrant = crossQuadrant },
            plateNumber)
        {
            Complements = complements,
        };
        return new ParseOutcome(
            address, unrecognizedText, misspelledRoadType, string.Join(' ', tokens.Skip(stop)))
        {
            JoinedPlate = joinedPlate,
        };
    }

    /// <summary>
    /// Reads "80-12". When there is no plate number, <paramref name="position"/> and
    /// <paramref name="quadrants"/> are left as they were.
    /// </summary>
    private static bool TryReadCrossAndPlate(
        IReadOnlyList<string> tokens,
        IReadOnlySet<int> afterComma,
        ref int position,
        List<(Quadrant Quadrant, bool WrittenOnRoad)> quadrants,
        [NotNullWhen(true)] out RoadNumber? cross,
        out int plateNumber)
    {
        var next = position;
        var quadrantCount = quadrants.Count;
        plateNumber = 0;
        if (TryReadRoadNumber(tokens, ref next, out cross))
        {
            ReadQuadrants(tokens, ref next, writtenOnRoad: false, quadrants);
            SkipIf(tokens, ref next, token => token == AddressTokenizer.Dash);
            if (!afterComma.Contains(next) && TryReadNumber(tokens, ref next, out plateNumber))
            {
                position = next;
                return true;
            }
        }

        quadrants.RemoveRange(quadrantCount, quadrants.Count - quadrantCount);
        return false;
    }

    /// <summary>
    /// Reads a crossing road and a plate number written together after a separator: "# 8012" is "# 80-12". Plates
    /// have two digits, and with four or more the number is too high to be only a road.
    /// </summary>
    private static bool TryReadJoinedPlate(
        IReadOnlyList<string> tokens,
        ref int position,
        [NotNullWhen(true)] out RoadNumber? cross,
        out int plateNumber,
        [NotNullWhen(true)] out string? joined)
    {
        cross = null;
        joined = null;
        plateNumber = 0;
        if (position >= tokens.Count
            || !PlateSeparatorKeywords.IsPlateSeparator(tokens[position - 1])
            || tokens[position].Length < MinJoinedDigits
            || !int.TryParse(tokens[position], NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            || number / JoinedPlateFactor > AddressLimits.MaxCalleNumber)
        {
            return false;
        }

        (var crossNumber, plateNumber) = Math.DivRem(number, JoinedPlateFactor);
        cross = new RoadNumber(crossNumber);
        joined = tokens[position];
        position++;
        return true;
    }

    /// <summary>
    /// Reads an input that names two roads but no plate number ("calle 100 con carrera 15", "calle 59 # 80"), or
    /// returns <see langword="null"/> when it does not. As in <see cref="Parse"/>, the first road with a number
    /// decides.
    /// </summary>
    internal static CrossingOutcome? ParseCrossing(string input)
    {
        var tokens = AddressTokenizer.Tokenize(input, out var afterComma);
        for (var start = 0; start < tokens.Count; start++)
        {
            string? misspelled = null;
            var position = start;
            if (!TryReadRoadType(tokens, ref position, out _, ref misspelled))
            {
                continue;
            }

            var outcome = ReadCrossing(tokens, afterComma, start);
            if (outcome is not null || TryReadNumber(tokens, ref position, out _))
            {
                return outcome;
            }
        }

        return null;
    }

    private static CrossingOutcome? ReadCrossing(
        IReadOnlyList<string> tokens, IReadOnlySet<int> afterComma, int start)
    {
        var quadrants = new List<(Quadrant Quadrant, bool WrittenOnRoad)>();
        var position = start;
        var roadTokens = TokensBeforeConnector(tokens, start);
        if (!TryReadNumberedRoad(
            roadTokens, ref position, quadrants, writtenOnRoad: true, out var roadType, out var road))
        {
            return null;
        }

        var isJoined = false;
        while (CrossingKeywords.IsConnector(tokens, position)
            || (position < tokens.Count && PlateSeparatorKeywords.IsPlateSeparator(tokens[position])))
        {
            isJoined = true;
            position++;
        }

        SkipIf(tokens, ref position, token => token == AddressTokenizer.Dash);

        RoadType? crossType = null;
        RoadNumber? cross;
        if (position < tokens.Count && RoadTypeKeywords.TryGetRoadType(tokens[position], out _))
        {
            var end = Enumerable.Range(position, tokens.Count - position)
                .FirstOrDefault(index => index > position && afterComma.Contains(index), tokens.Count);
            var crossTokens = TokensBeforeConnector([.. tokens.Take(end)], position);
            if (!TryReadNumberedRoad(
                crossTokens, ref position, quadrants, writtenOnRoad: false, out var type, out cross))
            {
                return null;
            }

            crossType = type;
        }
        else if (isJoined && TryReadRoadNumber(tokens, ref position, out cross))
        {
            ReadQuadrants(tokens, ref position, writtenOnRoad: false, quadrants);
        }
        else
        {
            return null;
        }

        return IsFollowedByPlate(tokens, position)
            || !QuadrantAssignment.TryAssign(roadType, quadrants, out var roadQuadrant, out var crossQuadrant)
                ? null
                : new CrossingOutcome(
                    new Address(
                        roadType,
                        road with { Quadrant = roadQuadrant },
                        cross with { Quadrant = crossQuadrant },
                        PlateNumber: 0),
                    crossType,
                    string.Join(' ', tokens.Take(start).Concat(tokens.Skip(position))));
    }

    /// <summary>
    /// Whether a number comes next. An address with a plate that could not be read is not just a crossing.
    /// </summary>
    private static bool IsFollowedByPlate(IReadOnlyList<string> tokens, int position)
    {
        SkipIf(tokens, ref position, token => token == AddressTokenizer.Dash);
        return position < tokens.Count
            && (char.IsAsciiDigit(tokens[position][0]) || PlateSeparatorKeywords.IsPlateSeparator(tokens[position]));
    }

    /// <summary>
    /// Returns the tokens up to the word that joins two roads, so it is not taken for part of a road name.
    /// </summary>
    private static List<string> TokensBeforeConnector(IReadOnlyList<string> tokens, int start) =>
        [.. tokens.TakeWhile((_, index) => index <= start || !CrossingKeywords.IsConnector(tokens, index))];

    /// <summary>
    /// Reads a road type, its number and its quadrants. Fails when the road has a name without a known number.
    /// </summary>
    private static bool TryReadNumberedRoad(
        IReadOnlyList<string> tokens,
        ref int position,
        List<(Quadrant Quadrant, bool WrittenOnRoad)> quadrants,
        bool writtenOnRoad,
        out RoadType roadType,
        [NotNullWhen(true)] out RoadNumber? road)
    {
        string? misspelled = null;
        road = null;
        if (!TryReadRoadType(tokens, ref position, out roadType, ref misspelled)
            || !TryReadRoad(tokens, ref position, ref roadType, quadrants, out road)
            || road.Name is not null)
        {
            return false;
        }

        ReadQuadrants(tokens, ref position, writtenOnRoad, quadrants);
        return true;
    }

    /// <summary>
    /// Reads an input made only of complements, with no road ("mz 4 casa 12"), or returns <see langword="null"/>
    /// when the input does not start with a complement.
    /// </summary>
    internal static (IReadOnlyList<Complement> Complements, string UnrecognizedText)? ParseComplements(string input)
    {
        var tokens = AddressTokenizer.Tokenize(input);
        var stop = ComplementReader.ReadValid(tokens, 0, out var complements);
        return complements.Count == 0 ? null : (complements, UnrecognizedTail(tokens, stop));
    }

    private static string UnrecognizedTail(IReadOnlyList<string> tokens, int stop) =>
        string.Join(' ', tokens.Skip(stop).Take(LocationSuffixStart(tokens, stop) - stop));

    private static int LocationSuffixStart(IReadOnlyList<string> tokens, int start)
    {
        for (var position = start; position < tokens.Count; position++)
        {
            if (LocationKeywords.IsLocationSuffix(tokens, position))
            {
                return position;
            }
        }

        return tokens.Count;
    }

    private static bool TryReadRoadType(
        IReadOnlyList<string> tokens, ref int position, out RoadType roadType, ref string? misspelled)
    {
        if (!TryMatchRoadType(tokens, position, out roadType, ref misspelled))
        {
            return false;
        }

        position++;
        var nextMisspelled = misspelled;
        while (TryMatchRoadType(tokens, position, out var next, ref nextMisspelled)
            && RoadTypeKeywords.TryCombine(roadType, next, out var combined))
        {
            roadType = combined;
            misspelled = nextMisspelled;
            position++;
        }

        SkipSeparatorBeforeRoadNumber(tokens, ref position);
        return true;
    }

    /// <summary>
    /// Skips the separator of "calle # 59 # 80-12". Only a number may follow it: a road is never named "no".
    /// </summary>
    private static void SkipSeparatorBeforeRoadNumber(IReadOnlyList<string> tokens, ref int position)
    {
        if (position + 1 < tokens.Count && char.IsAsciiDigit(tokens[position + 1][0]))
        {
            SkipIf(tokens, ref position, PlateSeparatorKeywords.IsPlateSeparator);
        }
    }

    /// <summary>
    /// Matches the token at <paramref name="position"/> to a road type, exactly or as a corrected typo. A typo
    /// sets <paramref name="misspelled"/> to the word as written.
    /// </summary>
    private static bool TryMatchRoadType(
        IReadOnlyList<string> tokens, int position, out RoadType roadType, ref string? misspelled)
    {
        roadType = default;
        if (position >= tokens.Count)
        {
            return false;
        }

        if (RoadTypeKeywords.TryGetRoadType(tokens[position], out roadType))
        {
            return true;
        }

        if (!RoadTypeKeywords.TryCorrectRoadType(tokens[position], out roadType))
        {
            return false;
        }

        misspelled = tokens[position];
        return true;
    }

    private static bool TryReadRoad(
        IReadOnlyList<string> tokens,
        ref int position,
        ref RoadType roadType,
        List<(Quadrant Quadrant, bool WrittenOnRoad)> quadrants,
        [NotNullWhen(true)] out RoadNumber? road)
    {
        if (TryReadRoadNumber(tokens, ref position, out road, isMainRoad: true))
        {
            return true;
        }

        if (!RoadTypeKeywords.CanBeNamed(roadType))
        {
            return TryReadOrdinalRoad(tokens, ref position, out road);
        }

        var name = ReadName(tokens, ref position);
        if (name.Length == 0)
        {
            return false;
        }

        if (!NamedAvenues.TryGetRoad(roadType, name, out var namedType, out var namedRoad))
        {
            road = new RoadNumber(0, Name: name.ToUpperInvariant());
            return true;
        }

        roadType = namedType;
        if (namedRoad.Quadrant is { } quadrant)
        {
            quadrants.Add((quadrant, WrittenOnRoad: true));
        }

        road = namedRoad with { Quadrant = null };
        return true;
    }

    private static bool TryReadOrdinalRoad(
        IReadOnlyList<string> tokens, ref int position, [NotNullWhen(true)] out RoadNumber? road)
    {
        road = null;
        if (position >= tokens.Count || !OrdinalKeywords.TryGetNumber(tokens[position], out var number))
        {
            return false;
        }

        position++;
        road = ReadModifiers(tokens, ref position, number, isMainRoad: true);
        return true;
    }

    /// <summary>
    /// Reads the name of a road designated by name. A quadrant word ends the name, except as its first word, where
    /// it is the name itself ("autopista sur", "autopista norte").
    /// </summary>
    private static string ReadName(IReadOnlyList<string> tokens, ref int position)
    {
        var words = new List<string>();
        while (position < tokens.Count && IsNameWord(tokens[position], isFirst: words.Count == 0))
        {
            words.Add(tokens[position]);
            position++;
        }

        return string.Join(' ', words);
    }

    private static bool IsNameWord(string token, bool isFirst) =>
        char.IsLetter(token[0])
        && !PlateSeparatorKeywords.IsPlateSeparator(token)
        && ((isFirst && token.Length > 1) || !IsQuadrantWord(token));

    private static bool IsQuadrantWord(string token) =>
        QuadrantKeywords.TryGetQuadrant(token, out _) || ImplicitQuadrantKeywords.IsImplicitQuadrant(token);

    private static bool TryReadRoadNumber(
        IReadOnlyList<string> tokens,
        ref int position,
        [NotNullWhen(true)] out RoadNumber? road,
        bool isMainRoad = false)
    {
        road = null;
        if (!TryReadNumber(tokens, ref position, out var number))
        {
            return false;
        }

        road = ReadModifiers(tokens, ref position, number, isMainRoad);
        return true;
    }

    /// <summary>
    /// Reads what follows a road number: an ordinal suffix, letters and "bis". On the main road the letters may
    /// be written after a dash ("calle 59-a"); elsewhere a dash separates the plate number.
    /// </summary>
    private static RoadNumber ReadModifiers(
        IReadOnlyList<string> tokens, ref int position, int number, bool isMainRoad)
    {
        SkipIf(tokens, ref position, OrdinalKeywords.IsOrdinalSuffix);
        if (isMainRoad
            && position + 1 < tokens.Count
            && tokens[position] == AddressTokenizer.Dash
            && RoadLetters.TryGetLetter(tokens[position + 1], out _))
        {
            position++;
        }

        var letter = ReadLetter(tokens, ref position);
        var isBis = position < tokens.Count && BisKeywords.IsBis(tokens[position]);
        char? bisLetter = null;
        if (isBis)
        {
            position++;
            bisLetter = ReadBisLetter(tokens, ref position);
        }

        return new RoadNumber(number, letter?[0], isBis, bisLetter)
        {
            SecondLetter = letter is { Length: > 1 } ? letter[1] : null,
        };
    }

    private static void ReadQuadrants(
        IReadOnlyList<string> tokens,
        ref int position,
        bool writtenOnRoad,
        List<(Quadrant Quadrant, bool WrittenOnRoad)> quadrants)
    {
        while (position < tokens.Count)
        {
            if (QuadrantKeywords.TryGetQuadrant(tokens[position], out var quadrant))
            {
                quadrants.Add((quadrant, writtenOnRoad));
            }
            else if (!ImplicitQuadrantKeywords.IsImplicitQuadrant(tokens[position]))
            {
                return;
            }

            position++;
        }
    }

    private static string? ReadLetter(IReadOnlyList<string> tokens, ref int position)
    {
        if (position < tokens.Count
            && RoadLetters.TryGetLetter(tokens[position], out var letter, allowN: IsFollowedByNonNumber(tokens, position)))
        {
            position++;
            return letter;
        }

        return null;
    }

    /// <summary>
    /// Whether the next token is one that never follows a plate separator, so an "n" can only be a road letter:
    /// "carrera 78n # 38-10", unlike "carrera 78 n 38-10".
    /// </summary>
    private static bool IsFollowedByNonNumber(IReadOnlyList<string> tokens, int position) =>
        position + 1 < tokens.Count
        && (tokens[position + 1] == AddressTokenizer.Dash
            || PlateSeparatorKeywords.IsPlateSeparator(tokens[position + 1])
            || BisKeywords.IsBis(tokens[position + 1])
            || IsQuadrantWord(tokens[position + 1]));

    private static char? ReadBisLetter(IReadOnlyList<string> tokens, ref int position)
    {
        if (position < tokens.Count
            && RoadLetters.TryGetLetter(tokens[position], out var letter)
            && letter.Length == 1)
        {
            position++;
            return letter[0];
        }

        return null;
    }

    private static bool TryReadNumber(IReadOnlyList<string> tokens, ref int position, out int number)
    {
        number = 0;
        if (position >= tokens.Count
            || !int.TryParse(tokens[position], NumberStyles.None, CultureInfo.InvariantCulture, out number))
        {
            return false;
        }

        position++;
        return true;
    }

    /// <summary>
    /// Skips what separates the road from the crossing road: "#", "-" or "#-".
    /// </summary>
    private static void SkipSeparators(IReadOnlyList<string> tokens, ref int position)
    {
        SkipIf(tokens, ref position, PlateSeparatorKeywords.IsPlateSeparator);
        SkipIf(tokens, ref position, token => token == AddressTokenizer.Dash);
    }

    private static void SkipIf(IReadOnlyList<string> tokens, ref int position, Func<string, bool> predicate)
    {
        if (position < tokens.Count && predicate(tokens[position]))
        {
            position++;
        }
    }
}
