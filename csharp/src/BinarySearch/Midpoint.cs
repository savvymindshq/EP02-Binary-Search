namespace BinarySearch;

// The two ways to find the middle of [lo, hi], side by side.
public static class Midpoint
{
    // lo + hi can pass int.MaxValue and wrap to a negative number.
    public static int Naive(int lo, int hi) => (lo + hi) / 2;

    // The distance hi - lo always fits, so this cannot wrap.
    public static int Safe(int lo, int hi) => lo + (hi - lo) / 2;

    // checked(...) turns the silent wrap into an exception.
    public static int Checked(int lo, int hi) => checked(lo + hi) / 2;
}
