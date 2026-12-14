import bisect
import json
import random
from pathlib import Path

import pytest

from binary_search import binary, linear

CASES = json.loads((Path(__file__).parent.parent / "cases" / "cases.json").read_text())["cases"]
APPROACHES = {"linear": linear, "binary": binary}


@pytest.mark.parametrize("approach", APPROACHES)
@pytest.mark.parametrize("case", CASES, ids=[c["name"] for c in CASES])
def test_shared_case(approach, case):
    assert APPROACHES[approach](case["sorted"], case["target"]) == case["expected"]


def test_every_length_and_every_target_up_to_64():
    cases = 0
    for n in range(65):
        nums = [2 * k for k in range(n)]
        for t in range(-1, 2 * n + 2):
            assert binary(nums, t) == linear(nums, t)
            cases += 1
    assert cases == 4355


def test_random_lists_agree_with_bisect():
    rng = random.Random(20261130)
    for _ in range(200):
        nums = sorted(rng.sample(range(-1_000_000, 1_000_000), rng.randint(1, 5000)))
        for _ in range(50):
            t = rng.randint(-1_000_001, 1_000_001)
            k = bisect.bisect_left(nums, t)
            assert binary(nums, t) == (k if k < len(nums) and nums[k] == t else -1)
