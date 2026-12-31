using DoorstepCO.Api.Batch;

namespace DoorstepCO.Api;

/// <summary>
/// Turns the expected failures of an endpoint into problem details with a code.
/// </summary>
internal static class ApiErrors
{
    private const string VerifiedFileUnavailable = "VerifiedFileUnavailable";

    public static IResult Handle(Func<IResult> action)
    {
        try
        {
            return action();
        }
        catch (Exception exception) when (ToProblem(exception) is { } problem)
        {
            return problem;
        }
    }

    public static async Task<IResult> HandleAsync(Func<Task<IResult>> action)
    {
        try
        {
            return await action();
        }
        catch (Exception exception) when (ToProblem(exception) is { } problem)
        {
            return problem;
        }
    }

    private static IResult? ToProblem(Exception exception) => exception switch
    {
        BatchFileException batch => Problem(
            batch.Message, StatusCodes.Status400BadRequest, batch.Error.ToString(), batch.Columns),
        BadHttpRequestException => null,
        InvalidDataException or IOException or UnauthorizedAccessException => Problem(
            exception.Message, StatusCodes.Status409Conflict, VerifiedFileUnavailable),
        _ => null,
    };

    private static IResult Problem(string detail, int statusCode, string code, IReadOnlyList<string>? columns = null) => Results.Problem(
        detail: detail,
        statusCode: statusCode,
        extensions: columns is { Count: > 0 }
            ? new Dictionary<string, object?> { ["code"] = code, ["columns"] = columns }
            : new Dictionary<string, object?> { ["code"] = code });
}
