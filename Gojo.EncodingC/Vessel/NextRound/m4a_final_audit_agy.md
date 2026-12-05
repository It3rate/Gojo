# Milestone 4A Final Synthesis Adversarial Audit (Agy)

## 1. Verdict

**`FIX FIRST`**

The 8 cross-check patches closed the earlier cross-check defects cleanly for static/t=0 worlds, and all hygiene/sole-judge/Core-V4-untouched gates hold. However, line-by-line audit surfaced **6 concrete, reproducible bugs** (1 unhandled `IndexOutOfRangeException` crash, 1 signature-projection soundness break on flagship `Bucket`/`Knife` readings, and 4 Kleene/temporal/causal soundness bugs). All 6 have small, surgical fixes.

---

## 2. Confirmed Bugs / Regressions

### Bug 1 [CRITICAL — Crash]: `VesselSkeleton.Onsets` throws `IndexOutOfRangeException` on timed `cell` edits
- **File & line:** `Readings/VesselSkeletonSignature.cs:298`
- **Root cause:** Line 290 guards `k < lNow.Length && k < lPrev.Length` when comparing `L` across ticks `t - 1` and `t`, but line 298 indexes `snaps[t - 1].States[mi].N[c]` without checking `c < snaps[t - 1].States[mi].N.Length`. When a timed probe edit at `t >= 1` appends a full cell (valid in Core V4 `VesselEdits.cs:476`), `snaps[t].Topology[mi].Cap.Count` and `snaps[t].States[mi].N.Length` grow by 1 while `snaps[t - 1].States[mi].N` still has the shorter length.
- **Concrete trigger:**
  ```csharp
  var m = VesselParser.Parse("T 3\nM\nC 4 0\n").Machines;
  VesselSkeleton.Extract(m, 3, intervention: VesselIntervention.Of(new VesselTimedEdit(0, 2, "cell 4 4")));
  // At t=2, c=1: snaps[2].States[0].N[1] == 4 == cap, then snaps[1].States[0].N[1] throws IndexOutOfRangeException.
  ```
- **Minimal fix (`VesselSkeletonSignature.cs:298`):**
  ```csharp
  if (c < snaps[t].States[mi].N.Length && snaps[t].States[mi].N[c] == cap
      && (c >= snaps[t - 1].States[mi].N.Length || snaps[t - 1].States[mi].N[c] != cap))
      now.Add((VesselSkeletonEvent.Filled, mi, c));
  ```

### Bug 2 [HIGH — Signature Soundness]: `VesselSkeleton.Project(VesselOccursIn)` falsely rejects `Met` consecutive-tick pulse readings (including `Bucket` `S2d` and `Knife` `S3b`)
- **File & line:** `Readings/VesselSkeletonSignature.cs:352-354`
- **Root cause:** `Onsets` (`VesselSkeletonSignature.cs:303`) stutter-collapses consecutive ticks (`!prev.Contains(key)`), so a pulse (`VesselArrival`, `VesselDeparture`, `VesselPipeFlow`, `VesselTendencyBlocked`) firing on consecutive ticks `t = 1, 2, 3, ...` emits only **one** onset (at `t = 1`), never producing `Motif(e, e)`. Yet `Project(VesselOccursIn)` requires `Motif(e, e)` whenever `o.Min >= 2`. Separately, when `o.Min <= 0` (e.g., an absence claim `Min: 0, Max: 0`), line 354 still emits positive flags/events from `FromPredicate(o.Predicate)` instead of `Empty`.
- **Concrete trigger:** On `Bucket` (`T 8\nM\nC 5 0\nC 9 9\nP 1-0 1\n`) with `r = new VesselOccursIn(new VesselArrival(0, 0), new VesselTickWindow(1, 8), Min: 2)` (same for `Knife` `S3b` `Min: 3, Max: 3`):
  - `VesselReadings.Evaluate(Bucket, 8, r).Result.Truth` is **`Met`** (arrivals at `t = 1..5`).
  - `Onsets` emits `Entry(0, 0)` only at `t = 1` (`t = 2..5` stutter-collapse), so `HasMotif(Entry, Entry)` is `false`.
  - `VesselSkeleton.Extract(Bucket, 8).Satisfies(VesselSkeleton.Project(r))` returns **`false`**!
- **Minimal fix (`VesselSkeletonSignature.cs:352-354`):**
  ```csharp
  VesselOccursIn o when o.Min <= 0 => Empty,
  VesselOccursIn o => FromPredicate(o.Predicate) is var p && o.Min >= 2 && !o.Predicate.IsPulse && p.FirstEvent is VesselSkeletonEvent e
      ? p with { MotifHints = p.MotifHints | VesselSkeletonSignature.Motif(e, e) }
      : FromPredicate(o.Predicate),
  ```
  (State predicates require an intervening off-tick between two onsets, so two state onsets genuinely produce two stutter-collapsed onsets.)

### Bug 3 [HIGH — OpenSlot / AbsentRole Collapse]: `VesselArrival`/`VesselDeparture` at tick 0 and `VesselPipeFlow`/`VesselTendencyBlocked` at all ticks collapse `OpenSlot`/`AbsentRole` into definite `Unmet` (and `Met` under `Not`/`NotYet`)
- **Files & lines:**
  - `Readings/VesselTickPredicate.cs:116-117` (`VesselArrival.PulseTick`, shared with `VesselDeparture.At`)
  - `Readings/VesselTickPredicate.cs:144-150` (`VesselPipeFlow.At`) and `158-166` (`VesselTendencyBlocked.At`)
- **Root cause:**
  1. `PulseTick` short-circuits `if (tick == 0) return obs.TickCause(0);` without calling `ResolveCell`, so tick-0 queries on an unbound formal proxy `C ?` or nonexistent machine/cell return `Unmet(0)` instead of `Unknown(OpenSlot)` / `Unknown(AbsentRole)`.
  2. `VesselPipeFlow.At` and `VesselTendencyBlocked.At` never validate `(Machine, Pipe)` bounds against `_pipesByTick[tick]` and never check whether that pipe was skipped due to `UnboundFormalProxy` / `UnboundFormalSocket` in `obs.Events`.
- **Concrete triggers:**
  - `VesselReadings.Evaluate(OpenSlot(), 4, new VesselNotYet(new VesselArrival(0, 1), Reference: 0))` (where `c1` is `C ?`) returns **`Met`** instead of **`Unknown(OpenSlot)`**; `new VesselNotYet(new VesselArrival(99, 0), Reference: 0)` returns **`Met`** instead of **`Unknown(AbsentRole)`**.
  - `VesselReadings.Evaluate(Dam(), 4, new VesselNot(new VesselOccursIn(new VesselPipeFlow(0, 99), new VesselTickWindow(1, 4))))` returns **`Met`** for nonexistent pipe 99 (and `VesselBlockedOffer(new(0, 99), W(1, 4))` returns **`Unmet`** instead of **`Unknown(AbsentRole)`**).
  - On `T 4\nM\nC 6 3\nC ?\nP 0-1 1\n` (Core V4 skips pipe 0 with `UnboundFormalProxy`), `new VesselNot(new VesselOccursIn(new VesselPipeFlow(0, 0), new VesselTickWindow(1, 4)))` returns **`Met`** ("no flow on pipe 0") instead of **`Unknown(OpenSlot)`** (same for `?K0:+` on `K ?` emitting `UnboundFormalSocket`).
- **Minimal fix:**
  - In `VesselArrival.PulseTick` (`VesselTickPredicate.cs:116-118`): delete the `if (tick == 0)` shortcut and always call `obs.ResolveCell(tick, machine, cell, out ownerMachine, out ownerCell, allowExterior: true)`.
  - Add `obs.ResolvePipe(tick, machine, pipe)` on `VesselCaseObservation` checking `TickCause(tick)`, machine/pipe bounds in `_pipesByTick[tick]`, and whether pipe endpoints are formal in `Snap(tick)` or `obs.Events` records `UnboundFormalProxy`/`UnboundFormalSocket` for `(machine, pipe)` at `tick` (or `UnboundFormalProxy` at `0..tick`) -> `OpenSlot`; call it in both `VesselPipeFlow.At` and `VesselTendencyBlocked.At`.

### Bug 4 [HIGH — Stale Pre-Edit Snapshot]: `SourceHeldStock` / `EndpointCanPay` reads `Snap(t - 1)` instead of post-`Apply(t)` pre-tick state
- **File & lines:** `Readings/VesselCaseObservation.cs:310-319` and `340-387`
- **Root cause:** In Core `VesselPressureRead.Record` (`VesselPressure.cs:192-217`), timed probe edits at `AtTick == t` (`t >= 1`) run **after** `Snap(t - 1)` and **before** `world.Tick()` (and before `Snap(t)`). `BuildCasePipesByTick` applies `ApplyAt(t)` to `_pipesByTick[t]`, but `SourceHeldStock` passes `t - 1` into `EndpointCanPay`, reading the stale pre-edit snapshot `Snap(t - 1)`.
- **Concrete triggers:**
  - **False positive (dry bed certified as `Try`):** On Dam (`T 4\nM\nC 8 4\nC 8 0\nP 0-1 1 ?L0:+\nL n0 9\n`) with `iv = I(E("fill 0 0", tick: 2))`, `c0` is drained to `0` before tick 2 runs. Yet `VesselReadings.Evaluate(dam, 4, new VesselHoldsAt(new VesselTendencyBlocked(0, 0), 2, iv))` reads `Snap(1).States[0].N[0] == 4` and returns **`Met`** on a dry bed!
  - **False negative (stocked bed missed):** On dry Dam (`C 8 0\nC 8 0\nP 0-1 1 ?L0:+\nL n0 9\n`) with `iv = I(E("fill 0 4", tick: 2))`, `c0` holds `4` during tick 2, yet `TendencyBlockedAt(2, 0, 0)` reads `Snap(1).N[0] == 0` and returns **`Unmet`**.
  - **False negative (timed `plug` / `cell` at tick `t`):** Binding a proxy or adding a stocked cell at `tick = 2` fails `ResolveCell(1, ...)` in `Snap(1)` (`OpenSlot` / `AbsentRole`).
- **Minimal fix (`VesselCaseObservation.cs:340-387`):** Resolve cell/proxy/kind-map topology from `Snap(t)` (which reflects `Apply(t)` because `world.Tick()` never changes topology). Reconstruct exact start-of-tick `t` stock from `Snap(t)` by undoing tick `t`'s accepted transfers:
  - Bag `K >= 2` (`Cost == 1`): `startVec[k] = Snap(t).Vec[oc][k] - sum(TypedTransfers at t arriving at (om, oc) as k) + sum(TypedTransfers at t departing (om, oc) as k)`.
  - Bag `K == 1`: `startN = Snap(t).N[oc] - sum(Transfers at t arriving at (om, oc)) + sum(Transfers at t departing (om, oc) * _pipesByTick[t][x.PipeMachine][x.Pipe].Cost)`.
  - Ordered (FIFO/LIFO, where `fill` is refused by Core V4): if any `UnitTransfer` departed `(om, oc)` at tick `t`, the minimum `ExitOrdinal` departure's `SrcLocalKind` was the exact start-of-tick head; otherwise use `Snap(t).Parcels[oc]` (head index `0` for FIFO, or `count - 1 - arrivalsAt(t)` for LIFO).

### Bug 5 [MEDIUM-HIGH — Kleene & Horizon Soundness]: `VesselInTime(Just: true)` violates Strong Kleene falsification, and `VesselWhileNot` returns `Met` when `Start > Horizon`
- **Files & lines:**
  - `Readings/VesselEpisodeReadings.cs:153-156` (`VesselInTime`)
  - `Readings/VesselEpisodeReadings.cs:101-117` (`VesselWhileNot`)
- **Root causes & triggers:**
  1. **`VesselInTime` (`Just == true`, lines 155-156):** `if (r.IsUnknown) { if (Just) return r; ... }` immediately returns `Unknown` on any unknown tick `t < Deadline - 1` without checking later ticks up to `Deadline - 1`. If `Predicate` occurs at `t' < Deadline - 1` (already too early) OR is `Unmet` at `t = Deadline - 1` (didn't occur on the final tick), "just in time" is **definitely `Unmet`** under Strong Kleene (`And(Unknown, Unmet) == Unmet`). Concrete trigger: world with an unbound proxy `c1` (`C ?`) plugged at `t = 2` to an empty cell (`plug c1 0.0`), `new VesselInTime(new VesselCountIn(0, 1, Min: 1), Deadline: 4, Just: true)` -> `t = 3` (`Deadline - 1`) is `Unmet`, yet line 156 returns **`Unknown(OpenSlot)`** instead of **`Unmet`**.
  2. **`VesselWhileNot` (lines 107-115):** When `Start > obs.Horizon` (e.g., `new VesselWhileNot(new VesselFull(0, 0), new VesselFull(0, 1), Start: 10)` on `Horizon = 4`), `FirstStop` runs 0 iterations and returns `(null, null, None)`, and line 115 evaluates `VesselKleene.All(Ticks(new VesselTickWindow(10, 4))...)` = `All([])` = **`Met`** for an unobserved future start tick!
- **Minimal fixes:**
  - In `VesselInTime` (`Just == true`): if `Deadline <= 0` return `Unmet()`; otherwise return `VesselKleene.All` over `[Not(OccursAt(t)) for t in 0..Deadline-2]` appended with `OccursAt(Deadline - 1)`.
  - In `VesselWhileNot` (and `VesselUntil` / `VesselInTimeByBoundary`): guard `if (obs.TickCause(Start) is var sc && sc != VesselUnknownCause.None) return VesselReadingResult.Unknown(sc);`.

### Bug 6 [MEDIUM — Causal & Horizon Soundness]: `VesselEnablement` admits same-tick upstream hops (and stale `Window.First` proxy owner); `VesselPrevent(HeldAt: null)` ignores beyond-horizon ticks
- **Files & lines:**
  - `Readings/VesselForceReadings.cs:88` and `114-128` (`VesselEnablement`)
  - `Readings/VesselForceReadings.cs:45` (`VesselPrevent`)
- **Root causes & triggers:**
  1. **`VesselEnablement` same-tick hop (lines 114 & 126):** In Vessel's synchronous tick semantics, stock arriving at intermediate cell `c1` during tick `t` cannot depart `c1` during tick `t` (departures draw from start-of-tick `n0`). Line 126 sets `cellLimit[src] = x.Tick` instead of `x.Tick - 1`, so an upstream transfer `c0 -> c1` at tick `t` is falsely included as causally feeding a `c1 -> c2` transfer at the same tick `t`. Trigger: `c0=4 ->(P0 gated shut) c1=0 ->(P1 open) c2=0`, `Window = W(1, 1)`, `Before = Factual`, `After = I(E("fill 1 1"), E("ungate 0"))`: tick-1 arrival at `c2` came purely from `fill 1 1` (`Make`), yet `P0` at `t=1` enters `chainMaxTick` and `before.TendencyBlockedAt(1, 0, 0)` flips `Agency` to **`Let`**!
  2. **`VesselEnablement` mid-window replug (line 88):** `after.ResolveCell(Window.First, ...)` resolves `Target` only at `Window.First`. If `After` replugs proxy `Target` mid-window (`plug c0 0.1` at tick 2), `chainMaxTick` searches arrivals to the old tick-`Window.First` owner instead of the owner that actually received the arrivals.
  3. **`VesselPrevent` (`HeldAt == null`, line 45):** `Ticks(Window).Any(t => t > 0 && withB.TendencyBlockedPipes(t).Any())` never checks `withB.TickCause(t)`. When `Window` extends beyond `withB.Horizon` (e.g., `W(1, 12)` on `Horizon = 6`) and no tendency fired on `1..6`, `HeldAt == null` returns definite **`Unmet`** whereas `HeldAt != null` returns **`Unknown(Unobserved)`**.
- **Minimal fixes:**
  - In `VesselEnablement`: seed `frontier` by resolving `(Target.Machine, Target.Cell)` at each tick `t` in `Window` where `after` had an arrival into that resolved owner, and when propagating upstream from `dst` via transfer `x`, set `var nextLim = x.Tick - 1;` (enqueuing `src` only when `nextLim >= Window.First`).
  - In `VesselPrevent` line 45: evaluate `VesselKleene.Any(Ticks(Window).Select(t => withB.TickCause(t) is var tc && tc != VesselUnknownCause.None ? VesselReadingResult.Unknown(tc) : VesselReadingResult.Of(t > 0 && withB.TendencyBlockedPipes(t).Any(), t)))`.

*(Also minor note on `VesselSkeleton.Extract` lines 93 & 99: `StaticFlags(machines)` and `ComponentOf(machines)` inspect pre-intervention `machines`, so an intervention that binds two disconnected machines via `plug` will drop their cross-machine motifs in `Extract(machines, ticks, intervention: ...)`.)*

---

## 3. Verification of the 8 Synthesis Patches

1. **`VesselReadings.cs` (vacuous anchor + `BuildCasePipesByTick`)**: **PASS** (vacuous `VesselOrderClause` handles `ticks >= 1` cleanly and `BuildCasePipesByTick` replays timed edits via `VesselEdits.TryApply` with zero string parsing; minor edge: `ticks == 0` on a 0-cell machine falls back to `Cell 0` and burns 1 extra meter recording in `EvaluateCount` — `VesselFlowTerm(0, null, After, [], [], (0, ticks), MinAccepted: 0)` avoids even that).
2. **`VesselCaseObservation.cs` (`ResolveCell`, `Count` proxy kind-maps & `CollapseToBulk`, `SourceHeldStock` / `EndpointCanPay` / `ReadUseStep`)**: **ISSUE** — proxy kind-map bijection, `CollapseToBulk -> Unobserved`, `HeadBlocked`, exterior `*`, `Cost`, `K >= 2`, and `Use` step all work for `@0` setups, **but** `SourceHeldStock`/`EndpointCanPay` reads stale `Snap(t - 1)` instead of post-`Apply(t)` pre-tick state (Bug 4), and `HasOpenSlotSkips` (line 49) is unused dead code.
3. **`VesselTickPredicate.cs` (`VesselArrival.PulseTick` resolving proxies)**: **ISSUE** — bound proxies resolve properly for `t >= 1`, **but** `PulseTick` skips `ResolveCell` at `tick == 0` (collapsing `OpenSlot`/`AbsentRole` to `Unmet`/`Met`), and `VesselPipeFlow`/`VesselTendencyBlocked` lack pipe existence & open-slot checks (Bug 3).
4. **`VesselEpisodeReadings.cs` (`VesselBoundaryScan.FirstStop` short-circuit + `VesselInTimeByBoundary`)**: **ISSUE** — `FirstStop` short-circuiting fixes `CrossCheck04` cleanly, **but** `VesselInTime(Just: true)` violates Strong Kleene falsification on early `Unknown` ticks and `VesselWhileNot` returns `Met` when `Start > Horizon` (Bug 5).
5. **`VesselDegreeReadings.cs` (`VesselRatio` `Denominator <= 0` guard)**: **PASS** — returns `Unknown(Refused)` cleanly and uses overflow-safe `long` cross-multiplication.
6. **`VesselForceReadings.cs` (time-respecting `VesselEnablement` + `VesselBecause` budget-exhausted `Alone` arm)**: **ISSUE** — `VesselBecause` budget-starved `Alone` arm is fixed (`PASS`), **but** `VesselEnablement` sets upstream `cellLimit = x.Tick` instead of `x.Tick - 1` (admitting impossible same-tick hops) and resolves `Target` only at `Window.First`, while `VesselPrevent(HeldAt: null)` drops beyond-horizon `TickCause` (Bug 6).
7. **`VesselSkeletonSignature.cs` (`ComponentOf`, `ThresholdCrossed` ignoring `AllMask`, `Project` coverage)**: **ISSUE** — `ComponentOf` and `AllMask` filtering pass for static runs, **but** `Onsets` line 298 throws `IndexOutOfRangeException` on timed `cell` edits (Bug 1) and `Project(VesselOccursIn)` breaks `Satisfies` on consecutive-tick pulses like `Bucket`/`Knife` (Bug 2).
8. **`VesselM4a*.cs` (`H1` zero-letter literal check + `certifyCallCount == 1`, `W2b` gated-relay probe, `VesselM4aAuditRegressionTests.cs`)**: **PASS** (all hygiene/sole-judge/W2b gates are solid; minor test-coverage note: `CrossCheck03` only tests the stocked-spare `Let` half of its method name and omits the late-unrelated-press `Make` assertion).
