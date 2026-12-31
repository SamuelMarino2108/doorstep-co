namespace DoorstepCO.Api.Batch;

/// <summary>
/// Reason why an uploaded batch file cannot be processed.
/// </summary>
public enum BatchError
{
    /// <summary>The file has no content or no header row.</summary>
    EmptyFile,

    /// <summary>The header row has no DIRECCION column.</summary>
    MissingAddressColumn,

    /// <summary>Several columns could hold the address and none is named DIRECCION.</summary>
    AmbiguousAddressColumn,

    /// <summary>The header row has no LOCALIDAD column.</summary>
    MissingLocalityColumn,

    /// <summary>The file could not be opened as a spreadsheet.</summary>
    UnreadableFile,

    /// <summary>The file is neither a .csv nor an .xlsx file.</summary>
    UnsupportedFileType,

    /// <summary>The file is larger than <see cref="BatchFile.MaxSizeInBytes"/>.</summary>
    FileTooLarge,
}
