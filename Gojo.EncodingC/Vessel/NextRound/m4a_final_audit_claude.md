# M4A Final Synthesis Audit (Claude)

I audited the files in `.m4a_final_audit/` by reading them against frozen Core `V 4`. I made no source changes and ran no tests.

## 1. Verdict: **FIX FIRST**

There is one genuine soundness bug (B1), which can be triggered with allowed probe edits. B1 was already in my original implementation, so it is not a synthesis regression. Patch 2 claims to cover "live post-edit pipes" but does not cover post-edit *stock*. B2 is a smaller semantic mismatch in the new `VesselInTimeByBoundary`.

## 2. Confirmed bugs

### B1. Tendency checks read stock from before a timed edit

**Where:** `Readings/VesselCaseObservation.cs:302-318` (`SourceHeldStock`), with stock read at `:340-344` (`EndpointCanPay` → `Snap(prevTick)`).

**Cause:**
- Core (`VesselPressure.cs`, the record loop) runs `Apply(t)`, the timed edits at `@t` for `t ≥ 1`, *after* it captures `Snapshots[t-1]`.
- The pressure events for tick `t` are then sampled from the **post-edit** counts (`n0` is computed after `Apply(t)`).
- `SourceHeldStock` judges a `GateClosed`/`SpareInactive` event at tick `t` against `Snapshots[t-1]`, which is the **pre-edit** stock.
- `BuildCasePipesByTick` correctly replays the post-edit *pipes* for tick `t`, but nothing reconstructs post-edit *stock*.

**Trigger:**
- World: `C 4 4 / C 4 0 / P 0-1 1 ?L0:+ / L n1 9`, with probe `fill 0 0` at `@2` (the timed drain used in W3a, `VesselM4aWallProbeTests.cs:247`).
- At tick 2 the source is dry and the gate is closed, yet `Snapshots[1].N[0] = 4`.
- So `VesselTendencyBlocked(0,0).At(obs, 2)` is **Met**: a dry-bed false positive.
- The same false positive then spreads to:
  - `BlockedOffer(Sustained)` over `[1,2]`, which is Met when it should be Unmet;
  - the Before-case "pressed" check in `VesselEnablement`, which can flip Let↔Make;
  - `TendencyBlocked` onsets and motifs in the signature.
- The mirror case is a timed `fill 0 4` on a dry bed at `@t`: the real tendency at tick `t` is missed.
- No regression test covers a stock edit at `t ≥ 1`. `CrossCheck02` only covers pipe edits.

**Minimal fix:** at an edited tick `t ≥ 1`, compute the pre-tick stock exactly by conservation instead of using `Snapshots[t-1]`:
- `pre(t) = Snapshots[t].N[oc] − Σ in(t) + Σ out(t)`, using `Transfers` at tick `t` (`TypedTransfers` for `Vec`).
- For ordered cells, rebuild the head from `Snapshots[t].Parcels` plus that tick's `UnitTransfers`.
- If that's too much, a simpler fallback: record in `BuildCasePipesByTick` which ticks had a timed edit, and on those ticks:
  - make `VesselTendencyBlocked.At` return `Unknown(Unobserved)` for gate- or spare-based evidence;
  - make `TendencyBlockedAt` return `false` there.
- Add a regression test: the drain at `@2` above must not give a tendency at tick 2, and a refill at `@2` on a dry bed must (or must be Unknown under the fallback).

### B2. `VesselInTimeByBoundary` ignores `Start` for the predicate

**Where:** `Readings/VesselEpisodeReadings.cs:121-135`.

**Cause:** `Start` limits only the boundary scan. The predicate is delegated to `VesselInTime(Predicate, deadline, …)`, which scans from tick `0` (`:150`).

**Trigger:**
- `Start = 3`, the predicate occurs only at tick 1, and the boundary occurs at tick 5.
- The result is **Met**: an occurrence *before* the episode started counts as being "in time" for it.
- With `Just = true` and the first occurrence before `Start`, an otherwise "just" occurrence becomes **Unmet**.

**Minimal fix:** give `VesselInTime` a `Start` parameter (default `0`) and loop `for (t = Start; t <= Deadline - 1; …)`. Pass `Start` through at `:135`.

## 3. Verification of the 8 synthesis patches

1. **ISSUE (B1).**
   - The anchor is correct: the vacuous `VesselOrderClause` is used when `ticks ≥ 1`, and the cell-count fallback when `ticks == 0`.
   - `BuildCasePipesByTick` matches Core's order exactly: it applies `@0` before init and `@t` before tick `t`, on clones that have no `State`, so the caller is untouched.
   - It does no string parsing.
   - But the replay restores post-edit pipes only, not post-edit stock.
2. **PASS, apart from B1.**
   - `ResolveCell(allowExterior)` is correct.
   - The `Count` kind projection uses `TryClassifyKindMap`'s local→owner `rmap`, and a `CollapseToBulk` proxy gives `Unobserved`.
   - `ReadUseStep` matches Core `VesselMachine.Step` bit for bit.
   - `EndpointCanPay` matches V4: typed `Cost` is fixed at 1, the per-kind `vec[sk] >= Cost` check matches `RuntimeV4:308`, ordered cells require `Cost == 1` and use the head kind, and an exterior source counts as always able to pay.
3. **PASS.** `PulseTick` resolves to `(om, oc)`, with the exterior allowed. `ArrivalsAt`/`DeparturesAt` then match owners directly. Tick 0 gives a definite Unmet.
4. **PASS / ISSUE (B2).**
   - In `FirstStop`, a stop that is Unknown at `u` only lets the prefix `[Start, u-1]` falsify the state. This is correct for both `Until` and `WhileNot`.
   - `VesselInTimeByBoundary` has the `Start` defect described in B2.
5. **PASS.** The guard `Denominator <= 0 → Unknown(Refused)` comes before the `long` cross-multiplication.
6. **PASS.**
   - The delivering chain respects time: each upstream hop must happen no later than the downstream hop's limit, and the limits only grow, so the search terminates.
   - The "pressed" check is bounded per pipe by `maxTick`.
   - `Because`: a starved `Alone` or `Neither` arm stays `Unknown(BudgetExhausted)` and never becomes Unmet.
7. **PASS.**
   - `ComponentOf` builds the proxy/socket peer graph, and every onset's `LocusA` is a machine, so pairing is scoped to components.
   - Mark transitions to or from `AllMask` are ignored.
   - `Project` covers `VesselInTimeByBoundary`.
   - Relabel invariance is kept, because cell and pipe loci never enter the motif bits.
8. **PASS.**
   - H1 checks that string literals contain no letters, with interpolation holes stripped. The only runtime literal, `VesselIntervention.Key`, is `"|"` plus `"@:"` around holes, so it passes.
   - H1 also asserts `certifyCallCount == 1`.
   - W2b's gated relay asserts a definite false zero, never `AllMask`.
   - `CrossCheck01–07` cover each earlier cross-check finding. The only gap is the missing stock-edit test noted under B1.
