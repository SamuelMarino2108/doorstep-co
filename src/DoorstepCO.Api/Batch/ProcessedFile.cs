namespace DoorstepCO.Api.Batch;

/// <summary>
/// A processed batch file, ready to be downloaded.
/// </summary>
/// <param name="Content">Bytes of the file.</param>
/// <param name="ContentType">Media type of the file.</param>
/// <param name="FileName">Suggested name for the download.</param>
/// <param name="Summary">What was found in its rows.</param>
internal sealed record ProcessedFile(byte[] Content, string ContentType, string FileName, BatchSummary Summary);
