(* Binary search: the index of [target] in an increasing array, or -1 when it is missing. *)

let rec scan (sorted : int array) (target : int) n i =
  if i >= n then -1 else if sorted.(i) = target then i else scan sorted target n (i + 1)

(* Look at every item in turn: O(n) time. *)
let linear sorted target = scan sorted target (Array.length sorted) 0

(* The answer, if there is one, always stays in [lo, hi]. *)
let rec halve (sorted : int array) (target : int) lo hi =
  if lo > hi then -1
  else
    let mid = lo + ((hi - lo) / 2) in
    let v = sorted.(mid) in
    if v = target then mid
    else if v < target then halve sorted target (mid + 1) hi
    else halve sorted target lo (mid - 1)

(* Halve the range on every look: O(log n) time. *)
let binary sorted target = halve sorted target 0 (Array.length sorted - 1)
