/// Find a target in a sorted array: its index, or -1 when it is missing.
/// The tail-recursive helpers compile to plain loops.
module BinarySearch.Solution

/// Look at every item in turn: O(n) time.
let linear (sorted: int[]) (target: int) : int =
    let rec look i =
        if i >= sorted.Length then -1
        elif sorted[i] = target then i
        else look (i + 1)
    look 0

/// Halve the range on every look: O(log n) time.
/// The answer, if there is one, always stays in [lo, hi].
let binary (sorted: int[]) (target: int) : int =
    let rec halve lo hi =
        if lo > hi then -1
        else
            let mid = lo + (hi - lo) / 2
            if sorted[mid] = target then mid
            elif sorted[mid] < target then halve (mid + 1) hi
            else halve lo (mid - 1)
    halve 0 (sorted.Length - 1)
