// Time both approaches on the shared inputs:  node dist/bench/bench.js <inputs-dir> <out.json>
// One timed call answers every query in the input.
import { binary, linear } from "../src/binarySearch.js";
import { measure, readJson, writeResults, type Manifest } from "./harness.js";

const [dir, out] = process.argv.slice(2);
const m = readJson<Manifest>(dir, "manifest.json");
const approaches: Record<string, (a: number[], t: number) => number> = { linear, binary };
const rows: object[] = [];

for (const approach of ["linear", "binary"]) {
  const f = approaches[approach];
  for (const n of m.sizes[approach]) {
    const input = readJson<{ sorted: number[]; queries: number[]; expected: number[] }>(dir, m.files[String(n)]);
    input.queries.forEach((t, q) => {
      if (f(input.sorted, t) !== input.expected[q]) throw new Error(`wrong answer at n=${n}`);
    });
    const call = () => {
      let sum = 0;
      for (const t of input.queries) sum += f(input.sorted, t);
      return sum;
    };
    const s = measure(call, m.protocol);
    rows.push({ approach, n, ...s });
    console.log(`node     ${approach.padEnd(8)} n=${String(n).padStart(9)} median=${String(s.median_ns).padStart(14)} ns runs=${s.runs}`);
  }
}
writeResults(out, rows);
