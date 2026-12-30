namespace DoorstepCO.Core.Localities;

/// <summary>
/// What importing some rows does to the list of verified addresses. Nothing is saved by computing it.
/// </summary>
/// <param name="Entries">The whole list after the import.</param>
/// <param name="Added">Addresses that were not in the list.</param>
/// <param name="Changed">Addresses whose locality changes.</param>
/// <param name="UnchangedCount">How many addresses were already in the list with the same locality.</param>
/// <param name="Skipped">Rows left out, with the reason.</param>
public sealed record VerifiedAddressImport(
    IReadOnlyList<VerifiedAddressEntry> Entries,
    IReadOnlyList<VerifiedAddressEntry> Added,
    IReadOnlyList<VerifiedAddressChange> Changed,
    int UnchangedCount,
    IReadOnlyList<SkippedAddress> Skipped)
{
    /// <summary>
    /// Computes the result of importing rows. Rows with a blank address are ignored.
    /// </summary>
    /// <param name="current">The current list.</param>
    /// <param name="rows">The rows to import.</param>
    /// <returns>The resulting list and what changes in it.</returns>
    public static VerifiedAddressImport Plan(
        IReadOnlyList<VerifiedAddressEntry> current, IEnumerable<VerifiedAddressRow> rows)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(rows);

        var skipped = new List<SkippedAddress>();
        var accepted = new List<VerifiedAddressEntry>();
        foreach (var row in rows.Where(row => !string.IsNullOrWhiteSpace(row.Address)))
        {
            if (!string.IsNullOrWhiteSpace(row.Alert))
            {
                skipped.Add(new(row.Address, SkipReason.PendingAlert));
            }
            else if (LocalityNames.TryParse(
                string.IsNullOrWhiteSpace(row.Correction) ? row.Locality : row.Correction, out var locality))
            {
                accepted.Add(new(row.Address.Trim(), locality));
            }
            else
            {
                skipped.Add(new(row.Address, SkipReason.UnknownLocality));
            }
        }

        var entries = current.ToList();
        var positions = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < entries.Count; i++)
        {
            positions[VerifiedAddresses.IdentityOf(entries[i].Address)] = i;
        }

        var added = new List<VerifiedAddressEntry>();
        var changed = new List<VerifiedAddressChange>();
        var unchangedCount = 0;
        foreach (var group in accepted.GroupBy(entry => VerifiedAddresses.IdentityOf(entry.Address)))
        {
            var entry = group.First();
            if (group.Any(other => other.Locality != entry.Locality))
            {
                skipped.AddRange(group.Select(
                    other => new SkippedAddress(other.Address, SkipReason.ConflictingLocalities)));
            }
            else if (!positions.TryGetValue(group.Key, out var position))
            {
                entries.Add(entry);
                added.Add(entry);
            }
            else if (entries[position].Locality == entry.Locality)
            {
                unchangedCount++;
            }
            else
            {
                changed.Add(new(entry.Address, entries[position].Locality, entry.Locality));
                entries[position] = entry;
            }
        }

        return new(entries, added, changed, unchangedCount, skipped);
    }
}
