"""Find a target in a sorted list: its index, or -1 when it is missing."""


def linear(sorted_nums: list[int], target: int) -> int:
    """Look at every item in turn: O(n) time."""
    for i in range(len(sorted_nums)):
        if sorted_nums[i] == target:
            return i
    return -1


def binary(sorted_nums: list[int], target: int) -> int:
    """Halve the range on every look: O(log n) time.

    The answer, if there is one, always stays in [lo, hi].
    """
    lo, hi = 0, len(sorted_nums) - 1
    while lo <= hi:
        mid = lo + (hi - lo) // 2
        if sorted_nums[mid] == target:
            return mid
        if sorted_nums[mid] < target:
            lo = mid + 1
        else:
            hi = mid - 1
    return -1
