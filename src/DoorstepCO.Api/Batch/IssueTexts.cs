using DoorstepCO.Core;

namespace DoorstepCO.Api.Batch;

/// <summary>
/// Text written in the PROBLEMAS column for each issue, in Spanish like the rest of the file. The web UI shows the
/// same texts.
/// </summary>
internal static class IssueTexts
{
    public static string For(AddressIssue issue) => issue.Code switch
    {
        IssueCode.Empty =>
            "La dirección está vacía.",
        IssueCode.Unparseable =>
            "No se reconoce como una dirección urbana (tipo de vía, número, cruce y placa).",
        IssueCode.RuralAddress =>
            "Parece una dirección rural (vereda, finca, km…) y no sigue la nomenclatura urbana.",
        IssueCode.UnrecognizedText =>
            $"No se reconoce un texto y se dejó al final: «{issue.Detail}».",
        IssueCode.TextBeforeAddress =>
            $"Hay un texto antes de la dirección y se dejó al final: «{issue.Detail}».",
        IssueCode.ZeroNumber =>
            "La vía, el cruce o la placa es 0.",
        IssueCode.PlateNumberOutOfRange =>
            "El número de placa es demasiado alto.",
        IssueCode.NamedRoad =>
            "La vía está escrita por su nombre y no se conoce su número oficial. Revisa que exista.",
        IssueCode.IncompleteComplement =>
            $"Falta el valor de un complemento o no se reconoce: «{issue.Detail}».",
        IssueCode.CorrectedTypo =>
            $"El tipo de vía parecía mal escrito y se corrigió: «{issue.Detail}».",
        IssueCode.RoadNumberOutOfRange =>
            "El número de la vía o del cruce es mayor que los de Bogotá (calle 245, carrera 160).",
        IssueCode.NonStandardAddress =>
            "No tiene vía, solo complementos, y no sigue la nomenclatura urbana.",
        IssueCode.DoubleLetterRoad =>
            "La vía o el cruce tiene dos letras, y en Bogotá no existen vías así. Revisa cuál es la correcta.",
        IssueCode.JoinedPlateNumber =>
            $"El cruce y la placa estaban pegados y se separaron: «{issue.Detail}».",
        _ => throw new ArgumentOutOfRangeException(nameof(issue), issue.Code, null),
    };
}
