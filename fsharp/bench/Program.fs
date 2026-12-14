// Time both approaches on the shared inputs:
//   dotnet run -c Release --project bench -- <inputs-dir> <out.json>
// One timed call answers every query in the input.
open System.Text.Json
open System.Text.Json.Nodes
open BinarySearch.Solution

[<EntryPoint>]
let main argv =
    let dir, out = argv[0], argv[1]
    use manifest = Harness.readJson dir "manifest.json"
    let root = manifest.RootElement
    let approaches = dict [ "linear", linear; "binary", binary ]
    let rows = JsonArray()
    for approach in [ "linear"; "binary" ] do
        for size in root.GetProperty("sizes").GetProperty(approach).EnumerateArray() do
            let n = size.GetInt32()
            use input = Harness.readJson dir (root.GetProperty("files").GetProperty(string n).GetString())
            let e = input.RootElement
            let sorted = e.GetProperty("sorted").Deserialize<int[]>()
            let queries = e.GetProperty("queries").Deserialize<int[]>()
            let want = e.GetProperty("expected").Deserialize<int[]>()
            let f = approaches[approach]
            queries |> Array.iteri (fun q t -> if f sorted t <> want[q] then failwithf "wrong answer at n=%d" n)
            let call () =
                let mutable sum = 0L
                for t in queries do
                    sum <- sum + int64 (f sorted t)
                sum
            Harness.record rows approach n call (root.GetProperty "protocol")
    Harness.writeResults out rows
    0
