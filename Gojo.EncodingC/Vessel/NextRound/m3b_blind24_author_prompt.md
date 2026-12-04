# Milestone 3b Larger Blind Sanity Test — Phase 1: Authoring (8 Encodings per Model = 24 Total)

**Repo state:** Commit `2acc8241` (Core VESSEL-3 + M1 + M2 + M3a `W-typed` + M3b `W-identity`).
Read `Gojo.EncodingC/Vessel/Identity/VesselIdText.cs` and `Gojo.EncodingC/Vessel/Typed/VesselTypedText.cs` if you want to double-check exact syntax!

## Goal
Test whether our full M1 + M2 + M3a + M3b capabilities generalize honestly across fresh everyday concepts AND whether decoders can distinguish **valid encodings** from **intentional structural refusals** and **silent physical/semantic bugs**.

## Your Assignment: Author Exactly 8 Items
Use your model prefix:
- **Codex:** `C1`..`C8`
- **Claude:** `L1`..`L8`
- **Agy:** `A1`..`A8`

### Required Mix of 8 Items (Fresh Everyday Concepts — Do NOT copy existing unit-test examples verbatim!)
1. **Item 1 — `[VALID / CORE-M2]`:** Everyday scalar flow / threshold / overflow / buffer / gating / structural-metaphor concept in plain VESSEL-3 (`K = 1`, `Bag` only).
2. **Item 2 — `[VALID / M3A-TYPED]`:** Everyday multi-kind (`M #2` or `M #3`) selective filtering, shared-capacity clogging, sorting, or contamination-prevention concept (`Bag` cells).
3. **Item 3 — `[VALID / M3A-DUAL]`:** Multi-machine (`>= 2` machines with bindings) multi-kind exchange, relay, or coarsening (`CollapseToBulk` or kind-swap bijection) concept.
4. **Item 4 — `[VALID / M3B-IDENTITY]`:** Everyday `W-identity` ordered-cell concept (`F` or `L` with explicit positive IDs — e.g., FIFO service/queue, LIFO stack/inversion, exact custody/return, borrow-and-return across a seam, or irreversible Bag erasure).
5. **Item 5 — `[VALID / M3B-PLANNER-OR-HEADBLOCK]`:** Everyday `W-identity` head-of-line blocking, buried-parcel staging (`@0` + `@(d+1)` timed edits), or selective ordered clearing concept.
6. **Item 6 — `[REFUSAL-ERROR]`:** An **intentionally malformed/refused** encoding that our `VesselIdText.Parse` / `VesselIdStitch.Stitch` / `VesselIdEdits` engine MUST refuse as data (e.g., `DuplicateParcelId`, `UnsupportedIdentityCost` `2:1` on an ordered cell, `InvalidParcelList` like `[1,,2]`, illegal reverse draw from `CollapseToBulk`, or single-taker contention).
7. **Item 7 — `[SILENT-BUG]`:** An encoding that **parses and runs with ZERO refusals**, yet **silently breaks** its intended everyday physical/identity property (e.g., using a `Bag` cell where identity must be preserved so parcels turn into `0`; using `L` instead of `F` reversing service order; leaving an extraction pipe active during buried-item staging so the blocker contaminates the target; or using `Width = 2` on staging so it over-pops the target!).
8. **Item 8 — `[BOUNDARY-OR-SURPRISE]`:** Your choice of a subtle valid or subtle silent-bug encoding (e.g., `o<c>` vs `q<c>` head-blocking nuance, `Width = 2` LIFO-to-LIFO stack inversion, exterior `*` injecting anonymous `0#k` head-blocker onto a LIFO stack, or a two-machine bijection kind-swap preserving positive IDs).

---

## Strict Syntax Rules (Verified Automatically by Live Gojo Engine!)
- Every block MUST use exact `VesselIdText.Parse` syntax:
  - Horizon: `T <ticks>` (e.g. `T 4`)
  - Machine header: `M` (for `K=1`), `M #2` (for `K=2`), `M -` / `M - #2` (for reversed orientation `0`)
  - Bag cell: `C <cap> <n>` (for `K=1`), `C <cap> <n0>,<n1>` (for `K=2`)
  - Ordered cell: `C <cap> F [1,2]` / `C <cap> L [1,2]` / `C <cap> F []` (for `K=1`), `C <cap> F [1#0,2#1]` (for `K>=2`)
  - Exterior cell: `C *`
  - Proxy cell: `C ?` (formal, bound via `BINDINGS` below) or `C <peer>.<lane>` or `C <peer>.<lane> [1,0]`
  - Active pipe: `P <a>-<b> <width> [cost:1] [@ref|@!] [?gate] [#mask]`
  - Spare pipe: `P~ <a>-<b> <width> ... [^recruit]` (NOTE: spare is `P~`, NEVER `S`!)
  - Landmarks: `L n0 2`, `L n0#1 1`, `L o0 0`, `L q0 0`, `L @1`, `L {-}`
  - Ports: `O c0 c1`
  - Sockets: `K ?` or `K <peer>.<lane>`
- Optional metadata lines ONLY in exact machine format (NO English words!):
  - `BINDINGS:` lines of `M<host> c<proxyCell> -> M<peer>.<lane> [kindMap]` (e.g., `M0 c2 -> M1.0 [1,0]` or `M0 c2 -> M1.0`) — ONLY if `C ?` is used.
  - `EDITS:` lines of `M<mi>@<tick>: <edit>` (e.g., `M0@0: retarget 0 0-2` or `M0@2: recruit 1`).
  - `OBSERVE:` 1-line terse non-English structural query tuple (e.g., `M0.c1 @t4: ParcelAt(id=1)` or `M0.c1 @t1..4: Order([1,2])` or `M0.c1 @t1..4: Count(#1)==0`).

## STRICT BLINDING RULE
Inside each `BLIND BLOCK`, include **ZERO English comments, ZERO `//` comments, ZERO domain words, ZERO hints**! Only raw syntax + optional `BINDINGS:` / `EDITS:` / `OBSERVE:`.

## Exact Output Format
Repeat for each of your 8 items (`<ID>` = `C1`..`C8`, `L1`..`L8`, or `A1`..`A8`):

```markdown
## ITEM <ID>

### BLIND BLOCK
```vessel
T ...
M ...
...
```
BINDINGS: (none, or machine-format lines)
EDITS: (none, or M<mi>@<t>: <edit> lines)
OBSERVE: (optional terse structural query)

### ANSWER KEY
- **Category:** VALID | REFUSAL-ERROR | SILENT-BUG | BOUNDARY
- **Everyday Concept:** (1 concise sentence in plain English)
- **Expected Engine Behavior / Bug Mechanism:** (2-3 concrete sentences describing what actually happens tick-by-tick or why it refuses/fails)
```

Write your 8 items to your assigned output file. Do NOT edit any source files in the repo.
