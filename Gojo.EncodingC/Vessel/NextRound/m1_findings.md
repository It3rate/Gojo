# Milestone 1 Findings — Directed Diff & State-to-Goal Path Calculation

*Completed across Stages `M1.0`–`M1.3` with continuous 3-model arena peer auditing (`m1-codex`, `m1-claude`, `m1-agy`) over baseline `2b053548`.*

---

## 1. What Was Built (Zero Layer-1 Grammar Changes, 16 Frozen Core Files Byte-Identical)

- **Core Pure Reads (`Gojo.Encoding/Core/Vessel/` — zero search, zero floats, zero string parsing):**
  - `VesselDiff.cs`: Honest three-way `VesselDiffDisposition` (`Changed | Unchanged | Unobserved`), per-side `VesselReadGap` (`AbsentRole | OpenSlot | Unknown | EmptySupport | Refused | RanWithWorldRefusal | OutOfHorizon | KindMismatch`), word refinements (`Narrowed | Widened | Overlapping`), dual-projection `VesselDiffScope` (`BeforeProjection`, `AfterProjection`, `WorldRevision`, `Revision`, `Tick`), direction-invariant `PassageDelta.Crossings`, `Covers*` (`Selected | NotSelected`), and derived `UnselectedSites`.
  - `VesselPressure.cs`: Structured pre-tick/post-tick physical pressure and owner-resolved `VesselAcceptedTransfer` recording directly from `VesselWorld` internal tables (`BlockedByRoom`, `RoomShort`, `RoomContested`, `ShortAtSource`, `SourceContested`, `GateClosed`, `StepZeroOrAmbiguous`, `SpareInactive` with unmet recruit gate, `UnboundFormalProxy`, `UnboundFormalSocket`, `SkippedContested`, `SkippedDangling`, `JoinContradiction` from `t = 0..T`), retaining accepted prefixes on late refused timed edits.
- **External Proposer, Certifier & Templates (`Gojo.EncodingC/Vessel/Plan/` — Axiom 1 boundary):**
  - `VesselGoal.cs`: English-free multi-case `VesselPhysicalGoal` (`VesselCountClause`, `VesselWordClause`, `VesselFlowTerm` with `int? Cell`, `VesselPhaseGoalClause`, `VesselExpectationGoalClause`, `VesselPassivityGoalClause`, `InertMachines`).
  - `VesselCertify.cs`: Single-path certifier (reflection-tested), Fiat-edit prohibition (`fill`, `cap`, `cell <cap> n>0`, etc.), `VesselAssemble.TryEdit` guarding on `@0` and `@t > 0`, probe-undo protection, and `CallerUntouched` verification.
  - `VesselSkeletons.cs`, `VesselBinder.cs`, `VesselPlanner.cs`, `VesselGoalTemplates.cs`: Explicit `Live` vs. `Repair` regimes, `IVesselBindingSource` (M2 seam), `ToDerivation` (M2 provenance bridge), `TryEdit`-safe cross-machine material/word lowering (`watch` append-only → `cell ?` → `retarget`/`add` → `plug`), cross-case sensitivity diffing, bounded cost-layered minimal-class search, refusal-pressure → subgoal spawning with ancestor cycle guard, `MinimalityUnproved` truncation honesty, and `BestPartial` partial-progress retention.

---

## 2. Four Concrete Empirical Discoveries During M1

1. **`TryEdit` Reader-vs.-Taker Ordering Law (Caught in `M1.1` Oracles):**
   - `VesselAssemble.TryEdit` forbids turning an already-bound read-only proxy (`cell <peer>.<lane>` with no attached pipe) into a taker.
   - Therefore every `TryEdit`-safe cross-machine material seam MUST follow the exact 4-step order: **`watch <old...> c_target` (append-only) → `cell ?` (formal proxy) → `retarget`/`add` pipe onto formal proxy → `plug c<proxy> <owner>.<lane>`**.
2. **Rule R3 In Action on Verbatim `C03` (Planner Exposed Two Real Goal Loopholes!):**
   - Under an initial delivery-only escrow goal, the planner discovered a **2-edit** repair (`M1: ungate 1; retarget 0 1-0`) — literally **`C03`'s exact documented nearest neighbor** (*Unconditional Prepayment Delivery*) from `bench_key_agy.json`!
   - Adding `C03`'s no-shipment counterfactual (`M1 fill 1 0 @0 -> M1.c2 == 0`) closed prepayment, whereupon the planner discovered a second **2-edit** loophole (`M0: add 1-0 1; M1: retarget 0 1-0`: buyer refunds its own escrowed coin so seller's shipment and payment wash-trade through `M0.c1`!).
   - Adding the pure escrow deposit-lock invariant (`M0.c0 <= 0` across `[2..8]`, referencing only existing cell `M0.c0` — zero smuggling of `c2`!) closed both loopholes and drove the planner directly to the **exact 5-edit `TryEdit`-safe catalogue repair** (`M0: cell 1 0; watch c1 L0 c2; M1: cell ?; retarget 0 1-4; plug c4 0.2`) with passive auditor `M2` surviving untouched.
3. **Strictly Cheaper Legal Repair Discovered on Verbatim `B07` (4 Edits vs. 6 Edits):**
   - Because verbatim `B07`'s `M1` already exports its custody cell (`O c1`), the planner discovered a **4-edit** `TryEdit`-safe active-giver push directly into `M1.c1` (`M1: cut 0; M0: cell ?; add 0-1 1; plug c1 1.0`) that satisfies **all 5 clauses** of both the `VesselFlowTerm` agency formulation and the `InertMachines` counterfactual — strictly cheaper than adding an intermediate handoff box on `M0` (`6` edits).
4. **Honest Sibling Asymmetry & Relay Latency:**
   - `B06 → Giving` and `C06 → Giving` certify in **1 edit** (`cut 2`); `B07 → Lending` (shared clock substrate) certifies in **1 edit** (`add 1-0 1 ?L1:+`); natural clockless `C07 → Lending` honestly returns `Unresolved` under a 1-edit budget rather than confabulating a clock.
   - Verbatim `C08` is repaired in **2 edits** (`M1: socket 0.1; gate 0 K0:+`) strictly via cross-case `VesselDiff` sensitivity scan across baseline, withheld, and delayed counterfactuals, respecting `VESSEL-3`'s 1-tick socket relay latency (2 crossings before closure, 3rd blocked) and ignoring injected decoy landmarks.

---

## 3. Verification Status

- **16 frozen Core files:** SHA-256 verified byte-identical to `2b053548`.
- **Stage-3 files (`VesselProbeGen.cs`, `VesselSegment.cs`):** Untouched in `Gojo.EncodingC/Vessel/`.
- **Sealed 36-item / 72-probe blind corpus:** `36 / 36` items and `72 / 72` probes replay cleanly with zero mutation (`VesselM1RepairTests.Sealed36ItemBlindBenchCorpus_72Probes_ReplayWithZeroMutation`).
- **Full solution suite (`dotnet test Gojo.slnx --no-restore -v minimal`):** **`861 / 861` passing** (`369` in `Gojo.Encoding.Core.Tests` + `492` in `Gojo.EncodingC`, `+27` new M1 tests over the `834` baseline, `0` failures, `0` warnings in `Vessel/`).
- **Known M1 scope boundaries (logged cleanly for M2+):**
  - Default new handoff/receipt cells and added pipes use unit capacity/width (`cell 1 0`, width `1`); multi-unit (`MinAccepted > 1`) structural synthesis and mid-run rotor-preserving live continuation (`VesselFork`) remain deferred until needed.
  - Minimality claims are strictly within the finite M1 skeleton library and declared budget; truncation sets `MinimalityUnproved = true` and preserves `BestPartial` on unresolved runs.
