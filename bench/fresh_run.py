"""The Big O Bench timing rule as a runner: every (language, approach, size) runs ALONE in a FRESH process, warms up
on its own input for at least 200 calls and at least 2 s (so .NET, V8 and PyPy reach fully optimised code), and only
then is timed. Rounds are interleaved, and the reported value is the lowest median of the rounds.

    python3 bench/fresh_run.py <out-dir> [rounds=3]
Uses each language's ordinary bench program (the one bench/run-all.sh runs) with an input folder that holds exactly one
approach at one size (the other approach's size list is empty), so nothing else runs in that process. "python" is PyPy (series rule). Both approaches are timed at
the same sizes, so comparisons are like for like. Writes <out-dir>/runs.jsonl, results.json, results.csv, machine.json.
"""
import json
import os
import platform
import shutil
import subprocess
import sys
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent


def find_pypy():
    """PyPy from PATH, or the one uv installed (`uv python install pypy`)."""
    found = shutil.which("pypy3") or shutil.which("pypy")
    if found:
        return found
    try:
        return subprocess.run(["uv", "python", "find", "pypy"], capture_output=True, text=True, check=True).stdout.strip()
    except (OSError, subprocess.CalledProcessError):
        return "pypy3"


# Each tool comes from PATH unless PYPY_BIN, NODE_BIN or DOTNET_BIN names it.
PYPY = os.environ.get("PYPY_BIN") or find_pypy()
NODE = os.environ.get("NODE_BIN") or shutil.which("node") or "node"
DOTNET = os.environ.get("DOTNET_BIN") or shutil.which("dotnet") or "dotnet"
SIZES = [1_000, 1_000_000]
APPROACHES = ["linear", "binary"]
LANGS = os.environ.get("LANGS", "csharp fsharp ocaml rust go typescript python").split()
NAMES = {"csharp": "C#", "fsharp": "F#", "ocaml": "OCaml", "rust": "Rust", "go": "Go", "typescript": "TypeScript", "python": "Python"}
PROTOCOL = {
    "warmup": "repeat for at least 2.0 s and at least 200 calls, alone in a fresh process, so JIT runtimes reach fully optimised code before timing",
    "measure": "time each call; stop at (>= 5 runs and >= 0.5 s) or (>= 3 runs and >= 3.0 s) or 1000 runs",
    "warmup_min_calls": 200, "warmup_target_calls": 1_000_000_000, "warmup_max_s": 2.0,
    "min_runs": 5, "target_s": 0.5, "slow_min_runs": 3, "slow_total_s": 3.0, "max_runs": 1000,
    "unit": "one call = 64 queries",
}
BUILD = [
    ("csharp", [DOTNET, "build", "-c", "Release", "csharp/bench/BinarySearch.Bench/BinarySearch.Bench.csproj", "-v", "quiet", "-nologo"], ROOT),
    ("fsharp", [DOTNET, "build", "-c", "Release", "fsharp/bench/BinarySearch.FSharp.Bench.fsproj", "-v", "quiet", "-nologo"], ROOT),
    ("ocaml", ["dune", "build", "--profile", "release", "./bench/bench.exe"], ROOT / "ocaml"),
    ("rust", ["cargo", "build", "--release", "--quiet", "--bin", "bench"], ROOT / "rust"),
    ("go", ["go", "build", "-o", "bin/bench", "./cmd/bench"], ROOT / "go"),
    ("typescript", ["sh", "-c", "npm ci --silent && npm run --silent build"], ROOT / "typescript"),
]


def cmd(lang, inputs, out):
    return {
        "csharp": ([DOTNET, "csharp/bench/BinarySearch.Bench/bin/Release/net10.0/BinarySearch.Bench.dll", "cross", inputs, out], ROOT),
        "fsharp": ([DOTNET, "fsharp/bench/bin/Release/net10.0/BinarySearch.FSharp.Bench.dll", inputs, out], ROOT),
        "ocaml": (["ocaml/_build/default/bench/bench.exe", inputs, out], ROOT),
        "rust": (["rust/target/release/bench", inputs, out], ROOT),
        "go": (["go/bin/bench", inputs, out], ROOT),
        "typescript": ([NODE, "typescript/dist/bench/bench.js", inputs, out], ROOT),
        "python": ([PYPY, "bench.py", inputs, out], ROOT / "python"),
    }[lang]


def fmt(ns):
    for unit, k in (("s", 1e9), ("ms", 1e6), ("µs", 1e3)):
        if ns >= k:
            return f"{ns / k:,.2f} {unit}"
    return f"{ns:,.0f} ns"


def main(out_dir, rounds=3):
    out = Path(out_dir).resolve()
    out.mkdir(parents=True, exist_ok=True)
    env = dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_NOLOGO="1", DOTNET_ROOT=str(Path(shutil.which(DOTNET) or DOTNET).resolve().parent),
               RUSTC_VERSION=(subprocess.run(["rustc", "--version"], capture_output=True, text=True).stdout.split() + ["", ""])[1]
               if "rust" in LANGS else "")
    print("building every language, optimised ...", flush=True)
    for lang, c, cwd in BUILD:
        if lang in LANGS:
            subprocess.run(c, cwd=cwd, env=env, check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    subprocess.run([sys.executable, "bench/gen_inputs.py"], cwd=ROOT, check=True, stdout=subprocess.DEVNULL)
    src = ROOT / "bench" / "inputs"
    one = ROOT / "bench" / "fresh-inputs"
    for a in APPROACHES:
        for n in SIZES:
            d = one / f"{a}-{n}"
            d.mkdir(parents=True, exist_ok=True)
            f = d / f"n-{n}.json"
            if not f.exists():
                os.link(src / f"n-{n}.json", f)
            (d / "manifest.json").write_text(json.dumps({"problem": "binary-search", "queries_per_call": 64, "sizes": {x: ([n] if x == a else []) for x in APPROACHES},
                                                           "files": {str(n): f.name}, "protocol": PROTOCOL}, indent=1))
    machine = {"date_utc": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()), "platform": platform.platform(),
               "chip": subprocess.run(["sysctl", "-n", "machdep.cpu.brand_string"], capture_output=True, text=True).stdout.strip(),
               "python_means": subprocess.run([PYPY, "--version"], capture_output=True, text=True).stdout.strip().replace("\n", " "),
               "protocol": PROTOCOL, "rounds": rounds}
    (out / "machine.json").write_text(json.dumps(machine, indent=1))
    print(f"one fresh process per measurement: {len(LANGS)} languages x {len(APPROACHES)} approaches x {len(SIZES)} sizes x {rounds} rounds", flush=True)
    runs = []
    with open(out / "runs.jsonl", "a") as log:
        for r in range(1, rounds + 1):
            for n in SIZES:
                for a in APPROACHES:
                    for lang in LANGS:
                        res = out / "tmp.json"
                        c, cwd = cmd(lang, str(one / f"{a}-{n}"), str(res))
                        load = os.getloadavg()[0]
                        t = time.time()
                        subprocess.run(c, cwd=cwd, env=env, check=True, stdout=subprocess.DEVNULL)
                        d = json.loads(res.read_text())
                        row = d["results"][0]
                        assert len(d["results"]) == 1 and row["approach"] == a and row["n"] == n
                        rec = {"round": r, "language": lang, "reported_language": d.get("language"), "version": d.get("version"),
                               "approach": a, "n": n, **row, "load_before": round(load, 1), "wall_s": round(time.time() - t, 2)}
                        runs.append(rec)
                        log.write(json.dumps(rec) + "\n")
                        log.flush()
                        print(f"round {r}  {NAMES[lang]:<10}  {a:<6}  n = {n:>9,}   {fmt(row['median_ns']):>10} per call   "
                              f"warm-up {row['warmup_calls']:>9,} calls, timed {row['runs']:>4}", flush=True)
    res.unlink(missing_ok=True)
    best = {}
    for x in runs:
        k = (x["language"], x["approach"], x["n"])
        if k not in best or x["median_ns"] < best[k]["median_ns"]:
            best[k] = x
    rows = [best[(l, a, n)] for n in SIZES for a in APPROACHES for l in LANGS]
    (out / "results.json").write_text(json.dumps({"machine": machine, "results": rows}, indent=1))
    with open(out / "results.csv", "w") as f:
        f.write("language,approach,n,median_ns,p25_ns,p75_ns,runs,warmup_calls,round\n")
        for x in rows:
            f.write(f"{x['language']},{x['approach']},{x['n']},{x['median_ns']},{x['p25_ns']},{x['p75_ns']},{x['runs']},{x['warmup_calls']},{x['round']}\n")
    print("\nlowest median of the rounds, per call of 64 searches")
    for n in SIZES:
        print(f"\n  n = {n:,}          {'item by item':>14}  {'binary search':>14}")
        for l in LANGS:
            print(f"  {NAMES[l]:<12}        {fmt(best[(l, 'linear', n)]['median_ns']):>14}  {fmt(best[(l, 'binary', n)]['median_ns']):>14}")


if __name__ == "__main__":
    main(sys.argv[1], int(sys.argv[2]) if len(sys.argv) > 2 else 3)
