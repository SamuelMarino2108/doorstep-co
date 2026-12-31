namespace DoorstepCO.Api.Batch;

/// <summary>
/// How many rows of a batch file have the same finding.
/// </summary>
/// <param name="Name">The alert or the issue code.</param>
/// <param name="Count">Number of rows that have it.</param>
/// <param name="FirstRows">Numbers of the first of those rows, as shown in Excel.</param>
internal sealed record BatchFinding(string Name, int Count, IReadOnlyList<int> FirstRows);
