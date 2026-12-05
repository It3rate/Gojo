# Milestone 4B (Core V5) Joint Design — Round 2 Convergence (Agy)

All three Round 1 proposals align closely on the core physics (`Pipes → Recipes`, `AllMask` + structured occlusion witness, sparse opt-in V5 with 100% V3/V4 backwards compatibility). Below are my decisive convergence positions on all 5 focus questions.

---

## 1. Wall 1 Architecture — Parcel-Backed Holds Win; One Critical Fix on Where-Reads

- **Architecture:** **Adopt Claude & Agy's Parcel-Backed Holds (`VesselMachine.Holds: Dictionary<int cell, int carrierId>`, syntax `C ... ^<id>`)** over Codex's separate `U`/`H`/`D` placement layer.
  - *Why:* `U`/`H`/`D` builds a second parallel transport engine (separate places, occupancy queues, routes, arbitration, edits, and non-parcel handles). Parcel-backed holds add one sparse map, reuse `VesselParcel`, `VesselPipe`, `StitchWithRebase` (alpha-renaming `^id`), `recruit`/`cut`, and `VesselPlanner` routing directly, and preserve V4's single-taker and accounting laws.
- **Cycle prevention:** **Strongly endorse Claude's Hold-at-rest rule (`Moving` set → `HoldInMotion` prefix truncation before `Accept`).**
  - *Why:* A naive per-unit check against start-of-tick `Chain(d)` misses simultaneous 2-cycles (`#9 -> hold(#10)` and `#10 -> hold(#9)` in the same tick). Computing `Moving` globally across all offers and holding any carrier whose destination `Chain(d)` intersects `Moving` prevents **all** 1-cycles and k-cycles simultaneously, without search or order dependence. (Also keep `MaxCarrierDepth = 8` + static parse/edit cycle refusals.)
- **Where-read — critical catch on `L @<cell> ^<hold>`:** **Use Agy's `L in <cell> <regionCell>` instead of Claude's `PathSide` selector `L @<cell> ^<hold>`.**
  - *Why:* Core's `PathSide` (`VesselRuntime.cs:206,238-245`) explicitly returns `null` (`AllMask`) on **any pipe cycle** (`reach[a].Contains(b) && reach[b].Contains(a)`) and ignores `p.Spare` edges! That breaks on any bidirectional corridor (kitchen ↔ freezer, `P 0-1` + `P 1-0`) or room loop — the exact layouts real physical worlds and two-state planning need.
  - *Clean minimal choice:* Keep **only `L in <cell> <regionCell>`** in Core marks (emits `After (+)` iff `regionCell == cell` or `regionCell ∈ Chain(cell)`, `Before (-)` if grounded elsewhere, `AllMask (?)` if unresolved/open; 100% relabel-invariant, works on arbitrary cyclic/spare/multi-machine graphs). **Defer `u<cell>`** from Core atoms — `Readings/` and `VesselCertify` already get shared `VesselContainment.Chain` + `Members` for dynamic region counts and quantifiers.

---

## 2. Wall 2 Scope — Sockets (`K`) Only, `L`/`G`-Only Gates, Default Blank + Optional `~`

- **Sockets (`K`) only (concede my R1 read-only proxy gates):** **Converge on Claude & Codex's gated sockets only (`K <peer>.<lane> [?<ref>:<set>]...`) with Claude's `L`/`G`-only gate refs.**
  - *Why:* Keeps `C` strictly material (zero changes to `Atom`, `ProxyKindMaps`, `Resolve`, or `VesselMachineState.ProxyVisible`) and keeps `Gather` completely order-independent with zero extra lag for local/proxied screen gauges (`C 3.0` + `L n0 0` + `K 0.0 ?L0:0`). Any count, recipe firing (`x`/`z`), or carrier location (`L in`) is already a peer landmark exported on `O`.
  - Adopt Claude's **`VesselUnknownCause.Occluded`** in `Readings/` (distinct from `Unobserved` and `OpenSlot`) backed by `VesselViewDetail` on `VesselPressureTrace`.
  - **Planner anti-cheat (Codex's catch):** Classify `gate K<j>` / `ungate K<j>` as `Wiring` (never `Actuation`), so `Live` planners must lower/raise the physical screen via pipes rather than deleting Alice's view gate.
- **Blank vs. Optional Hold-Last (`~`):** **Keep blank (`AllMask`) as the strict default, and endorse Claude's optional trailing `~` latch as a user fork (recommended yes).**
  - *Why:* ~5 lines in `Gather` (`K[j] = prevK[j]` when occluded, still emitting `VesselViewDetail(Occluded)` so Readings never confuse stale belief with current observation) unlocks true structural Sally–Anne false belief (Sally's own pipe acts on her stale word and goes to the basket) without weakening the `unseen != zero` default.

---

## 3. Wall 3 Scope — Owned Cells Only, `Pipes → Recipes`, `x`/`z` Atoms, Uniform Retirement

- **Owned finite cells only:** **100% agree (Codex & Claude).** Refusing proxies and `*` (`RecipeOnProxy` / `RecipeExteriorRefused`) avoids cross-machine taker contention and makes per-machine `_rrot[mi]` execution completely independent of machine order.
- **Phase order & atoms:** **100% agree on `Pipes (Phase 3) → Recipes (Phase 4)` + Claude's `x<r>` / `z<r>` atoms** (firings this tick / wanted firings held while gates were open). That enables pure structural causality (*"jar cracks because freezing was blocked by room"*). Also include spare recipes **`R~` + `recruit R<r>` / `cut R<r>`** (`Actuation`) so `Live`-regime planners can switch authored mixers/freezers on or off cleanly.
- **Ordered cells — decisive pick: Claude's rule (Bag + Ordered with anonymous `Id = 0` products and exact `ConsumedParcelIds` lineage).**
  - *Why not Bag-only (Codex)?* Fracture (`1 vase #5 -> 2 shards`) is a flagship W3 target and needs direct retirement lineage from `#5` without erasing `#5` into a Bag first.
  - *Why drop my R1 1-to-1 ID preservation exception?* A 1-to-1 recipe moving a carrier parcel `#9` between cells in Phase 4 would bypass Phase 3's Hold-at-rest cycle guard and could create a containment cycle! Retiring **all** consumed IDs uniformly (and blocking occupied carriers with `CarrierOccupied`) keeps Phase 4 strictly cycle-free and Bridge `I-d` simple and airtight.

---

## 4. Shared Core Hygiene Hooks — Strong Yes With Two Guardrails

1. **`PreTick` snapshot on `VesselPressureTrace` (Claude):** **Strong YES.** Permanently eliminates the M4A final-audit Bug 4 (stale `Snap(t - 1)` on timed `fill`/`plug`/`cell` edits at `t >= 1`).
   - *Guardrail:* Store sparsely (`IReadOnlyDictionary<int, VesselTickSnapshot> PreTickSnapshots`, populated only on ticks `t` where `Apply(t)` applied ≥ 1 edit, AFTER `Apply(t)` succeeds) so zero-edit traces pay zero extra allocation and `Horizon`/`Snapshots.Count` semantics remain unchanged.
2. **`VesselEditEffect` flags on `VesselEdits` (Claude):** **Strong YES.** Computing `[Flags] VesselEditEffect { None, Actuation, Wiring, Stock, Law }` directly inside `VesselEdits` eliminates string-parsing in `VesselCertify.IsFiatAction` and `VesselSkeletons.ClassifyVerb` (`IsFiatAction` becomes `(effect & (Stock | Law)) != 0`).
   - *Guardrail:* Keep a stateless `VesselEdits.ClassifyEdit(string edit)` entry point (no `VesselMachine` required) so `VesselCertify.IsFiatAction(string edit)` preserves its exact public signature and zero-mutation guarantee, and classify `add R` / `recipe`, `hold` / `mount`, `fill`, `cap`, `cell *`, and pre-filled `cell` as `Stock | Law` (`Fiat`).

---

## 5. Two-State Event-Path Generation & Milestone 4B Scope

- **Include a compact Two-State Event-Path Generation slice in Milestone 4B** right beside `W1n`–`W3n` (all above Core in `Plan/` + `Readings/`):
  - `VesselStateGoal.From` (selected cells/regions/sockets only — unselected = don't care, never zero) + `VesselReadingClause` (evaluated on the same single certified `VesselCertify.Path` replay).
  - V5 binder anchors in `VesselStaticBindingSource` (`CarrierElsewhere`, `ViewOccluded`, `RecipeInputShort`/`InputContested`, `RecipeRoomShort`).
  - `VesselEventPath.Of(cert)` chronological event projection + 3–4 end-to-end Start→End synthesis tests (e.g., Codex's freezer-jar abduction that rejects the overfull direct route and finds `drain → carry → freeze`, plus moving-screen occlusion abduction).
  - **Honest scope boundary (Codex's catch):** M4B starts from authored roots (no false promise of rotor-exact mid-run continuation); `VesselProgram.FromSnapshot` can follow later as an explicit fresh-rotor rebase.
  - **Signature motifs:** Upgrade `VesselSkeletonSignature.Motifs` from `ulong` to native integer `UInt128` (11–12 event kinds fit cleanly in `121–144`? Note: `11² = 121 <= 128`, so keep `<= 11` event kinds total: existing 8 + `Carried`, `Occluded`, `Transformed` = 11!).

### Final 3 Genuine Open Forks for User Approval

1. **Fork 1 — Destroying or erasing a container that still holds things:**
   - *Example:* Throwing a tray with cups on it into the trash (`*`) or an unsorted bin (Bag), or crushing a jar while water is still inside.
   - **Recommend (a) Block while occupied (`CarrierErasureHeld` / `CarrierOccupied`)** — must empty first; empty containers retire cleanly. *(Alternative: spill contents into parent cell if room exists.)*
2. **Fork 2 — Same-tick race between a pipe and a recipe for the last unit:**
   - *Example:* A bird pecks the last flour on the same tick the mixer tries to make dough.
   - **Recommend (a) Pipes first, then Recipes** — bird wins, mixer cleanly witnesses `InputContested` with zero half-completion. *(Alternative: Recipes first.)*
3. **Fork 3 — Occluded observer view: always blank, or optional "hold last seen" (`~`):**
   - *Example:* Sally leaves the room while the marble moves basket → box. Does her socket always go blank ("doesn't know"), or can a socket opt into `~` ("still remembers basket", still tagged `Occluded` in telemetry) so her own pipes can act on a false belief?
   - **Recommend (b) Default blank (`AllMask`), with optional trailing `~` hold-last latch** (still marked `Occluded` in telemetry). *(Alternative: blank only in V5.0.)*

*(Optional 4th check if desired: ordered recipe products anonymous `Id = 0` + `ConsumedParcelIds` lineage [recommended] vs. minting fresh unique parcel IDs for individual shard tracking.)*
