// Find a target in a sorted array: its index, or -1 when it is missing.

// Look at every item in turn: O(n) time.
export function linear(sorted: number[], target: number): number {
  for (let i = 0; i < sorted.length; i++)
    if (sorted[i] === target) return i;
  return -1;
}

// Halve the range on every look: O(log n) time.
// The answer, if there is one, always stays in [lo, hi].
export function binary(sorted: number[], target: number): number {
  let lo = 0, hi = sorted.length - 1;
  while (lo <= hi) {
    const mid = lo + Math.floor((hi - lo) / 2);
    if (sorted[mid] === target) return mid;
    if (sorted[mid] < target) lo = mid + 1;
    else hi = mid - 1;
  }
  return -1;
}
