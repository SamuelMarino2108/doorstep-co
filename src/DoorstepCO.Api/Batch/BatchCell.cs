namespace DoorstepCO.Api.Batch;

/// <summary>
/// Value of a cell added to a batch file.
/// </summary>
/// <param name="Text">Text of the cell; empty leaves the cell blank unless there is a number.</param>
/// <param name="Number">Number of the cell, written as a number in Excel files.</param>
internal readonly record struct BatchCell(string Text, double? Number = null);
