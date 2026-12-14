namespace BinarySearch;

public static class Search
{
    // Look at every item in turn: O(n) time.
    public static int Linear(ReadOnlySpan<int> sorted, int target)
    {
        for (int i = 0; i < sorted.Length; i++)
            if (sorted[i] == target) return i;
        return -1;
    }

    // Halve the range on every look: O(log n) time.
    // The answer, if there is one, always stays in [lo, hi].
    public static int Binary(ReadOnlySpan<int> sorted, int target)
    {
        int lo = 0, hi = sorted.Length - 1;
        while (lo <= hi)
        {
            int mid = lo + (hi - lo) / 2;
            if (sorted[mid] == target) return mid;
            if (sorted[mid] < target) lo = mid + 1;
            else hi = mid - 1;
        }
        return -1;
    }
}
