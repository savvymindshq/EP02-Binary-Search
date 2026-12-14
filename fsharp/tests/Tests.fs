module BinarySearch.Tests

open System
open System.IO
open System.Text.Json
open Xunit
open BinarySearch.Solution

type Case = { Name: string; Sorted: int[]; Target: int; Expected: int }

let private cases =
    let path = Path.Combine(AppContext.BaseDirectory, "cases.json")
    use doc = JsonDocument.Parse(File.ReadAllText path)
    [ for c in doc.RootElement.GetProperty("cases").EnumerateArray() ->
        { Name = c.GetProperty("name").GetString()
          Sorted = c.GetProperty("sorted").Deserialize<int[]>()
          Target = c.GetProperty("target").GetInt32()
          Expected = c.GetProperty("expected").GetInt32() } ]

let private approaches = dict [ "linear", linear; "binary", binary ]

let sharedCases () : obj[] seq =
    seq { for c in cases do for a in [ "linear"; "binary" ] -> [| box a; box c.Name |] }

[<Theory; MemberData(nameof sharedCases)>]
let ``shared case`` (approach: string, name: string) =
    let c = cases |> List.find (fun x -> x.Name = name)
    Assert.Equal(c.Expected, approaches[approach] c.Sorted c.Target)

[<Fact>]
let ``every length and every target up to 64`` () =
    let mutable count = 0
    for n in 0..64 do
        let a = Array.init n (fun k -> 2 * k)
        for t in -1 .. 2 * n + 1 do
            Assert.Equal(linear a t, binary a t)
            count <- count + 1
    Assert.Equal(4355, count)
