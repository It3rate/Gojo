# M3b Blind-24 Decode — Claude (B01..B16)

Conventions used:
- Edits listed at `@t` are applied before tick `t`.
- A Lifo list is written bottom→top; a Fifo list is written head first.
- Room is computed from the start-of-tick state.

## B01
- **Verdict:** REFUSAL-ERROR
- **Behavior:** Pipe `0-1` has `Cost 2:1` and lands on a proxy whose owner is a Fifo cell (`M1.c0`). The ordered-endpoint check resolves through the proxy, so `ValidateWorld` refuses it after stitching with `UnsupportedIdentityCost`, and no ticks run. The intended `Count==2` is never reached.
- **Concept:** Trading two loose items for one ticketed place in a queue, i.e. a 2-for-1 exchange feeding an ordered line, which identity cannot represent.

## B02
- **Verdict:** VALID
- **Behavior:**
  - **t1:** `c1` is full (73), so `0→1` is blocked by room, and 73 leaves to `c2`.
  - **t2:** 81 enters `c1`.
  - **t3:** 81 leaves to `c2`.
  - Arrivals into `c2` are `[73,81]` (met). 92 is still waiting.
- **Concept:** The customer already at the counter is served before the people waiting in line behind them.

## B03
- **Verdict:** VALID
- **Behavior:**
  - `#0` (2 units) goes through a kind-swap bijection `[1,0]` into `M1`, landing as local `#1`. Two units arrive by t2.
  - `#1` (3 units) goes through a `CollapseToBulk` deposit `[0,0]` into K=1 `M2`. Three units arrive by t3.
  - Both observations are met, with no refusals.
- **Concept:** A sorting relay: one product line is relabelled for a partner's catalogue, while the other is sent in bulk to a depot that doesn't distinguish types.

## B04
- **Verdict:** VALID
- **Behavior:**
  - `M1` draws from two bijection proxies, both mapped `[1,0]`. Drawing from a bijection is legal, and each owner cell has a single taker.
  - `M1`'s local `#1` comes from `M0.c0`'s kind 0, giving 2 units into `c2` as `#1` by t2. Local `#0` comes from `M0.c1`'s kind 1, giving 2 units into `c3`.
  - `Count(#1)==2` is met.
- **Concept:** Picking up goods from a supplier whose labels are swapped relative to yours, for example a store that calls "red" what you call "blue", while still getting the right physical items.

## B05
- **Verdict:** VALID
- **Behavior:**
  - **t1:** the head `11#1` is `HeadBlocked` on the `#0` pipe; the spare is inactive.
  - **t2:** the spare is recruited, 11 goes to `c2`, and the run stops at `12#0` (OrderHeld).
  - **t3:** 12 goes to `c1`.
  - **t4:** 13 goes to `c2`.
  - Both `ParcelAt(12)` and `Order([11,13])` are met.
- **Concept:** A single-file checkout where an oversized cart at the front blocks the express lane until a second lane opens for it.

## B06
- **Verdict:** VALID
- **Behavior:** Two Fifo hops, each with width 1.
  - 17 reaches `c1` at t1 and `c2` at t2.
  - 8 reaches `c2` at t3.
  - 29 reaches `c2` at t4.
  - Order `[17,8,29]` is preserved, with no overtaking.
- **Concept:** A two-stage service line, such as order counter then pickup counter, that keeps first-come-first-served order end to end.

## B07
- **Verdict:** VALID
- **Behavior:**
  - **t1–t3:** the main tank `c0` drains 3 into `c2`.
  - **Start of t4:** `n0 = 0`, so `L0` reads `0` and recruits the spare `1→2`.
  - **t4–t6:** 3 more units come from the reserve.
  - `c2` reaches 6 at t6 (met).
- **Concept:** A backup fuel tank or spare roll that is automatically brought into use the moment the main one runs empty.

## B08
- **Verdict:** VALID
- **Behavior:**
  - **Stage 1:** `#0` goes directly to `c1` (2 units by t2). `#1` and `#2` go together at width 2 to `c2`; all 4 arrive within cap and room by about t2.
  - **Stage 2:** `c2` splits `#1` to `c3` and `#2` to `c4`, at width 1 each. Each target holds 2 by t5.
  - All three counts are met.
- **Concept:** Two-stage sorting: whites are separated out first, then the coloured load is split into darks and brights.

## B09
- **Verdict:** SILENT-BUG
- **Behavior:**
  - The staging retarget `0-2` is applied at @0, but the restore `0-1` at @1 also applies *before tick 1*. So the top box 20 pops into the target `c1` at t1, and 10 follows at t2.
  - `ParcelAt(10)` holds, but `!ParcelAt(20)` fails, with no refusals.
  - The correct switch time is `@(d+1) = @2`, which is an off-by-one in the edit timing.
- **Concept:** Getting the bottom box from a two-box stack by moving the top box aside first, but switching back too early so the wrong box ends up in the delivery spot.

## B10
- **Verdict:** REFUSAL-ERROR
- **Behavior:** The `Cost 2:1` pipe leaves an ordered Fifo cell (`c0`), so it is refused with `UnsupportedIdentityCost` at parse or validation. No ticks run, and 63 and 70 never move.
- **Concept:** Trying to convert two named, queued tickets into one anonymous token, i.e. a lossy exchange out of an ordered line.

## B11
- **Verdict:** VALID
- **Behavior:**
  - **t1:** `n1 = 2`, so `L0` reads `0` and the gate is closed; inflow raises the level to 3.
  - **t2–t4:** `n1 = 3` reads `+`, so the drain opens and moves 1 per tick, while inflow refills 1 per tick.
  - The level holds at 3, and `c2` reaches 3 at t4 (met).
- **Concept:** A bathtub overflow drain, or a pressure-relief valve, that holds the level just above its set point while water keeps running in.

## B12
- **Verdict:** BOUNDARY
- **Behavior:**
  - **t1:** exterior `*` pushes an anonymous `0#1` onto the top of the Lifo cell, burying `50#0`.
  - **t2:** the feed is cut and the `#0` extractor is recruited, but the head is `0#1`, so the extractor is `HeadBlocked` at t2 and t3. `c2` stays at 0.
  - `L0` on `o1` reads After (the structural outlet exists), while `L1` on `q1` reads At (no admitted head). This is the `o` vs `q` distinction; all observations are met.
- **Concept:** Junk mail dropped on top of your letter tray: the letter tray's opener only takes letters, so the open slot sits idle.

## B13
- **Verdict:** VALID (shared-capacity clog demonstration)
- **Behavior:**
  - **Before t1:** the `#0` feed is cut.
  - **t1:** `#1` (width 2) fills the cap-2 chamber `c1`, which has no `#1` outlet.
  - **t2:** the recruited `#0` feed is blocked by room taken by another kind (`RoomTakenByOtherKind`). `c3` never receives `#0`, so `Count(#0)==0` is met.
  - If the intent was delivery, this would be a bug, but the observation asserts the clog.
- **Concept:** Hair clogs a drain trap so the water behind it can no longer pass.

## B14
- **Verdict:** VALID
- **Behavior:**
  - **t1:** the top `31#1` is `HeadBlocked` on the `#0` pipe.
  - **t2:** the spare is recruited and 31 goes to `c2`.
  - **t3:** 27 goes to `c2`.
  - **t4:** the staging pipe is cut before the tick, and the exposed bottom `19#0` goes to `c1`.
  - `ParcelAt(19)` at t4 is met.
- **Concept:** Getting the bottom suitcase from a stack by setting the two bags on top aside on a side bench, then closing the bench.

## B15
- **Verdict:** VALID (double-LIFO restores order)
- **Behavior:**
  - **t1–t3:** Lifo `c0` pops 30, 20, 10 into Lifo `c1`, which ends with 10 on top.
  - **Start of t4:** `n0 = 0` recruits the spare.
  - **t4–t6:** `c1` pops 10, 20, 30 into `c2`.
  - Arrivals into `c2` are `[10,20,30]` (met).
- **Concept:** Restacking a pile of plates onto a second pile and then a third returns them to their original order.

## B16
- **Verdict:** SILENT-BUG
- **Behavior:**
  - **t1:** 44 enters the Bag `c1` and its identity is erased (Rule B).
  - **t2:** an anonymous `0` is forwarded to `c2`.
  - **t3:** another `0` is forwarded.
  - Counts look right and there are no refusals, but `ParcelAt(44)` at t3 fails as `IdentityErased`.
- **Concept:** A coat check or package room that piles items into an unlabelled bin, so the customer gets back *a* coat but not *their* coat.
