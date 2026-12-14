import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { test } from "node:test";
import { binary, linear } from "../src/binarySearch.js";

type Case = { name: string; sorted: number[]; target: number; expected: number };

// dist/test/ -> repo root
const casesUrl = new URL("../../../cases/cases.json", import.meta.url);
const cases: Case[] = JSON.parse(readFileSync(casesUrl, "utf8")).cases;
const approaches = { linear, binary };

for (const c of cases) {
  for (const [name, f] of Object.entries(approaches)) {
    test(`${name}: ${c.name}`, () => {
      assert.equal(f(c.sorted, c.target), c.expected);
    });
  }
}

test("every length and every target up to 64", () => {
  let count = 0;
  for (let n = 0; n <= 64; n++) {
    const a = Array.from({ length: n }, (_, k) => 2 * k);
    for (let t = -1; t <= 2 * n + 1; t++, count++)
      assert.equal(binary(a, t), linear(a, t));
  }
  assert.equal(count, 4355);
});
