// Command bench times both approaches on the shared inputs.
//
//	go build -o bin/bench ./cmd/bench && bin/bench <inputs-dir> <out.json>
//
// One timed call answers every query in the input.
package main

import (
	"encoding/json"
	"fmt"
	"os"
	"path/filepath"
	"strconv"

	"binarysearch"
)

var approaches = map[string]func([]int, int) int{
	"linear": binarysearch.Linear,
	"binary": binarysearch.Binary,
}

func main() {
	dir, out := os.Args[1], os.Args[2]
	m := readManifest(dir)
	var rows []Row
	for _, approach := range []string{"linear", "binary"} {
		f := approaches[approach]
		for _, n := range m.Sizes[approach] {
			var in struct {
				Sorted   []int `json:"sorted"`
				Queries  []int `json:"queries"`
				Expected []int `json:"expected"`
			}
			must(json.Unmarshal(mustRead(filepath.Join(dir, m.Files[strconv.Itoa(n)])), &in))
			for q, tg := range in.Queries {
				if f(in.Sorted, tg) != in.Expected[q] {
					panic(fmt.Sprintf("wrong answer at n=%d", n))
				}
			}
			call := func() int64 {
				var sum int64
				for _, tg := range in.Queries {
					sum += int64(f(in.Sorted, tg))
				}
				return sum
			}
			r := Measure(call, m.Protocol)
			r.Approach, r.N = approach, n
			rows = append(rows, r)
			fmt.Printf("go       %-8s n=%9d median=%14d ns runs=%d\n", approach, n, r.MedianNs, r.Runs)
		}
	}
	writeResults(out, rows)
}
