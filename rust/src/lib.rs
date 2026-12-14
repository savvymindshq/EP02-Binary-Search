//! Binary search: the index of `target` in an increasing slice, or `None` when it is missing.
//! (These are our own versions; the standard `slice::binary_search` is used only as a check.)

/// Look at every item in turn: O(n) time.
pub fn linear(sorted: &[i64], target: i64) -> Option<usize> {
    for (i, &v) in sorted.iter().enumerate() {
        if v == target {
            return Some(i);
        }
    }
    None
}

/// Halve the range on every look: O(log n) time.
/// The answer, if there is one, always stays in `lo..hi` (the end is excluded, so `hi`
/// never goes below zero as an unsigned number).
pub fn binary(sorted: &[i64], target: i64) -> Option<usize> {
    let (mut lo, mut hi) = (0, sorted.len());
    while lo < hi {
        let mid = lo + (hi - lo) / 2;
        let v = sorted[mid];
        if v == target {
            return Some(mid);
        } else if v < target {
            lo = mid + 1;
        } else {
            hi = mid;
        }
    }
    None
}
