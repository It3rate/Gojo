# Vessel encoding and certified assemblies (`VESSEL-3` + Layer-2 Core)

This group promotes the hardened `VESSEL-3` Layer-1 execution kernel and the
domain-independent Stage 0–2 Layer-2 composition, projection, phase, passive
expectation, provenance, and refinement primitives into `Gojo.Encoding`.

Every mechanism here operates purely on discrete integer counts, qualitative
ODV word supports, and explicit port bindings—with zero floating-point math,
zero `System.Math`, and zero runtime reliance on English strings.

## Structural grammar

```text
machine     = orientation (M | M -) + cells + pipes + marks + goals + joins + sockets + port (O)
cell        = owned C <cap> <init> | exterior C * | material proxy C <peer>.<lane> | formal C ?
pipe        = directed P <a-b> <width> [gates] | recruitable spare P~ <a-b> <width> ^<trigger>
mark        = qualitative gauge L <atom> <int|atom> | path witness L @<cell>
goal        = passive judging goal G <ref> <want-mask>
seam        = material proxy (one-taker law) | read-only word socket K <peer>.<lane> | K ?
assembly    = flat VESSEL-3 machines + nested VesselAssemblyWitness (Parts, Inner, Seams)
projection  = non-publishing VesselWatch / VesselProjection over an unchanged assembly
expectation = ordinary passive VESSEL-3 observer attached via Observe + causal unreadness
```

## Legal operations and guarantees

- **Layer-1 kernel (`VesselModel`, `VesselWords`, `VesselText`, `VesselRuntime`, `VesselStitch`, `VesselEdits`, `VesselCompare`, `VesselOutcomeTable`, `VesselPartialIndex`):**
  - Parses, formats, executes, and verifies `VESSEL-3` programs with renumbering
    and reorientation invariance (`VesselVerifier`).
  - Enforces the **one-taker law** atomically on material proxies (`VesselStitch`)
    and validates every timed or structural edit (`VesselEdits.TryApply`) before
    committing, refusing invalid edits as data without mutating inputs.
- **Composable assemblies & operators (`VesselAssembly`, `VesselOperators`):**
  - `Nest` / `Combine` compose flat machines with offset remapping while keeping
    a nested `VesselAssemblyWitness`. `Range`, `Boundary`, `Lift`, and `Concat`
    map part-local projections into nested composites.
  - `Reopen` structurally disassembles live assemblies, reporting structural and
    live-state/moved-stock losses honestly and quarantining stranded peers to
    `Peer = -1`.
  - `TryEdit` refuses edits that introduce contested takers, turn a bound
    read-only proxy into a taker/offerer, or plug a body socket back into its
    own passive proxy observer.
  - `View` records an unchanged world without mutating `O` lanes or orientation.
    `Observe` attaches non-taking readers; `Drive` binds explicit drivers;
    `ChainDescriptive` reads witnessed precedence on one `WorldRevision` while
    `ChainPrescribed` binds an executable word seam.
- **Role-aligned projection, phase & candidates (`VesselProjection`, `VesselPhase`, `VesselCandidates`):**
  - `VesselProject.Record` / `Compare(timing)` supports stutter-aware untimed
    and tick-exact timed comparison with projection-independent `WorldRevision`.
  - `VesselPhase.Check` evaluates contract-first two-lane phase contracts
    (separate occurrence odometer with optional `PassageIndex` corroboration vs.
    continuing consequent custody), never learning contracts from traces.
  - `VesselCandidates.EvaluateCandidates` lowers shared logical probes across
    structurally different candidate topologies while keeping refusals and world
    refusals separate from clean behavioral splits.
- **Passive expectations, provenance & refinement (`VesselExpectation`, `VesselRefine`):**
  - `Attach` / `CheckPassivity` enforce two-part passivity: materially
    non-taking (`Observe`) **and** causally unread by the body and siblings, plus
    behavioral tick-for-tick body invariance.
  - `Evaluate` reads contract-first invariant (`HoldFrom`) and course
    (`ReachBy` + optional `Breach`) contracts with zero host ontology enums.
  - `Provenance` replays a `VesselDerivation` build history against a live
    machine (`Reproduces | Differs | Refused`) without reading `Target`.
  - `VesselRefine.Check` evaluates behavioral subtyping over declared probe
    suites (`Refines | Violated | Unresolved`), reporting exact first violating
    probe/tick and keeping `MissingProbe` and `RefusedProbe` distinct.
- **Scoped directed diffs & structured pressure reads (`VesselDiff`, `VesselPressure` — Milestone 1):**
  - `VesselDiff.Between` / `Within` / `Lane` classify two recorded samples into
    `Changed | Unchanged | Unobserved` with per-side `VesselReadGap`
    (`AbsentRole`, `OpenSlot`, `Unknown`, `EmptySupport`, `Refused`,
    `RanWithWorldRefusal`, `OutOfHorizon`, `KindMismatch`), word-refinement tags
    (`Narrowed`, `Widened`, `Overlapping`), both sides' projections and
    `WorldRevision`/`Revision`/`Tick`, and reversible-pipe `Crossings`
    (independent of tick direction). `Covers` / `CoversBefore` / `CoversAfter`
    report `NotSelected` for unselected lanes; `UnselectedSites` provides a
    derived audit enumeration.
  - `VesselPressureRead.Record` captures pre-tick room, pre-`Gather` gate
    evidence (including same-tick spare recruitment), `BlockedByRoom` vs.
    `RoomShort` vs. `RoomContested`, `ShortAtSource` vs. `SourceContested`,
    structural skips (`UnboundFormalProxy`, `SkippedContested`, `SkippedDangling`,
    `UnboundFormalSocket`), `t = 0..T` `JoinContradiction`, and owner-resolved
    `VesselAcceptedTransfer` crossings—strictly via `internal` world tables with
    zero refusal-string parsing and zero edits to the 16 Layer-1/Stage 0–2 files.
  - **Replay scope:** M1 planning (`Gojo.EncodingC/Vessel/Plan/`) stays outside
    Core (Axiom 1) and certifies deterministic replay-from-root schedules
    (`@0` Repair / `@t >= 1` Live), never claiming arbitrary mid-run rotor-state
    continuation.

## Uncertainty, failure states, and limits

- **Four unknowns stay distinct:** unmentioned/absent roles (`AbsentRole`),
  unbound formal slots (`OpenSlot`), structural or edit/world refusals
  (`Refusal` / `StitchRefused` / `EditRefused` / `RanWithWorldRefusal`), and
  runtime unknown/unread values (`Unknown`) never collapse into `Conforming`,
  `Established`, or `Refines`.
- **No bare boolean certificates:** Every verdict is scoped to its program,
  projection, probe suite, and horizon (`Revision`, `WorldRevision`, `Scope`).
- **Composites are always re-certified:** Even a strictly read-only word relay
  adds 1 tick of latency and can break a narrow-window consumer; certificates
  are never automatically inherited across `Nest` or `ChainPrescribed`.
- **What this core does NOT establish:**
  - No `VESSEL-4` nested text grammar;
  - No Axiom-12 forgetting crystallization or coarse tick-skipping scheduler;
  - No mobile/nested containment, heterogeneous typed stock, 3D geometry, or
    social ownership/legitimacy semantics;
  - No perturbation search or segmentation heuristics (`VesselProbeGen` and
    `VesselSegment` remain experimental in `Gojo.EncodingC/Vessel`).

## Provenance

Promoted on 2 December 2026 from `Gojo.EncodingC/Vessel` (at commit `913caf7f`,
Stages 0–2 + Layer-1 kernel, 16 domain-independent source files, namespace
`Gojo.Encoding.Core.Vessel`). `Gojo.EncodingC` now references this project
directly as the **single** `VESSEL-3` + Layer-2 Core runtime, while retaining
its fixture libraries, experimental Stage-3 diagnostics (`VesselProbeGen`,
`VesselSegment`), and full xUnit/blind-challenge suites.

Standalone conformance tests live in
[VesselCoreTests.cs](../../../Tests/Gojo.Encoding.Core.Tests/VesselCoreTests.cs).
