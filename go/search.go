// Package binarysearch finds a target in a sorted slice:
// its index, or -1 when it is missing.
package binarysearch

// Linear looks at every item in turn: O(n) time.
func Linear(sorted []int, target int) int {
	for i := 0; i < len(sorted); i++ {
		if sorted[i] == target {
			return i
		}
	}
	return -1
}

// Binary halves the range on every look: O(log n) time.
// The answer, if there is one, always stays in [lo, hi].
func Binary(sorted []int, target int) int {
	lo, hi := 0, len(sorted)-1
	for lo <= hi {
		mid := lo + (hi-lo)/2
		switch {
		case sorted[mid] == target:
			return mid
		case sorted[mid] < target:
			lo = mid + 1
		default:
			hi = mid - 1
		}
	}
	return -1
}
