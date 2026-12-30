namespace DoorstepCO.Core.Normalization;

/// <summary>
/// Normalized keywords for the "bis" modifier, e.g. "bis" in "calle 59 bis # 80-12".
/// </summary>
internal static class BisKeywords
{
    private static readonly HashSet<string> _keywords = new(StringComparer.Ordinal)
    {
        "bis",
    };

    public static bool IsBis(string token) => _keywords.Contains(token);

    /// <summary>
    /// Splits a "bis" written together with the letter before it, the letter after it, or both: "abis", "bisc".
    /// </summary>
    public static bool TrySplit(string token, out IReadOnlyList<string> parts)
    {
        foreach (var keyword in _keywords)
        {
            var start = token.IndexOf(keyword, StringComparison.Ordinal);
            var end = start + keyword.Length;
            if (start is 0 or 1 && token.Length > keyword.Length && token.Length - end <= 1)
            {
                parts = [.. new[] { token[..start], keyword, token[end..] }.Where(part => part.Length > 0)];
                return true;
            }
        }

        parts = [];
        return false;
    }
}
