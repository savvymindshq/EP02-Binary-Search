# Binary Search

[![CI](https://github.com/savvymindshq/EP02-Binary-Search/actions/workflows/ci.yml/badge.svg)](https://github.com/savvymindshq/EP02-Binary-Search/actions/workflows/ci.yml)

Compare two solutions in seven languages using shared tests and benchmarks. This repository accompanies the Savvy Minds video [Still Scanning Sorted Data? Try Binary Search](https://youtu.be/2HGUWfuy3i8).

## The problem

Given a list of integers sorted in increasing order with no repeats, and a target value, return the index of the target, counting from `0`. If the target is not in the list, return `-1`.

| List | Target | Result |
| --- | ---: | --- |
| `[3, 9, 14, 21, 27, 35, 42, 50, 61, 77, 88]` | `50` | `7` |
| `[3, 9, 14, 21, 27, 35, 42, 50, 61, 77, 88]` | `40` | `-1`. The value falls between `35` and `42`. |
| `[]` | `5` | `-1`. An empty list contains nothing. |

## The solutions

| Approach | How it works | Time | Extra space |
| --- | --- | --- | --- |
| Linear scan | Check each item in turn until one equals the target. | O(n) worst case | O(1) |
| Binary search | Compare the target with the middle of the remaining range, then keep only the half that can still hold it. | O(log n) worst case | O(1) |

### Why the linear scan is practical for short lists

The scan needs no setup and works on any list, sorted or not. On the 11-item list above, finding `50` takes 8 looks and proving that `40` is missing takes 11.

If the target is near the end or missing, the scan reads every item. A list of 10,000,000 items can take 10,000,000 looks for one search. In the C# benchmark below, one search over 10,000,000 items took about 1.1 ms with the scan.

### Why binary search works

Because the list is sorted, one comparison with the middle item tells you which half can still hold the target. If the middle value is smaller than the target, everything to its left is smaller too, so the search continues to the right. If it is larger, the search continues to the left.

In `[3, 9, 14, 21, 27, 35, 42, 50, 61, 77, 88]` with target `50`, the search looks at `35`, then `61`, then `42`, then `50`: four looks instead of eight. For `40`, it looks at `35`, `61` and `42`, and then the range is empty, so the answer is `-1`.

The search keeps one rule: if the target is in the list, it lies between `lo` and `hi`. Each look either finds the target or removes the middle item and one half of the range. When `lo` passes `hi`, the range is empty, so the target is not in the list.

Each look halves the remaining range, so a list of `n` items needs at most `⌊log₂ n⌋ + 1` looks: 10 for 1,000 items, 20 for 1,000,000 and 24 for 10,000,000. In the C# benchmark below, one search over 10,000,000 items took about 25 ns.

The trade-off is that the list must already be sorted. Sorting takes O(n log n) time, so binary search pays off when the same sorted list is searched many times.

The middle is computed as `lo + (hi - lo) / 2`. With 32-bit `int` values, `(lo + hi) / 2` can exceed `int.MaxValue` and wrap to a negative index. The C# tests show this with `lo = 1,500,000,000` and `hi = 2,000,000,000`, and show that `checked` arithmetic throws an `OverflowException` instead.

.NET's built-in `MemoryExtensions.BinarySearch` returns the bitwise complement of the insertion point (`~index`) when the target is missing. This repository's search returns `-1`. The C# tests compare both on random lists.

## Run the tests

Run each command from the linked language folder. All seven implementations use the [shared test cases](cases/cases.json).

| Language | Test command |
| --- | --- |
| [C#](csharp/) (.NET 10) | `dotnet test -c Release` |
| [F#](fsharp/) (.NET 10) | `dotnet test -c Release` |
| [Go](go/) (1.24+) | `go test ./...` |
| [OCaml](ocaml/) (5.2+, Dune 3) | `dune test` |
| [Python](python/) (3.12+, uv) | `uv run pytest` |
| [Rust](rust/) (stable) | `cargo test` |
| [TypeScript](typescript/) (Node.js 24+) | `npm ci && npm test` |

## Comparing languages

Run the benchmark from the repository root with the toolchains above installed.

```sh
LANGS="csharp fsharp go ocaml pypy rust typescript" bench/run-all.sh
```

The runner writes `bench/results.csv` and `bench/results.json`. Omit `LANGS` to run every language, with Python on CPython. Use `LANGS=pypy` to measure Python on PyPy on its own.

The Python benchmark uses PyPy. Its just-in-time (JIT) compiler turns frequently executed Python code into machine code as it runs. The warm-up gives PyPy time to optimize the solver before measurement, as it does for .NET and Node.js.

Each implementation reads the same inputs: a sorted list of even numbers and 64 targets drawn with a fixed seed, all present in the list. One timed call answers all 64 targets. No implementation uses a built-in search in the timed code. The runner checks the answers, warms up each case, and reports the median across repeated calls. Timings cover the solver call, excluding process startup and input loading.

For fresh-process measurements, where each language, approach and size runs alone in a new process, see [fresh_run.py](bench/fresh_run.py). It produced the results below.

```sh
python3 bench/fresh_run.py bench/out/fresh
```

### Benchmark results

Results from `bench/fresh_run.py` on an Apple M3 Ultra with macOS 27.2.1. The PyPy measurements use the same inputs and timing protocol as the other rows. Values are the lowest median of three rounds, in microseconds per call of 64 searches.

| Language and runtime | Linear · 1,000 | Linear · 1,000,000 | Binary · 1,000 | Binary · 1,000,000 |
| --- | ---: | ---: | ---: | ---: |
| C# (.NET 10.0.15) | 9.875 | 8,938.250 | 0.500 | 1.250 |
| F# (.NET 10.0.15) | 10.459 | 8,956.333 | 0.708 | 1.583 |
| Go 1.27.4 | 10.291 | 9,026.334 | 0.583 | 1.333 |
| OCaml 5.5.2 | 29.250 | 26,603.958 | 1.000 | 2.583 |
| Python (PyPy 8.0.0, Python 3.12.14) | 28.500 | 24,667.083 | 3.417 | 4.750 |
| Rust 1.95.0 | 10.541 | 9,108.583 | 0.500 | 2.000 |
| TypeScript (Node.js 26.5.0) | 13.000 | 22,381.125 | 1.959 | 5.750 |

The macOS timer ticks in steps of about 42 ns, so the binary-search values at 1,000 items are coarse.

### C# results

The C# project also has a [BenchmarkDotNet](https://benchmarkdotnet.org/) benchmark that measures one search at sizes from 1,000 to 10,000,000 items. Run it from the [csharp](csharp/) folder.

```sh
dotnet run -c Release --project bench/BinarySearch.Bench -- --filter '*'
```

Results with BenchmarkDotNet 0.15.8 and .NET 10.0.15 on the same machine. Values are mean nanoseconds per search, averaged over 64 targets that are all present.

| Method | 1,000 | 10,000 | 100,000 | 1,000,000 | 10,000,000 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Linear scan | 119.169 | 1,136.318 | 11,280.111 | 112,672.425 | 1,124,629.990 |
| Binary search | 7.263 | 10.964 | 15.247 | 19.446 | 25.049 |
| Built-in `BinarySearch` | 10.729 | 14.568 | 18.798 | 22.465 | 26.524 |

## Licence

[MIT](LICENSE)
