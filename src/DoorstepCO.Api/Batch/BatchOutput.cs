namespace DoorstepCO.Api.Batch;

/// <summary>
/// Bytes of a processed file and the summary of its rows.
/// </summary>
/// <param name="Content">Bytes of the file.</param>
/// <param name="Summary">What was found in its rows.</param>
internal sealed record BatchOutput(byte[] Content, BatchSummary Summary);
