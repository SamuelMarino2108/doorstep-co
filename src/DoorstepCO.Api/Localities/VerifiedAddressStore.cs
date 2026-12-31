using DoorstepCO.Api.Batch;
using DoorstepCO.Core.Localities;

namespace DoorstepCO.Api.Localities;

/// <summary>
/// Keeps the verified addresses in a CSV file on this computer. The file is read on every use, so edits made in
/// Excel count right away.
/// </summary>
internal sealed class VerifiedAddressStore(string path)
{
    private const char Delimiter = ';';
    private const string BackupTimestampFormat = "yyyyMMdd-HHmmss-fff";

    private readonly object _lock = new();

    public IReadOnlyList<VerifiedAddressEntry> Load()
    {
        if (!File.Exists(path))
        {
            return [];
        }

        var rows = VerifiedAddressRows.Read(Path.GetFileName(path), ReadShared());
        return [.. rows.Select(row => LocalityNames.TryParse(row.Locality, out var locality)
            ? new VerifiedAddressEntry(
                row.Address, locality, string.IsNullOrWhiteSpace(row.PostalCode) ? null : row.PostalCode.Trim())
            : throw new InvalidDataException($"Unknown locality '{row.Locality}' in '{path}'."))];
    }

    /// <summary>
    /// Computes what importing the rows would do and, when confirmed, saves the resulting list.
    /// </summary>
    public VerifiedAddressImport Import(IEnumerable<VerifiedAddressRow> rows, bool confirm)
    {
        lock (_lock)
        {
            var import = VerifiedAddressImport.Plan(Load(), rows);
            if (confirm && (import.Added.Count > 0 || import.Changed.Count > 0))
            {
                Save(import.Entries);
            }

            return import;
        }
    }

    /// <summary>
    /// Replaces the file in one step, after keeping a dated copy of the previous one. Copies are never deleted.
    /// </summary>
    private void Save(IReadOnlyList<VerifiedAddressEntry> entries)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        if (File.Exists(path))
        {
            var timestamp = DateTime.Now.ToString(
                BackupTimestampFormat, System.Globalization.CultureInfo.InvariantCulture);
            File.Copy(path, Path.ChangeExtension(path, $"{timestamp}.bak.csv"));
        }

        IReadOnlyList<string>[] rows =
        [
            [BatchColumns.AddressHeader, BatchColumns.LocalityHeader, BatchColumns.PostalCodeHeader],
            .. entries.Select(entry => new[]
            {
                entry.Address, LocalityNames.For(entry.Locality), entry.PostalCode ?? string.Empty,
            }),
        ];
        var temporaryPath = path + ".tmp";
        File.WriteAllBytes(temporaryPath, CsvBatch.Write(rows, Delimiter));
        File.Move(temporaryPath, path, overwrite: true);
    }

    private byte[] ReadShared()
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var content = new MemoryStream();
        file.CopyTo(content);
        return content.ToArray();
    }
}
