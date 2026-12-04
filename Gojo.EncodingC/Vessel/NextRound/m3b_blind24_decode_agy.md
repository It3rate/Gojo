# Milestone 3b Blind-24 Pure Decoding — Agy (`B01`..`B16`)

## B01
- **Verdict:** `VALID`
- **Behavior:** `@1: cut 1` disables `#0` intake while `p0` fills shared `cap=2` buffer `c1` with `(0,2)` of `#1`. After `@2: recruit 1`, `p1 (#0)` is permanently `BlockedByRoom` / `RoomTakenByOtherKind` on `t2..3` and `p2 (#0)` sees `KindAbsentAtSource`, leaving `c3` at `Count(#0)==0`.
- **Concept:** A shared intermediate holding bay clogged to capacity by one material stream (`#1`), permanently blocking a second stream (`#0`) from passing through a selective exit.

## B02
- **Verdict:** `VALID`
- **Behavior:** At `t1`, `p0` raises `c1` from `2` to `3` (`L0: n1 2` flips `At -> After (+)`) while `?L0:+` keeps `p1` closed. On `t2..4`, `p0` and `p1` both move `1/tick`, holding `c1` steady at `3` and delivering `Count()==3` into `c2` by `t4`.
- **Concept:** A tank fed by steady inflow with a threshold weir/spillway that stays shut until the level exceeds its mark, then routes excess fluid to a catch basin while keeping the tank level constant.

## B03
- **Verdict:** `VALID`
- **Behavior:** `M0 (3,2)` pushes `1/tick` unselectively (alternating `#0,#1` via `_krot`) across directed `CollapseToBulk [0,0]` proxy `c1` into `K=1` `M1.c0` across `t1..5`, coarsening all 5 units into `M1.c0 == 5` with zero refusals.
- **Concept:** Dumping a mixed two-kind inventory down a one-way chute into an undifferentiated bulk compactor/bin where kind distinctions are irreversibly collapsed.

## B04
- **Verdict:** `VALID`
- **Behavior:** Two-stage `Fifo` chain moves `[17,8,29]` one hop per tick (`c1` gets `17,8,29` on `t1..3`; `c2` receives `[17,8,29]` on `t2..4`), preserving exact parcel identity and arrival order.
- **Concept:** A single-lane two-stage FIFO conveyor belt or ticket line moving three numbered items in strict first-in-first-out order with no overtaking.

## B05
- **Verdict:** `VALID`
- **Behavior:** Selective parallel pipes `p0 (#0, w=2)` and `p1 (#1, w=2)` drain `c0=(4,3)` completely across `t1..2` into pure bins `c1=(4,0)` and `c2=(0,3)` with zero cross-contamination on every tick.
- **Concept:** A parallel two-way selective sorter splitting a mixed two-kind hopper cleanly into two dedicated pure bins.

## B06
- **Verdict:** `VALID`
- **Behavior:** Because `c1` has `Cap=1`, start-of-tick room forbids same-tick refill when `c1` drains to `*`: `c1` alternates enter (`t1:4`, `t3:7`, `t5:2`) and drain-with-`BlockedByRoom` (`t2:4`, `t4:7`), yielding exact `Order([4,7,2])` into `c1` across `t1..5`.
- **Concept:** A single-occupancy turnstile or airlock where the next person cannot enter on the same tick the current occupant exits, halving throughput while preserving strict FIFO order.

## B07
- **Verdict:** `REFUSAL-ERROR`
- **Behavior:** `C 4 F [3,5,3]` seeds positive parcel ID `3` twice in `c0`, so `VesselIdText.Parse` / `ValidateWorld` immediately refuses it as data with `VesselIdRefusalKind.DuplicateParcelId`.
- **Concept:** An invalid specification attempting to place two clones of the exact same physical parcel (`id=3`) inside one FIFO queue.

## B08
- **Verdict:** `SILENT-BUG`
- **Behavior:** Runs with zero refusals, but intermediate cell `c1` is declared as a `Bag` (`C 4 0`), irreversibly erasing `11` and `12` to anonymous `0` (`IdentityErased`) on `t1..2`; after `@3: recruit 1`, `c2` receives `[0,0]` and `ParcelAt(id=11)` fails.
- **Concept:** Checking numbered coats (`11, 12`) into a fungible bulk cloakroom (`Bag`) instead of an ordered rack, silently destroying individual ownership before pickup.

## B09
- **Verdict:** `SILENT-BUG`
- **Behavior:** Runs with zero refusals, but middle transfer bin `c1` is a `Bag` (`C 3 0`), erasing `[44,56,61]` to anonymous `0` (`IdentityErased`) as they enter `c1`; `c2` receives `[0,0]` on `t2..3`, failing `ParcelAt(id=44)`.
- **Concept:** Relaying tracked parcels through an unsorted bulk bin (`Bag`) instead of an ordered conveyor, silently wiping out parcel identities so parcel `44` cannot be verified at delivery.

## B10
- **Verdict:** `VALID`
- **Behavior:** At `t1`, `p0 (#0)` is `HeadBlocked` by top parcel `31#1` in `Lifo c0`; `@2: recruit 1` opens `#1` staging pipe `p1`, popping `31#1` (`t2`) and `27#1` (`t3`) into `c2`, and after `@4: cut 1`, `p0` extracts newly exposed `19#0` into `c1` at `t4`.
- **Concept:** Unstacking two blocking items of another kind off the top of a LIFO pile into a staging bay so a buried target item can be retrieved cleanly.

## B11
- **Verdict:** `BOUNDARY` *(subtle silent-bug: LIFO bottom starvation)*
- **Behavior:** Runs with zero refusals, but at `t1` `p1` pops `22` to `c2` while exterior `*` pipe `p0` pushes an anonymous `0` onto the **top** of `Lifo c1` (`L[21,0]`); on `t2..4`, `p1` pops `0` and `p0` pushes another `0`, permanently starving `21` at the bottom so `c2` receives `[22,0,0,0]` instead of `[22,21]`.
- **Concept:** Classic LIFO stack starvation (such as a continually replenished inbox or plate pile) where steady new arrivals on top permanently bury older items at the bottom.

## B12
- **Verdict:** `VALID`
- **Behavior:** At `t1`, `p0 (#0)` emits `HeadBlocked(pipe=0, kind=#1)` on front parcel `5#1`; `@2: recruit 1` opens `#1` side pipe `p1`, clearing `5#1` to `c2` at `t2` and letting `p0` deliver `[6#0, 8#0]` in FIFO order to `c1` on `t3..4`.
- **Concept:** A selective express queue blocked at the front by a mismatched item until a side-divert lane opens to clear the blocker and restore FIFO service.

## B13
- **Verdict:** `VALID` *(with `*` read caveat)*
- **Behavior:** `c1` rises `3 -> 4 (t1) -> 5 (t2, L0=+)`, then oscillates `5 -> 4 -> 5` on `t3..6` as `p1 (?L0:+)` drains 1 unit to exterior `c2 (*)` on `t3` and `t5` (while `p0` is `BlockedByRoom` at `n1=5`), keeping `n1 <= 5` and routing 2 overflow units out (note: formally verifying `c2`'s output requires a `FlowTerm`, as `Count` on exterior `*` is `Unobserved`).
- **Concept:** A finite tank fed from outside with a high-water overflow drain that routes excess water outside whenever the tank hits full capacity.

## B14
- **Verdict:** `REFUSAL-ERROR`
- **Behavior:** `P 0-1 1 2:1` applies non-unit `Cost=2` to `Fifo` cell `c0`, so `VesselIdText.Parse` / `ValidateWorld` immediately refuses it with `VesselIdRefusalKind.UnsupportedIdentityCost`.
- **Concept:** Attempting to pull a 2-to-1 batch cost directly from a discrete ordered FIFO parcel queue, violating indivisible parcel conservation (`Cost==1`).

## B15
- **Verdict:** `BOUNDARY` *(subtle valid boundary: start-of-tick room delay)*
- **Behavior:** Full cap-1 `Fifo c1 = F[73]` has `room=0` at `t1`, so `p1` drains `73 -> c2` while `p0` is `BlockedByRoom`; `t2` loads `81 -> c1`; `t3` drains `81 -> c2` while `p0` blocks again (`92` stays in `c0`), yielding exact `Order([73,81])` at `c2` across `t1..3`.
- **Concept:** A single-slot handoff station/booth that starts occupied, forcing a one-tick gap before the next queued item can enter so only two items exit in three ticks.

## B16
- **Verdict:** `VALID`
- **Behavior:** Both `M1 -> M0` proxies use consistent swapped bijection `[1,0]` (`M1.#0 <-> M0.#1`, `M1.#1 <-> M0.#0`, zero `KindCycleConflict`); across `t1..2`, `p0 (#1)` draws `M0.c0`'s 2 units of `M0.#0` into `M1.c2` as `M1.#1` (`Count(#1)==2`), while `p1 (#0)` draws `M0.c1`'s 2 units of `M0.#1` into `M1.c3` as `M1.#0`.
- **Concept:** Dual-perspective two-lane transfer across a consistent kind-swapping partner boundary where each partner indexes the two commodities in opposite local order.
