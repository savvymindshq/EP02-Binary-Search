using System.Text.Json;
using System.Text.Json.Nodes;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Exporters.Json;
using Perfolizer.Horology;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using BinarySearch;

// Three modes, all with -c Release:
//   cross <inputs-dir> <out.json>  same inputs and protocol as the
//                                  other languages (bench/run-all.sh)
//   trace <out-dir>                look counts and the example trace
//   [BenchmarkDotNet arguments]    the C# timing curve for the video
switch (args)
{
    case ["cross", var inputs, var output]:
        Cross.Run(inputs, output);
        return;
    case ["trace", var dir]:
        Trace.Write(dir);
        return;
}
// A long warm-up (40 iterations of about 0.1 s, or 40 calls for the
// slowest sizes) so every size is timed on .NET's optimized tier.
// With a short warm-up the slowest sizes made too few calls to leave
// the first, quickly compiled tier, and their times jumped around.
var job = Job.Default
    .WithLaunchCount(1)
    .WithWarmupCount(40)
    .WithIterationTime(TimeInterval.FromMilliseconds(100))
    .WithIterationCount(15);
var config = DefaultConfig.Instance
    .AddJob(job)
    .AddExporter(JsonExporter.Full);
BenchmarkSwitcher.FromAssembly(typeof(Queries).Assembly)
    .Run(args, config);

static class Input
{
    // n distinct even numbers in order: 0, 2, 4, ...
    public static int[] Sorted(int n)
    {
        var a = new int[n];
        for (int k = 0; k < n; k++) a[k] = 2 * k;
        return a;
    }
}

// Each invocation answers 64 random queries that are all present,
// so the linear scan reads about half the list on average.
[MemoryDiagnoser]
public class Queries
{
    const int Q = 64;
    int[] sorted = [];
    int[] targets = [];

    [Params(1_000, 10_000, 100_000, 1_000_000, 10_000_000)]
    public int N;

    [GlobalSetup]
    public void Setup()
    {
        sorted = Input.Sorted(N);
        var rng = new Random(42);
        targets = [.. Enumerable.Range(0, Q).Select(_ => 2 * rng.Next(N))];
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = Q)]
    public int Linear()
    {
        int sum = 0;
        foreach (int t in targets) sum += Search.Linear(sorted, t);
        return sum;
    }

    [Benchmark(OperationsPerInvoke = Q)]
    public int Binary()
    {
        int sum = 0;
        foreach (int t in targets) sum += Search.Binary(sorted, t);
        return sum;
    }

    [Benchmark(OperationsPerInvoke = Q)]
    public int BuiltIn()
    {
        int sum = 0;
        foreach (int t in targets) sum += sorted.AsSpan().BinarySearch(t);
        return sum;
    }
}

static class Trace
{
    static readonly JsonSerializerOptions Indented =
        new() { WriteIndented = true };

    public static void Write(string dir)
    {
        int[] ex = [3, 9, 14, 21, 27, 35, 42, 50, 61, 77, 88];
        var steps = new List<object>();
        foreach (int target in new[] { 50, 40 })
        {
            int lo = 0, hi = ex.Length - 1;
            var looks = new List<object>();
            while (lo <= hi)
            {
                int mid = lo + (hi - lo) / 2;
                string move = ex[mid] == target ? "found"
                    : ex[mid] < target ? "go right" : "go left";
                looks.Add(new { lo, hi, mid, value = ex[mid], move });
                if (move == "found") break;
                if (move == "go right") lo = mid + 1; else hi = mid - 1;
            }
            steps.Add(new
            {
                target, looks,
                binary = Search.Binary(ex, target),
                linearLooks = LinearLooks(ex, target),
            });
        }

        // Worst cases: linear reads all n for a missing target past the
        // end; binary's worst over every hit and every gap is measured.
        var work = new List<object>();
        foreach (int n in new[] { 1_000, 10_000, 100_000, 1_000_000,
                                  10_000_000 })
        {
            int[] a = Input.Sorted(n);
            int worst = 0;
            for (int t = -1; t <= 2 * n; t++)
                worst = Math.Max(worst, BinaryLooks(a, t));
            int bound = (int)Math.Floor(Math.Log2(n)) + 1;
            if (worst != bound || LinearLooks(a, 2 * n) != n)
                throw new InvalidOperationException($"check failed at {n}");
            work.Add(new { n, linearWorstLooks = n,
                           binaryWorstLooks = worst, log2Bound = bound });
        }

        var json = JsonSerializer.Serialize(
            new { list = ex, steps, work }, Indented);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "trace.json"), json);
        Console.WriteLine(json);
    }

    static int LinearLooks(int[] a, int target)
    {
        int looks = 0;
        foreach (int x in a)
        {
            looks++;
            if (x == target) break;
        }
        return looks;
    }

    static int BinaryLooks(int[] a, int target)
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

static class Cross
{
    public static void Run(string dir, string outPath)
    {
        using var manifest = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(dir, "manifest.json")));
        var root = manifest.RootElement;
        var rows = new JsonArray();
        foreach (var approach in root.GetProperty("sizes").EnumerateObject())
        {
            foreach (var size in approach.Value.EnumerateArray())
            {
                int n = size.GetInt32();
                var file = root.GetProperty("files")
                    .GetProperty(n.ToString()).GetString()!;
                using var input = JsonDocument.Parse(
                    File.ReadAllText(Path.Combine(dir, file)));
                var e = input.RootElement;
                int[] sorted = e.GetProperty("sorted").Deserialize<int[]>()!;
                int[] queries = e.GetProperty("queries").Deserialize<int[]>()!;
                int[] want = e.GetProperty("expected").Deserialize<int[]>()!;

                Func<int[], int, int> f = approach.Name switch
                {
                    "linear" => (a, t) => Search.Linear(a, t),
                    "binary" => (a, t) => Search.Binary(a, t),
                    _ => throw new ArgumentException(approach.Name),
                };
                for (int q = 0; q < queries.Length; q++)
                    if (f(sorted, queries[q]) != want[q])
                        throw new InvalidOperationException($"wrong at {n}");
                long Call()
                {
                    long sum = 0;
                    foreach (int t in queries) sum += f(sorted, t);
                    return sum;
                }
                var stats = Harness.Measure(Call, root.GetProperty("protocol"));
                rows.Add(Harness.Row(approach.Name, n, stats));
                Console.WriteLine($"csharp {approach.Name,-8} n={n,9:N0} " +
                    $"median={stats.MedianNs,14:N0} ns runs={stats.Runs}");
            }
        }
        Harness.WriteResults(outPath, rows);
    }
}
