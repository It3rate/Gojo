# Milestone 4A Adversarial Cross-Check & Promotion Recommendation (Agy)

Inspected `.m4a_crosscheck/codex/` and `.m4a_crosscheck/claude/` line-by-line and compared honestly against `.m4a_crosscheck/agy/`. All three respect frozen Core V4, sole-judge `VesselCertify.Path`, zero floats/`Math`, zero English runtime literals, caller immutability, and `IVesselReplayMeter`, and all three built genuine (non-strawman) `W1`/`W2`/`W3` wall probes. Below are the concrete bugs caught, best ideas from each, and my promotion pick.

---

## 1. Adversarial Audit (Exact `file:line` Findings)

### Codex (`.m4a_crosscheck/codex/`)
1. **`TryPassage` ignores `GateClosed` and `HeadBlocked` (`Readings/ForceReadings.cs:17-19`):** Checks only `BlockedByRoom | RoomShort | RoomContested`. A stocked dam behind a closed gate (`GateClosed`) or a head-blocked ordered pipe returns `Unmet` for both `TryPassage` and `Prevent` (forcing Codex's `S1` at `VesselM4aScenarioTests.cs:16-18` to model the dam as a full cell rather than a closed gate).
2. **`WordAt` violates straddling-support honesty (`Readings/StructuralReadings.cs:119`):** Only returns `Unknown` on `AllMask`; a straddling support like `{0+, +}` under `Certain = true` against `{+}` returns definite `Unmet` instead of `Unknown(Unobserved)`, and an empty/contradictory mask `0` returns `Met`.
3. **`Inside` / `Not(Inside)` misses `Bag` unreadness and open-slot skips (`Readings/VesselReading.cs:151-159`, `StructuralReadings.cs:122-130`):** `Parcels()` returns `[]` (`Gap = None`) on a `Bag` cell, and `Inside` ignores `OpenSlotSkipCount > 0`, so `Not(Inside)` can return `Met` on a world with an unbound formal proxy.
4. **`InTime(..., ExactLastTick: true)` ignores earlier occurrences (`Readings/EpisodeReadings.cs:84`):** Evaluates only `Event.Read(e, i - 1)` without verifying the event did not already occur at `< i - 1` (or hit `Unknown` earlier).
5. **Narrow `Let`/`Despite` and machine-grouped motifs (`Readings/ForceReadings.cs:55-57, 68-78`, `VesselSkeletonSignature.cs:50, 175-178`):** `Intervention` only inspects direct 1-hop `Delivery` sources (fails on multi-hop chains); `Despite` requires `TryPassage(Resistance)` (rejecting active opposing drain pipes); `FromSamples` groups strictly by machine `Role`, so cross-machine `TendencyBlocked@M0 ≺ FlowAccepted@M1` never produces a motif; and `Static` flags empty unstocked cells as `CatalystGate`.

### Claude (`.m4a_crosscheck/claude/`)
1. **Proxy `KindMap` and `CollapseToBulk` ignored in `Count` (`Readings/VesselCaseObservation.cs:93-112`):** `ResolveCell` resolves `(machine, cell)` to `(om, oc)`, then `Count` indexes `vec[oc][k]` with the **unmapped** local kind `k`—returning the wrong kind on bijective swaps `[1,0]` and silently leaking bulk totals on `CollapseToBulk` instead of `Unknown(Unobserved)`.
2. **`SourceHeldStock` breaks on exterior `*` sources, reversible `Use` pipes, `Cost > 1`, and post-edit topology (`Readings/VesselCaseObservation.cs:229-273`, `VesselReadings.cs:57`):** `_pipeEnds` is snapshotted once before intervention edits (stale after `retarget`/`add`/`negate`), `Count(t - 1, ..., src)` returns `Unobserved` on exterior `*` (so a dam holding back an exterior river fails `TendencyBlockedAt`, `Prevent`, and `Let`!), and `TendencyBlockedAt` omits `VesselIdPressureKind.HeadBlocked`.
3. **`VesselArrival` / `VesselDeparture` discard proxy resolution and skip `OpenSlotSkipCount` (`Readings/VesselTickPredicate.cs:104-107, 129-132`, `VesselCaseObservation.cs:177-214`):** `PulseTick` discards `out ownerMachine, out ownerCell`, then `ArrivalsAt`/`DeparturesAt` query the raw proxy coordinates—always returning `0` on bound proxy cells! Neither `Arrival` nor `Bypass` checks `OpenSlotSkipCount > 0` on negative claims.
4. **Minor edge cases (`VesselReadings.cs:48-50`, `VesselEpisodeReadings.cs:113`, `VesselDegreeReadings.cs:106`, `VesselSkeletonSignature.cs:140, 156, 159`):** Hardcoded `Cell(0, 0)` anchor fails if `M0` has 0 cells; `VesselInTime` takes a static `int Deadline` instead of a dynamic `VesselTickPredicate` closing boundary; `VesselRatio` misses `Denominator <= 0`; `VesselAllOf([])` returns `Met` instead of `Unknown(AbsentRole)`; and `StaticFlags` over-fires `BypassRoute` on non-rejoining forks (`outDeg >= 2`) and `OneWayLatch` on every ordinary terminal sink cell (`hasIn && !hasOut`, even with no gating landmark).

### Honest Self-Critique of Agy (`.m4a_crosscheck/agy/`)
- Monolithic evaluator (`VesselReadingEvaluator.cs`) vs. Claude's clean polymorphic files; `LetReading` checks `IsFiatAction` + supply removal rather than Claude's transitive delivering-chain pressure check; `HasSourceTendencyAtStartOfTick` (`:707`) checks total `N >= Cost` rather than per-kind `Vec` on masked `K >= 2` pipes; `VesselSkeletonSignature` uses `HashSet<VesselEventMotif>` instead of a zero-allocation 64-bit `ulong` bitmask; and `W1`–`W3` + hygiene tests are less exhaustive than Claude's.

---

## 2. Best Ideas to Steal from Each

- **From Claude:** Clean 8-file polymorphic `Readings/` architecture; single batched `VesselCertify.Path` replay across deduplicated interventions (`VesselReadings.Observe`); transitive upstream delivering-chain `VesselEnablement` (`Let` vs. `Make` purely from pressure/flow); locus-collapsed 64-bit `ulong` `VesselSkeletonSignature` + `VesselThen` motif chaining; deepest `W1`–`W3` wall probes (especially `W3a` rival-consumer `SourceContested` race and `W1a` empty-tray invisibility) and `H1`–`H3` hygiene gates (reflection meter check + live-ticked caller check + strict literal scanner).
- **From Codex:** Vacuous `VesselOrderClause` anchor (never assumes `Cell(0, 0)` exists); `Or.Signature = Intersect` (tighter disjunction hint); `ReadingGap` / `Overdetermined` discipline and compact multi-arm shared-meter tests.
- **From Agy:** Proxy `ProxyKindMaps` + `CollapseToBulk` honesty in `ReadCellCount` and `EvalCrossingWindow`; dynamic `ClosingBoundary` predicate in `InTimeReading` (`tArr == tClose - 1`); exterior `*` + `HeadBlocked` support in `FirstResistancePressureTick`; exact rejoining-detour `HasBypassRoute`, landmark-gated `OneWayLatch`, and traversal-aware `Entry ≺ Exit` onset separation; `WithInstrument(RequireConserved: false)` wear-out distinction.

---

## 3. Promotion Recommendation

**Base to promote:** **Claude** (cleanest modular architecture, strongest `Let`/`Make` agency law, best 64-bit motif signature + `VesselThen` chaining, and strongest 52-case oracle, `W1`–`W3`, and `H1`–`H3` test suites).

**5 Concrete Cherry-Picks During Synthesis:**
1. Fix `VesselCaseObservation.Count` (map `ProxyKindMaps` + refuse `CollapseToBulk` as `Unobserved`, from Agy/Codex) and fix `VesselArrival`/`VesselDeparture` to pass resolved `(om, oc)` + check `OpenSlotSkipCount > 0` on negative/bypass claims (from Agy).
2. Fix `TendencyBlockedAt`/`SourceHeldStock` to support exterior `*` sources, `HeadBlocked`, per-kind `Vec` stock, and live post-edit pipe ends (from Agy).
3. Replace hardcoded `Cell(0, 0)` anchor with Codex's vacuous `VesselOrderClause` (or Agy's safe cell finder), guard `VesselRatio` against `Denominator <= 0` and empty `VesselAllOf`, and add a `VesselTickPredicate ClosingBoundary` overload to `VesselInTime` (from Agy/Codex).
4. Tighten `VesselSkeleton.StaticFlags` so `BypassRoute` requires a rejoining detour and `OneWayLatch` requires a gating landmark (from Agy/Codex), and handle reversible `Use` pipes in `Ends(p)`.
5. Cherry-pick Agy's `S1` dry-bed/despite/wear-out assertions and Codex's `AnotherIndividual` kind-frame + shared-meter multi-arm tests into the unified M4A test suite.
