# M4B final synthesis audit (Claude)

**Method:** static reading only. I diffed every file under `.m4b_final_audit/` against my own M4B build in this worktree, which was the synthesis base. That isolates the 11 synthesis patches exactly. No builds or tests were run.

## 1. Verdict: **FIX FIRST** (one real bug and two small fixes, each a few lines)

Everything else in the synthesis is sound.

## 2. Confirmed bugs and regressions

### B1 (Medium): a hypothetical reading arm can force the whole certificate to Unresolved

**Where:** `Plan/VesselCertify.cs:332-333, 362, 413-414, 501, 515, 535`.

**Problem:**
- Patch 10 appends synthetic arm cases (`ci ≥ authoredCaseCount`) to `goal.Cases` and runs them through the ordinary per-case loop.
- Every hard-refusal site in that loop sets `anyHardRefusal`, `topRefusal` and `firstRefusedStep` without checking whether the case is authored or synthetic.
- After the loop, the arm's *terms* are removed (`allTerms.RemoveAll(t => t.CaseIndex >= authoredCaseCount)`), but `anyHardRefusal` stays set. The overall result is then forced to `Unresolved` with `EditRefused`.

**Trigger:** a `VesselReadingClause` such as
```
AllOf([ HoldsAt(p, 3), HoldsAt(p, 3, VesselIntervention.Of(new(0, 0, "fill 9 1"))) ])
```
on a machine with fewer than 10 cells (or any intervention edit that is refused in that world).
- The `@0` probe is refused in the arm (lines 350-363), so the certificate becomes `Unresolved / EditRefused`.
- The correct outcome is that only that arm's observation is `Unknown(Refused)`. That is what M4A `VesselReadings.Observe` gives, and an `AnyOf` could still be decided as Met.

**A worse variant:** a planner path step that is refused only in the arm's world sets `firstRefusedStep` (line 414). The planner then prunes a path that is valid in the real (factual) run.

**Minimal fix:** guard each of the eight assignments with `if (ci < authoredCaseCount)`. The arm keeps `pressures[ci] = null`, so the merge already builds `Unknown(Refused)` for it through `ObservationOf(…, null, …)`.

### B2 (Low-Medium): in multi-intervention readings, the merged observation doesn't match the run that was recorded

**Where:** `Plan/VesselCertify.cs:599-614`.

**Problem:** `factualEdits = [.. Probe, .. pathEdits]` and `armEdits = [.. arm.Probe, .. pathEdits]` are passed to `ObservationOf(machines, …)`. They differ from the run that produced the trace in two ways:
- (a) They **omit the `InertMachines` cuts.** The recorded run cut every pipe on those machines (line 427-431).
- (b) They put **probe edits before path edits** at the same tick. The recorded run uses "path steps precede probe steps at equal ticks" (line 433).

The resulting pipe-by-tick map (`pipesByTick`, which feeds `SourceHeldStock` and other pipe predicates) can then contradict the trace.

**Trigger:**
- A case with `InertMachines = [1]` and a two-arm reading over a held-source predicate on a pipe of M1. The observation treats the pipe as present, but the trace ran with it cut.
- Alternatively, path `cut 0 @2` together with probe `recruit 0 @2`.

The single-case path (`EvaluateReading` at line 747) is unaffected, because it receives the loop's own `caseMachines`/`caseEdits`.

**Minimal fix:** in the loop, store each case's `caseMachines` and `caseEdits` (`List<…>` indexed by `ci`). Pass those to `ObservationOf`, for both the factual case and each arm, instead of rebuilding the lists.

### B3 (Low, latent; introduced by patch 2): previous and new states share one `KOccluded` set

**Where:** `Core/VesselRuntimeV4.cs:1505`.

**Problem:**
- `KOccluded = prev.KOccluded` used to be a value copy of an `int`. It is now a shared `HashSet` reference.
- `Gather()` then calls `Clear()`/`Add()` on that set in place (`VesselRuntime.cs:844,856`).
- So the previous `VesselMachineState` object's occlusion changes after the fact. That affects `prevs[mi]`, and any caller that kept a reference to `m.State` across `Tick()`.
- This is harmless today: `Judge` runs before `Gather`, and snapshots `Clone()`. Still, it breaks the expectation that a state object is never modified after the fact.

**Minimal fix:** set `KOccluded = null` at line 1505. `Gather()` recomputes the occlusion of every socket from scratch right after that.

## 3. 10-patch checklist

1. **`VesselEdits`: PASS.**
   - The `spare R` guard, `!(op == "spare" && args[0] == "R")`, avoids `m.Pipes[^1]`.
   - `isV4Context` covers `socket … ?gate`, `landmark in` and `^` suffixes.
   - Live `gate`/`ungate K` sets `pluggedSocket`, which leads to `Sync`, then `SampleSocket`.
   - `cell <cap> <n> ^id` appends the hold in both scalar and vector branches.
   - `CellEffect` adds `Containment`; `CellCreatesStock` skips `^`. Legacy fiat parity holds: legacy rejected the `^1` token as non-zero stock, which was fiat, and the new code also gives fiat.
   - Every verb in `Plan` appears in the `ClassifyEdit` table.
2. **`KOccluded`: PASS, with B3.**
   - `HashSet<int>?` with `IsSocketOccluded` is in place, and `Clone` deep-copies.
   - `Gather` clears unconditionally, and `SampleSocket` removes at the top.
   - `MaxGatedSockets` is removed from types, validation and edits.
3. **`R!` / `R~ … +`: PASS.**
   - Head is `Spare ? R~ : Active ? R : R!`; `+` iff spare and active; triggers are written for any spare.
   - `^trigger` on `R`/`R!` is refused.
   - All four states write distinct text, so `WorldRevisionOf` is distinct.
4. **`StitchWithRebase`: PASS.**
   - Two passes: the local map is tried first; a carrier found in exactly one other part is used; otherwise the hold gets `0` and `UnknownCarrier`.
   - `maps[mi]` lines up with `rebasedParts[mi]`.
5. **`VesselCollapse`: PASS.** `UsesV5` covers holds, socket gates, recipes, `in` marks and `x`/`z` atoms.
6. **Lazy `PreTickSnapshots`: PASS.** `preTick ??= []`, with the shared read-only `EmptyPreTick` used otherwise. Readings only call `TryGetValue` on it.
7. **`RunRecipes` WorkCapped: PASS.**
   - Cost is summed as `long`; the comparison against the remaining budget is done in `long`; the detail amount is clamped.
   - `blocked[idx] = true; continue` means every remaining open recipe on every machine gets its own `WorkCapped` detail.
   - The loop still terminates.
8. **`VesselBodyKey`: PASS.**
   - `RenumberCells` remaps holds, `RegionCell`, socket gates and recipes, including gates, triggers and `Active`.
   - Both serializers emit `HD`/`KG`/`R`/`IR`.
   - The V4 serializer alpha-ranks local carrier IDs. Cross-machine IDs stay as negative raw IDs, which can only keep two equivalent bodies apart, never merge different ones.
9. **Readings: PASS.**
   - `IsSocketOccluded` is used in `SocketWord`.
   - The three carrier-guard kinds were added to the order-blocked tendency.
   - `ComponentOfSnapshot` adds edges from a hold's machine to its carrier's host machine.
   - `FromPredicate` returns `Empty` for membership readings. The `RideAlongCarrier` flag still comes from the topology (`Holds.Count > 0`).
10. **Plan: ISSUE (B1, B2).**
    - `ClassifyVerb` delegation is correct: an empty or unknown verb is Fiat, exactly `Actuation` is Actuate, and `gate`/`ungate K` and `socket ?gate` are Rewire, never Live.
    - The Plan folder still has 6 files.
    - `GaugeCells` follows a socket to the landmark its peer publishes, without recursion risk because the peer ref is never a socket.
    - The arm merge has B1 and B2.
