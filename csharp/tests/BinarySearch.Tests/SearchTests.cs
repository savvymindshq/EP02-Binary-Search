using System.Text.Json;
using BinarySearch;

namespace BinarySearch.Tests;

public class SearchTests
{
    static readonly int[] Example = [3, 9, 14, 21, 27, 35, 42, 50, 61, 77, 88];

    record Case(string Name, int[] Sorted, int Target, int Expected);

    static List<Case> LoadCases()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "cases.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var opts = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        return doc.RootElement.GetProperty("cases")
            .Deserialize<List<Case>>(opts)!;
    }

    // Every case in cases/cases.json, for both approaches.
    public static TheoryData<string, string> SharedCases()
    {
        var data = new TheoryData<string, string>();
        foreach (var c in LoadCases())
            foreach (var a in new[] { "linear", "binary" })
                data.Add(a, c.Name);
        return data;
    }

    [Theory]
    [MemberData(nameof(SharedCases))]
    public void Shared_case(string approach, string name)
    {
        var c = LoadCases().Single(x => x.Name == name);
        int got = approach == "linear"
            ? Search.Linear(c.Sorted, c.Target)
            : Search.Binary(c.Sorted, c.Target);
        Assert.Equal(c.Expected, got);
    }

    [Fact]
    public void Every_length_and_every_target_up_to_64()
    {
        // Every list of 0..64 distinct even numbers, every target from
        // -1 to 2n+1 (all hits and every gap): binary agrees with linear.
        int cases = 0;
        for (int n = 0; n <= 64; n++)
        {
            int[] sorted = [.. Enumerable.Range(0, n).Select(k => 2 * k)];
            for (int t = -1; t <= 2 * n + 1; t++, cases++)
                Assert.Equal(Search.Linear(sorted, t),
                             Search.Binary(sorted, t));
        }
        Assert.Equal(4355, cases);
    }

    [Fact]
    public void Random_large_lists_agree_with_the_built_in()
    {
        // MemoryExtensions.BinarySearch returns ~insertionPoint when the
        // target is missing; ours returns -1. On hits both give the index.
        var rng = new Random(20261130);
        for (int k = 0; k < 200; k++)
        {
            int n = rng.Next(1, 100_000);
            var set = new SortedSet<int>();
            while (set.Count < n) set.Add(rng.Next(-1_000_000, 1_000_000));
            int[] sorted = [.. set];
            for (int q = 0; q < 50; q++)
            {
                int t = rng.Next(-1_000_001, 1_000_001);
                int builtIn = sorted.AsSpan().BinarySearch(t);
                int ours = Search.Binary(sorted, t);
                Assert.Equal(builtIn >= 0 ? builtIn : -1, ours);
            }
        }
    }

    [Fact]
    public void Built_in_returns_the_complement_of_the_insertion_point()
    {
        int builtIn = Example.AsSpan().BinarySearch(40);
        Assert.True(builtIn < 0);
        Assert.Equal(6, ~builtIn);    // 40 would go before 42, at 6
    }

    [Fact]
    public void Looks_never_exceed_floor_log2_n_plus_one()
    {
        foreach (int n in new[] { 1, 2, 3, 10, 1000, 1 << 16 })
        {
            int[] sorted = [.. Enumerable.Range(0, n).Select(k => 2 * k)];
            int bound = (int)Math.Floor(Math.Log2(n)) + 1;
            for (int t = -1; t <= 2 * n; t++)
                Assert.InRange(Looks(sorted, t), 1, bound);
        }
    }

    [Fact]
    public void Naive_midpoint_wraps_to_a_negative_index()
    {
        int lo = 1_500_000_000, hi = 2_000_000_000;
        Assert.Equal(-397_483_648, Midpoint.Naive(lo, hi));
        Assert.Equal(1_750_000_000, Midpoint.Safe(lo, hi));
        Assert.Throws<OverflowException>(() => Midpoint.Checked(lo, hi));
    }

    // Same loop as Search.Binary, counting how many items it reads.
    static int Looks(int[] a, int target)
    {
        int lo = 0, hi = a.Length - 1, looks = 0;
        while (lo <= hi)
        {
            int mid = lo + (hi - lo) / 2;
            looks++;
            if (a[mid] == target) break;
            if (a[mid] < target) lo = mid + 1; else hi = mid - 1;
        }
        return looks;
    }
}
