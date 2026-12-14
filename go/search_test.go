package binarysearch

import (
	"encoding/json"
	"math/rand"
	"os"
	"sort"
	"testing"
)

type testCase struct {
	Name     string `json:"name"`
	Sorted   []int  `json:"sorted"`
	Target   int    `json:"target"`
	Expected int    `json:"expected"`
}

var approaches = map[string]func([]int, int) int{"linear": Linear, "binary": Binary}

func TestSharedCases(t *testing.T) {
	raw, err := os.ReadFile("../cases/cases.json")
	if err != nil {
		t.Fatal(err)
	}
	var doc struct {
		Cases []testCase `json:"cases"`
	}
	if err := json.Unmarshal(raw, &doc); err != nil {
		t.Fatal(err)
	}
	for _, c := range doc.Cases {
		for name, f := range approaches {
			t.Run(name+"/"+c.Name, func(t *testing.T) {
				if got := f(c.Sorted, c.Target); got != c.Expected {
					t.Fatalf("want %d, got %d", c.Expected, got)
				}
			})
		}
	}
}

func TestEveryLengthAndTargetUpTo64(t *testing.T) {
	cases := 0
	for n := 0; n <= 64; n++ {
		a := make([]int, n)
		for k := range a {
			a[k] = 2 * k
		}
		for tg := -1; tg <= 2*n+1; tg++ {
			if Binary(a, tg) != Linear(a, tg) {
				t.Fatalf("n=%d target=%d", n, tg)
			}
			cases++
		}
	}
	if cases != 4355 {
		t.Fatalf("cases = %d", cases)
	}
}

func TestRandomListsAgreeWithSortPackage(t *testing.T) {
	rng := rand.New(rand.NewSource(20261130))
	for k := 0; k < 200; k++ {
		size := 1 + rng.Intn(5000)
		set := map[int]bool{}
		for len(set) < size {
			set[rng.Intn(2_000_000)-1_000_000] = true
		}
		a := make([]int, 0, len(set))
		for v := range set {
			a = append(a, v)
		}
		sort.Ints(a)
		for q := 0; q < 50; q++ {
			tg := rng.Intn(2_000_003) - 1_000_001
			i := sort.SearchInts(a, tg)
			want := -1
			if i < len(a) && a[i] == tg {
				want = i
			}
			if got := Binary(a, tg); got != want {
				t.Fatalf("want %d, got %d", want, got)
			}
		}
	}
}
