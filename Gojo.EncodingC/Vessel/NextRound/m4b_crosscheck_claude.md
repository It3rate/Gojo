# M4B adversarial cross-check (Claude)

**Method:** static reading only. I diffed every snapshot under `.m4b_crosscheck/{codex,claude,agy}/` against the baseline `HEAD` (`8e7fc892`) files. No probe builds were run, so every finding below comes from the code. Where a finding is inferred and not visible in the snapshot, the entry says so.

**Self-review disclosure:** I wrote the `claude` implementation. I list my own bugs first in its section and apply the same severity scale to all three.

**Severity scale:**
- **High:** wrong Core state or a hygiene gate broken.
- **Medium:** wrong witness or wrong planner guidance, or silent loss of information.
- **Low:** an edge case or a mislabel.
- **Nit:** cosmetic or performance only.

---

## 1. Vote for synthesis base: **claude**, with codex a close second

**Why claude:**
- **Gates kept untouched.** It is one of two implementations that keep every historical gate as it was:
  - the M1 six-file `Plan/` gate;
  - the M4A H1–H3 checks;
  - exactly one `VesselCertify.Path(` call in `Readings/`.
- **The Core pressure semantics match the spec formulas.** Codex and agy both deviate on these:
  - `InputContested` iff `n0Vec − recipeUsed ≥ need`;
  - `Z` counts payable batches only.
- **It has by far the strongest tests:** 22 Core V5 + 9 scenario + 6 event-path tests, against codex 9 + 4 + 3 and agy 5 + 7 + 3. The extra tests include:
  - a verbatim legacy oracle for fiat parity over 46 edits;
  - checks for prevK order independence, no same-tick chaining, and the producer being untouched by an observer's screen;
  - a P3 ordering proof.
- **No cross-machine coupling.** A V5 feature on one machine never changes another machine's behaviour. Codex's `v5WorkBound` does (see codex finding 2).

**Why codex is close:**
- It has the cleanest Core architecture: V5 logic sits in `VesselV5Types.cs`, with 14-line hooks in `RuntimeV4`.
- It has several fixes the other two lack: `R!` round-trip, unbounded `KOccluded`, the `VesselCollapse` guard, cross-part carrier stitching, multi-intervention reading arms, and a truly lazy `PreTickSnapshots`.
- Most of the cherry-picks in §3 come from codex.

**Why not codex as base:**
- It inferably loosened the Plan gate.
- Its tests are thin.
- It has the `v5WorkBound` coupling.
- It misclassifies contested input.
- Its tick-path code is dense and LINQ-heavy.

Porting codex's six fixes into claude is lower risk than porting claude's semantics and tests into codex.

**Agy is last.** It has a Core-state bug (Z overcount), silent occlusion loss at 32 or more sockets, and silent carrier aliasing on stitch.

---

## 2. Confirmed bugs and weaknesses by model

### codex

| # | Sev | Where | Trigger and effect |
|---|---|---|---|
| 1 | **High (hygiene)** | `codex/Plan/VesselEventPath.cs` (new 7th Plan file) | `VesselM1RepairTests.TargetD` asserts `Assert.Equal(6, planFiles.Length)`. Codex is green with 7 files, so that gate must have been edited. The test itself is not in the snapshot, so this is **inferred**. Codex's report says the scan "includes the new Plan file". The arena explicitly forbids loosening this gate. |
| 2 | Medium | `codex/Core/VesselRuntimeV4.cs:662,670` | `cellEnforcesCap = v5WorkBound \|\| …`, where `v5WorkBound = Machines.Any(m => m.HasV5)`. A single hold, gate or recipe *anywhere* makes every plain K=1 Bag→Bag pipe in the world count against `MaxQuantumWorkPerTick` (4096). Example: a 5000-wide K=1 source on an untouched machine gets capped once another machine gains a `^id`. This is non-local semantics, and it also changes `WorkCapped` witnesses in stitched worlds. |
| 3 | Medium | `codex/Core/VesselV5Types.cs:352` | `failure = prior >= need \|\| start[c][k] >= need ? InputContested : InputShort`. If a rival **recipe** drained post-pipe stock (`start ≥ need`, `stock < need`), the result is `InputContested`. That falsely blames a pipe, and the binder's contested anchor then proposes cutting pipes that took nothing. The spec formula is `n0Vec − recipeUsed ≥ need`. |
| 4 | Medium | `codex/Nouns/VesselBodyKey.cs:175` (unchanged) | `RenumberCells` drops `Holds`, `Recipes`, `SocketGates` and `InRegion.RegionCell`. The renumbered machine silently loses every V5 law. |
| 5 | Low | `codex/Core/VesselV5Types.cs:246-249` | An unresolvable carrier in the destination ancestry (`!_carrierLocations.TryGetValue`) is reported as `HoldInMotion`. It should be `UnknownCarrier`, or the move should be refused structurally. |
| 6 | Low | `codex/Core/VesselV5Types.cs:188` | The recipe rotor is `Dictionary<VesselMachine,int>`, keyed by object reference. Any path that replaces a machine instance (rollback clone or rebuild) silently resets fairness to 0. Claude and agy use a per-index `_rrot`. |
| 7 | Low (test) | `codex/Tests/VesselM4bEventPathTests.cs:53-54` | The P3 goal adds `Not(HoldsAt(InRegion(jar, freezer), 1))`. This is goal-side shaping that restricts *when* the carry may happen, so P3 is a weaker "discovery" than an unconstrained "freeze it" goal. P1 and P2 are clean `VesselPlanner.Plan(…, Live)` discoveries. |
| 8 | Nit | `codex/Core/VesselV5Types.cs:287-389`, `VesselRuntime.cs:837` | The per-tick path allocates through LINQ (`Select(...).ToArray()` and `GroupBy`, every tick, per machine), and `KOccluded` copies a `HashSet` every tick. Style is dense (`for(var mi=0;…)`), unlike the repo's conventions. `SettleRecipes` throws without the `enforceBridgeAsserts` guard. It is only reached when there are no structural refusals, so this is low risk. |
| 9 | Weakness | tests | Only 9 Core V5 tests: no fiat-parity oracle, no prevK order-independence test, and no >31-socket test, even though the unbounded `KOccluded` is its selling point. |

### claude (mine)

| # | Sev | Where | Trigger and effect |
|---|---|---|---|
| 1 | **Medium** | `claude/Core/VesselText.cs:681,408` | The writer emits `r.Active ? "R " : "R~ "`, which causes three problems:<br>• (a) `cut R0` on a plain recipe writes `R~ …`, which re-parses as **Spare** (inactive, so not re-enabled, but its `SpareInactive` pressure and `recruit` semantics change).<br>• (b) A recruited spare writes `R …` and loses both `Spare` and its `^trigger`s.<br>• (c) Because `WorldRevisionOf` hashes `VesselText.Write`, a cut plain recipe and an untriggered spare get the **same revision**.<br>Codex's `R!` / ` +` encoding fixes all three. |
| 2 | Medium | `claude/Core/VesselV4Types.cs:13`, `VesselRuntimeV4.cs:232`, `Readings/VesselCaseObservation.cs:270` | `KOccluded` is an `int` bitset, so gated sockets with index ≥ 31 are **refused** (`InvalidViewGate`). The refusal is honest and does not wrap silently, but it is an artificial hard limit. Codex's `HashSet<int>` removes it. |
| 3 | Medium | `claude/Core/VesselCollapse.cs:107` (unchanged) | `Analyze` ignores V5. A world whose only "ordered" feature is a hold, or a recipe that changes kind (`0#0 -> 0#1`), still reports `CanCollapseToK1`/`Typed`. Collapsing a kind-transforming recipe to K=1 is unsound. Codex adds `\|\| m.HasV5`. |
| 4 | Medium | `claude/Nouns/VesselBodyKey.cs:175` (unchanged) | Same as codex #4: `RenumberCells` drops V5 laws. Agy fixed this. |
| 5 | Low | `claude/Core/VesselStitch.cs:369-372` | A hold whose carrier lives in *another* part becomes `^0`, which is refused as `UnknownCarrier`. That is safe, but it rejects legitimate cross-part membership. Codex resolves it when the carrier is unique and refuses when it is ambiguous. |
| 6 | Low | `claude/Plan/VesselCertify.cs:610-611` | A `VesselReadingClause` that names a non-factual intervention returns `Unobserved`. It should return `Refused`, as agy does, or be supported, as codex does. `Unobserved` invites the binder to anchor on it. |
| 7 | Low | `claude/Core/VesselRuntimeV4.cs:1700` | On `WorkCapped`, `capped = true` stops recipe evaluation on every later machine. Only the first capped recipe gets a detail; the rest fall silent with no `WorkCapped` witness. |
| 8 | Nit | `claude/Core/VesselPressure.cs:197` | `PreTickSnapshots` always allocates an empty `Dictionary`. Codex allocates lazily (`preTick ??= []`). |

### agy

| # | Sev | Where | Trigger and effect |
|---|---|---|---|
| 1 | **High (Core state)** | `agy/Core/VesselRuntimeV4.cs:1471-1472` | `zArr += heldWanted` with `heldWanted = Width − X`. Example: Width 3, stock pays one batch, room short gives **Z = 3** instead of 1. `Z` must count *payable* room-blocked firings only (the arena check 3). The value lands in machine state through the `z<r>` atom, so marks, readings and planners see a wrong value. |
| 2 | Medium | `agy/Core/VesselRuntime.cs:926-927,975`, `Readings/VesselCaseObservation.cs:267,289` | `if (j < 32) KOccluded \|= 1 << j`. Socket index 31 sets the sign bit, which is tolerated. Sockets ≥ 32 are **silently** not marked: `K = AllMask` and a `ViewDetail` is logged, but `KOccluded` misses the bit. `SocketWord` then reports `Unobserved` instead of `Occluded`, and `VesselViewOccluded` returns false. Validation does not refuse this case. |
| 3 | Medium | `agy/Core/VesselStitch.cs:369-377` | In `StitchWithRebase`, a hold whose carrier is not in the part's own map **keeps its old ID**. After rebasing, that ID can name a different parcel in another part, which is silent aliasing of containment. |
| 4 | Medium | `agy/Core/VesselRuntimeV4.cs:1450` | `wasEnoughAtStart = n0Vec ≥ Need·(X+1)` ignores rival-recipe draws, so a recipe-vs-recipe loss is labelled `InputContested`. This is the same misattribution as codex #3. |
| 5 | Medium | `agy/Core/VesselText.cs:684-705` | Same round-trip loss as claude #1: there is no `R!`, and a recruited spare drops `Spare` and its triggers. |
| 6 | Low | `agy/Core/VesselEdits.cs:73` | `ClassifyEdit("cell ? 3,1")` returns `Wiring` (non-fiat). The legacy `IsFiatAction` scanned the tokens after `?` and returned fiat for non-zero stock. This breaks the arena's 100%-parity requirement on an edge case. |
| 7 | Low | `agy/Plan/VesselCertify.cs:739` | A non-Met reading clause, including `Unobserved` and `Open`, carries the definite word `Bit(After)` instead of `AllMask`, so an unknown looks certain downstream. |
| 8 | Low (test) | `agy/Tests/VesselM4bEventPathTests.cs:134-140` | P3 asserts the drain, carry and freeze events only as **set membership**. It never asserts drain ≺ carry ≺ freeze, so "drain before freezing" is not actually proven. |
| 9 | Weakness | tests | Only 5 Core V5 tests, and no parity oracle for `ClassifyEdit`. |

### Shared to all three (not a differentiator)

- `VesselBodyKey.SerializeWithPermutation` (canonical body key) encodes no holds, recipes or view gates. Two bodies that differ only in V5 laws get the same key. This is pre-existing V3-era scope, but it should be extended.
- Hold-at-rest is carrier-only in all three, matching the arena wording "any carrier unit". The moving set is frozen over **all** offers before filtering. Simultaneous two-box swaps are held. The depth check is destination depth plus subtree height, and is equivalent in all three.
- An unread (`AllMask`) gate operand closes the view regardless of `Certain` in all three, in both `Gather` and `SampleSocket`. `SampleSocket` reads socket-ref gates against the current K in all three.
- `gate K` / `ungate K` are `View|Wiring`, classed as Rewire and never Live. No anchor in any model proposes them.
- Recipes in all three use a phase-start budget: stock only ever decreases and room only shrinks by positive net, so there is no same-tick chaining and no borrowed freed room.
- All three keep exactly one `VesselCertify.Path(` call in `Readings/` and have no floats or `Math` in V5 code. P1 and P2 in all three are genuine `VesselPlanner.Plan(…, Live)` discoveries.

---

## 3. Cherry-picks to merge into the claude base

1. **From codex: `R!` and ` +` recipe serialization.** Parse `R!` and write `R!` / `R~` / `R … +` (codex `VesselText.cs:626-631`, `VesselModel.cs:606-609`). Add a round-trip and `WorldRevision` distinctness test for cut, spare, and recruited spare.
2. **From codex: unbounded `KOccluded` (`HashSet<int>`)**, including copies in `Clone` and in new-state construction, plus `GateHolds` and `ReadUseStep` checks for occluded socket operands (codex `VesselCaseObservation.cs:397`). Then drop `MaxGatedSockets` and add a test with 40 gated sockets.
3. **From codex: the `VesselCollapse` guard** `m.HasAnyOrderedCell || m.HasV5`.
4. **From agy: `VesselBodyKey.RenumberCells` V5 remapping** (holds, recipes including gates and triggers, socket gates, `SubjectCell`/`RegionCell`). Also extend `SerializeWithPermutation` with V5 laws.
5. **From codex: cross-part carrier resolution in `StitchWithRebase`.** Resolve when the carrier is unique across parts, and refuse `UnknownCarrier` when it is ambiguous (codex `VesselStitch.cs` +373-386).
6. **From codex: multi-intervention `VesselReadingClause` arms**, deduplicated inside the single `Path` call (codex `VesselCertify.cs:104-136`). Until that lands, return `Refused` and not `Unobserved` (claude #6).
7. **From codex: lazy `PreTickSnapshots`** (`preTick ??= []`).
8. **Keep from claude:**
   - the spec-exact `InputContested` formula and payable-only `Z`;
   - per-index `_rrot`;
   - no `v5WorkBound`;
   - the I-e check gated by `enforceBridgeAsserts`;
   - the six-file Plan gate untouched;
   - the legacy fiat oracle test.
9. **Fix in the base:** emit `WorkCapped` for every remaining open recipe after the cap (claude #7).
10. **Tests to add during synthesis:**
    - agy's Z regression (Width 3 with one payable batch gives Z = 1);
    - a rival-recipe test asserting `InputShort` vs a pipe-loss test asserting `InputContested`;
    - a test that a hold in a world with a 5000-wide K=1 source leaves that source uncapped (this guards against codex #2);
    - an ambiguous cross-part stitch test that expects a refusal.
