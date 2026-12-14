open Support
open Support.Minijson

let approaches = [ ("linear", Binary_search.linear); ("binary", Binary_search.binary) ]

let cases =
  Support.Minijson.(
    parse_file (find_up "cases/cases.json") |> member "cases" |> to_list)

let shared_cases () =
  List.iter
    (fun c ->
      let name = to_string (member "name" c) in
      let sorted = to_int_array (member "sorted" c) in
      let target = to_int (member "target" c) in
      let expected = to_int (member "expected" c) in
      List.iter
        (fun (approach, f) -> Check.check (approach ^ "/" ^ name) (f sorted target = expected))
        approaches)
    cases

(* Every length up to 64 against every target, each hit and every gap: 4,355 cases. *)
let every_length_and_target () =
  let count = ref 0 in
  for n = 0 to 64 do
    let a = Array.init n (fun k -> 2 * k) in
    for tg = -1 to (2 * n) + 1 do
      Check.check "binary = linear" (Binary_search.binary a tg = Binary_search.linear a tg);
      incr count
    done
  done;
  Check.check "4,355 cases" (!count = 4355)

(* Random sorted lists against a lookup table built a different way (a hash table). *)
let random_lists_agree_with_a_table () =
  Random.init 20261130;
  for _ = 1 to 200 do
    let size = 1 + Random.int 5000 in
    let set = Hashtbl.create 16 in
    while Hashtbl.length set < size do
      Hashtbl.replace set (Random.int 2_000_000 - 1_000_000) ()
    done;
    let a = Array.of_seq (Hashtbl.to_seq_keys set) in
    Array.sort Int.compare a;
    let index = Hashtbl.create 16 in
    Array.iteri (fun i v -> Hashtbl.replace index v i) a;
    for _ = 1 to 50 do
      let tg = Random.int 2_000_003 - 1_000_001 in
      let want = Option.value (Hashtbl.find_opt index tg) ~default:(-1) in
      Check.check "random lists" (Binary_search.binary a tg = want)
    done
  done

let () =
  shared_cases ();
  every_length_and_target ();
  random_lists_agree_with_a_table ();
  Check.finish ()
