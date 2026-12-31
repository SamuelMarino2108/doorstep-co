namespace DoorstepCO.Core.Localities;

/// <summary>
/// What importing some rows does to the list of verified addresses. Nothing is saved by computing it.
/// </summary>
/// <param name="Entries">The whole list after the import.</param>
/// <param name="Added">Addresses that were not in the list.</param>
/// <param name="Changed">Addresses whose locality or postal code changes.</param>
/// <param name="UnchangedCount">How many addresses were already in the list with the same data.</param>
/// <param name="Skipped">Rows left out, with the reason.</param>
public sealed record VerifiedAddressImport(
    IReadOnlyList<VerifiedAddressEntry> Entries,
    IReadOnlyList<VerifiedAddressEntry> Added,
    IReadOnlyList<VerifiedAddressChange> Changed,
    int UnchangedCount,
    IReadOnlyList<SkippedAddress> Skipped)
{
    /// <summary>
    /// Computes the result of importing rows. Rows with a blank address are ignored. A row without postal code
    /// keeps the one in the list, unless its locality changes.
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
            else if (!LocalityNames.TryParse(
                string.IsNullOrWhiteSpace(row.Correction) ? row.Locality : row.Correction, out var locality))
            {
                skipped.Add(new(row.Address, SkipReason.UnknownLocality));
            }
            else if (!string.IsNullOrWhiteSpace(row.PostalCode) && !PostalCodes.IsValid(row.PostalCode.Trim()))
            {
                skipped.Add(new(row.Address, SkipReason.InvalidPostalCode));
            }
            else
            {
                accepted.Add(new(
                    row.Address.Trim(),
                    locality,
                    string.IsNullOrWhiteSpace(row.PostalCode) ? null : row.PostalCode.Trim()));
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
            var codes = group.Select(other => other.PostalCode).OfType<string>().Distinct().ToList();
            if (group.Any(other => other.Locality != entry.Locality))
            {
                skipped.AddRange(group.Select(
                    other => new SkippedAddress(other.Address, SkipReason.ConflictingLocalities)));
            }
            else if (codes.Count > 1)
            {
                skipped.AddRange(group.Select(
                    other => new SkippedAddress(other.Address, SkipReason.ConflictingPostalCodes)));
            }
            else if (!positions.TryGetValue(group.Key, out var position))
            {
                entry = entry with { PostalCode = codes.SingleOrDefault() };
                entries.Add(entry);
                added.Add(entry);
            }
            else
            {
                var known = entries[position];
                var postalCode = codes.SingleOrDefault()
                    ?? (known.Locality == entry.Locality ? known.PostalCode : null);
                if (known.Locality == entry.Locality && known.PostalCode == postalCode)
                {
                    unchangedCount++;
                }
                else
                {
                    changed.Add(new(
                        entry.Address, known.Locality, entry.Locality, known.PostalCode, postalCode));
                    entries[position] = entry with { PostalCode = postalCode };
                }
            }
        }

        return new(entries, added, changed, unchangedCount, skipped);
    }
}
