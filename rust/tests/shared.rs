#[path = "../support/mod.rs"]
mod support;

use support::json::Json;
use support::rng::Rng;

fn cases() -> Vec<Json> {
    // `cargo test` runs from the rust/ folder; the shared cases are one level up.
    Json::parse_file("../cases/cases.json").get("cases").as_arr().to_vec()
}

type Approach = fn(&[i64], i64) -> Option<usize>;
const APPROACHES: [(&str, Approach); 2] = [("linear", binary_search::linear), ("binary", binary_search::binary)];

#[test]
fn shared_cases() {
    for c in cases() {
        let name = c.get("name").as_str().to_string();
        let sorted = c.get("sorted").as_i64_vec();
        let target = c.get("target").as_i64();
        let expected = c.get("expected").as_i64();
        let expected = if expected < 0 { None } else { Some(expected as usize) };
        for (approach, f) in APPROACHES {
            assert_eq!(f(&sorted, target), expected, "{approach}/{name}");
        }
    }
}

/// Every length up to 64 against every target, each hit and every gap: 4,355 cases.
#[test]
fn every_length_and_target_up_to_64() {
    let mut cases = 0;
    for n in 0..=64i64 {
        let a: Vec<i64> = (0..n).map(|k| 2 * k).collect();
        for target in -1..=2 * n + 1 {
            assert_eq!(binary_search::binary(&a, target), binary_search::linear(&a, target), "n={n} target={target}");
            cases += 1;
        }
    }
    assert_eq!(cases, 4355);
}

/// Random sorted lists against the standard library's `binary_search`.
#[test]
fn random_lists_agree_with_the_standard_library() {
    let mut rng = Rng::new(20261130);
    for _ in 0..200 {
        let size = 1 + rng.below(5000) as usize;
        let mut set = std::collections::BTreeSet::new();
        while set.len() < size {
            set.insert(rng.range(-1_000_000, 999_999));
        }
        let a: Vec<i64> = set.into_iter().collect();
        for _ in 0..50 {
            let target = rng.range(-1_000_001, 1_000_001);
            let want = a.binary_search(&target).ok();
            assert_eq!(binary_search::binary(&a, target), want, "target {target}");
        }
    }
}
