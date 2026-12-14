"""Write the benchmark inputs once, so every language times identical data.

    python3 bench/gen_inputs.py        -> bench/inputs/manifest.json + one JSON file per size

Each input is a sorted list of n distinct even numbers (0, 2, 4, ...) and 64 query
targets drawn with a fixed seed, all present in the list. One timed call answers all
64 queries, so the linear scan reads about half the list per query on average.
"""
import json
import random
from pathlib import Path

PROBLEM = "binary-search"
SEED = 20261130
QUERIES = 64
SIZES = {
    "linear": [1_000, 10_000, 100_000, 1_000_000],
    "binary": [1_000, 10_000, 100_000, 1_000_000, 4_000_000],
}
PROTOCOL = {
    "warmup": "repeat for at least 1.0 s and at least 2 calls, so JIT runtimes (.NET tiered compilation, V8, PyPy) reach optimized code before timing",
    "measure": "time each call; stop at (>= 5 runs and >= 0.5 s) or (>= 3 runs and >= 3.0 s) or 1000 runs",
    "warmup_min_calls": 2, "warmup_target_calls": 1_000_000_000, "warmup_max_s": 1.0,
    "min_runs": 5, "target_s": 0.5, "slow_min_runs": 3, "slow_total_s": 3.0, "max_runs": 1000,
    "unit": f"one call = {QUERIES} queries",
}
OUT = Path(__file__).resolve().parent / "inputs"


def make(n, rng):
    idx = [rng.randrange(n) for _ in range(QUERIES)]
    return {"n": n, "sorted": [2 * k for k in range(n)], "queries": [2 * i for i in idx], "expected": idx}


def main():
    OUT.mkdir(exist_ok=True)
    files = {}
    for n in sorted({n for sizes in SIZES.values() for n in sizes}):
        name = f"n-{n}.json"
        (OUT / name).write_text(json.dumps(make(n, random.Random(SEED + n)), separators=(",", ":")))
        files[str(n)] = name
    manifest = {"problem": PROBLEM, "seed": SEED, "queries_per_call": QUERIES, "sizes": SIZES,
                "files": files, "protocol": PROTOCOL}
    (OUT / "manifest.json").write_text(json.dumps(manifest, indent=1))
    print(f"wrote {len(files)} inputs to {OUT}")


if __name__ == "__main__":
    main()
