using System.Globalization;

namespace PDFMerge;

internal sealed class PageSelection
{
    private readonly List<(int First, int Last)> _ranges = new();

    public int Count => _ranges.Sum(range => range.Last - range.First + 1);

    public IEnumerable<int> Pages => _ranges.SelectMany(range =>
        Enumerable.Range(range.First, range.Last - range.First + 1));

    public static PageSelection? Parse(string text, int pageCount, out string? error)
    {
        var ranges = new List<(int First, int Last)>();
        foreach (var token in text.Split(','))
        {
            var ends = token.Split('-', 2);
            if (!int.TryParse(ends[0].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var first) ||
                !int.TryParse(ends[^1].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var last))
            {
                error = "Enter pages or ranges, for example 2-4, 7.";
                return null;
            }

            if (first < 1 || last > pageCount || first > last)
            {
                error = $"Use pages 1 to {pageCount} with the smaller number first in each range.";
                return null;
            }

            ranges.Add((first, last));
        }

        // Combine overlaps without allocating an entry for every selected page.
        var selection = new PageSelection();
        foreach (var range in ranges.OrderBy(r => r.First))
        {
            var merged = selection._ranges;
            if (merged.Count == 0 || range.First > merged[^1].Last)
                merged.Add(range);
            else if (range.Last > merged[^1].Last)
                merged[^1] = (merged[^1].First, range.Last);
        }

        error = null;
        return selection;
    }
}
