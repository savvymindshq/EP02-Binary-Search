//! Times both approaches on the shared inputs; one timed call answers every query.
//!   cargo build --release && target/release/bench <inputs-dir> <out.json>
#[path = "../../support/mod.rs"]
mod support;

use std::hint::black_box;
use support::harness;

type Approach = fn(&[i64], i64) -> Option<usize>;

fn main() {
    let args: Vec<String> = std::env::args().collect();
    let (dir, out) = (&args[1], &args[2]);
    let m = harness::read_manifest(dir);
    let approaches: [(&str, Approach); 2] =
        [("linear", binary_search::linear), ("binary", binary_search::binary)];
    let mut rows = Vec::new();
    for (approach, f) in approaches {
        for &n in m.sizes_for(approach) {
            let input = harness::load_input(dir, &m, n);
            let sorted = input.get("sorted").as_i64_vec();
            let queries = input.get("queries").as_i64_vec();
            let expected = input.get("expected").as_i64_vec();
            let index = |r: Option<usize>| r.map_or(-1, |i| i as i64);
            for (q, &target) in queries.iter().enumerate() {
                assert_eq!(index(f(&sorted, target)), expected[q], "wrong answer at n={n}");
            }
            let call = || {
                let sorted = black_box(&sorted);
                queries.iter().map(|&t| index(f(sorted, black_box(t)))).sum::<i64>()
            };
            let r = harness::measure(approach, n, call, &m.protocol);
            println!("rust     {:<8} n={:>9} median={:>14} ns runs={}", approach, n, r.median_ns, r.runs);
            rows.push(r);
        }
    }
    harness::write_results(out, &rows);
}
