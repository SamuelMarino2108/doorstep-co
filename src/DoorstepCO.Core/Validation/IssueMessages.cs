namespace DoorstepCO.Core.Validation;

/// <summary>
/// Human-readable description of each <see cref="IssueCode"/>.
/// </summary>
internal static class IssueMessages
{
    public static string For(IssueCode code) => code switch
    {
        IssueCode.Empty => "The address is empty.",
        IssueCode.Unparseable => "The address could not be recognized as an urban address.",
        IssueCode.RuralAddress => "The address looks rural and does not follow the standard urban nomenclature.",
        IssueCode.UnrecognizedText => "Text after the address was not recognized and was kept as remarks.",
        IssueCode.TextBeforeAddress => "Text before the address was not recognized and was kept as remarks.",
        IssueCode.ZeroNumber => "The road, crossing road or plate number is 0.",
        IssueCode.PlateNumberOutOfRange => $"The plate number is greater than {AddressLimits.MaxPlateNumber}.",
        IssueCode.NamedRoad => "The main road is designated by a name that could not be matched to its standard number.",
        IssueCode.IncompleteComplement =>
            "A complement has no value or its value was not recognized; the text was kept as remarks.",
        IssueCode.CorrectedTypo => "The road type looked misspelled and was corrected.",
        IssueCode.RoadNumberOutOfRange =>
            $"The road or crossing road number is above Bogotá's limits (calle {AddressLimits.MaxCalleNumber}, "
            + $"carrera {AddressLimits.MaxCarreraNumber}).",
        IssueCode.DoubleLetterRoad => "The road or crossing road has two letters, and Bogotá has no such roads.",
        IssueCode.JoinedPlateNumber => "The crossing road and the plate number were written together and were split.",
        IssueCode.NonStandardAddress =>
            "The address has no road, only complements, and does not follow the standard urban nomenclature.",
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, null),
    };

    public static string For(IssueCode code, string detail) => $"{For(code)} \"{detail}\"";
}
