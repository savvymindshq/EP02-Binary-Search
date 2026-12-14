open Support

let approaches = [ ("linear", Binary_search.linear); ("binary", Binary_search.binary) ]

(* One timed call answers every query in the input. *)
let () =
  let dir = Sys.argv.(1) and out = Sys.argv.(2) in
  let m = Harness.read_manifest dir in
  let rows = ref [] in
  List.iter
    (fun (approach, f) ->
      List.iter
        (fun n ->
          let j = Harness.load_input dir m n in
          let sorted = Minijson.(to_int_array (member "sorted" j)) in
          let queries = Minijson.(to_int_array (member "queries" j)) in
          let expected = Minijson.(to_int_array (member "expected" j)) in
          Array.iteri
            (fun q tg ->
              if f sorted tg <> expected.(q) then failwith (Printf.sprintf "wrong answer at n=%d" n))
            queries;
          let call () =
            let sum = ref 0 in
            for q = 0 to Array.length queries - 1 do
              sum := !sum + f sorted queries.(q)
            done;
            !sum
          in
          let r = Harness.measure approach n call m.protocol in
          rows := r :: !rows;
          Printf.printf "ocaml    %-8s n=%9d median=%14d ns runs=%d\n%!" approach n r.median_ns r.runs)
        (List.assoc approach m.sizes))
    approaches;
  Harness.write_results out (List.rev !rows)
