# Vessel encoding and certified assemblies (`VESSEL-4` + Layer-2 Core)

This group contains the hardened **`VESSEL-4` (`V 4`)** Layer-1 execution kernel
(100% backwards-compatible with `VESSEL-3` / `V 3`) and the domain-independent
Layer-2 composition, projection, phase, passive expectation, provenance,
refinement, scoped diff, pressure, and static collapse primitives in `Gojo.Encoding`.

Every mechanism here operates purely on discrete integer counts, per-kind vectors,
ordered discrete parcel queues, qualitative ODV word supports, and explicit port
bindings—with zero floating-point math, zero `System.Math`, and zero runtime
reliance on English strings.

## Structural grammar (`V 3` and `V 4`)

```text
header      = V 3 | V 4, T <ticks>
machine     = M [+| -] [#<K>]                 (K in 1..4; omitted K = 1 -> plain V3)
cell        = owned Bag C <cap> <init|v0,v1,...>
            | owned Ordered C <cap> F|L [<id>#<k>,...]  (F = FIFO, L = LIFO; K=1 shorthand [<id>,...])
            | exterior C *
            | bound material proxy C <peer>.<lane> [[<k0>,...]]
            | formal material proxy C ?
pipe        = directed P <a-b> <width> [k:1] [@[!]ref] [?gate]... [#<k0,...>]
            | recruitable spare P~ <a-b> <width> [^<trigger>]... [#<k0,...>]
mark        = qualitative gauge L <atom|n<c>#<k>> <int|atom|n<c>#<k>> [h] [edge]
            | path witness L @<cell> | open L {<set>}
goal        = passive judging goal G <ref> <want-mask>
seam        = material proxy (one-taker law + kind map) | read-only word socket K <peer>.<lane> | K ?
assembly    = flat VESSEL-3/4 machines + nested VesselAssemblyWitness (Parts, Inner, Seams)
projection  = non-publishing VesselWatch / VesselProjection (with optional per-kind VesselLaneRef.Kind)
expectation = ordinary passive observer attached via Observe + causal unreadness
```

## Legal operations and guarantees

- **Layer-1 kernel (`VesselModel`, `VesselWords`, `VesselText`, `VesselRuntime`, `VesselV4Types`, `VesselRuntimeV4`, `VesselStitch`, `VesselEdits`, `VesselCollapse`, `VesselCompare`, `VesselOutcomeTable`, `VesselPartialIndex`):**
  - Parses (`VesselParser.Parse` / non-throwing `VesselParser.TryParse`), formats (`VesselText.Write` — byte-identical `V 3` for all `IsPlainV3` machines, lossless `V 4` otherwise), executes, and verifies programs with renumbering and reorientation invariance (`VesselVerifier.RelabelCheck` / `ReorientCheck`).
  - **Multi-kind typed material (`W-typed`, `K = 1..4`):** per-cell kind vectors, pipe kind masks (`#0`, `#0,2`), per-kind stock landmarks (`n<c>#<k>`), bounded quantum-round-robin execution (`VesselLimits.MaxQuantumWorkPerTick = 4096`), and explicit proxy seam kind maps (`Identity`, `Bijection`, `CollapseToBulk`) with cycle-consistency checking (`VesselStitch.CheckBijectionCycles`).
  - **Per-unit ordering & identity (`W-identity`):** owned finite `Fifo` (`F`) and `Lifo` (`L`) cells carrying discrete `VesselParcel(Id, Kind)` units, bridge invariants (queue-histogram agreement, no-cloning, no-creation, no-teleportation, explicit Rule B identity erasure into `Bag`/`*`/coarsened seams), `HeadBlocked` / `OrderHeld` / `BlockedByOrder` / `IdentityErased` telemetry, and `o<c>` (structural open exits) vs `q<c>` (head-payable exits).
  - **One-taker law & atomic edits:** `VesselStitch.Stitch` and `VesselStitch.StitchWithRebase` (disjoint positive parcel-ID alpha-renaming) enforce one taker per exported cell and kind-map/cycle validity atomically. `VesselEdits.TryApply` validates V3/V4 edits across full machine scope with atomic rollback and structured `VesselStructuralRefusalKind` data (including `mask`, `cell <m>.<lane> [map]`, `plug c<i> <m>.<lane> [map]`, and `OrderedFillRefused` / `CapBelowQueueLength`).
  - **Static Rule A collapse (`VesselCollapse`):** classifies connected components for safe collapse to unordered typed (`CanCollapseToTyped`) or scalar `K=1` (`CanCollapseToK1`), verifying world validity, cycle-freedom, exterior endpoints through proxies, unit cost, and quantum-cap bounds.
- **Composable assemblies & operators (`VesselAssembly`, `VesselOperators`):**
  - `Nest` / `Combine` compose flat machines with offset remapping and proxy kind maps while keeping a nested `VesselAssemblyWitness`. `Reopen` structurally disassembles live assemblies, restoring formal endpoints and clearing bound `ProxyKindMaps`.
  - `TryEdit` guards witnessed seams, forwards newly plugged proxy kind maps into `VesselStitch.Stitch`, refuses contested takers or turning a passive reader proxy into a taker, and blocks causal feedback loops onto passive observers.
- **Role-aligned projection, phase & candidates (`VesselProjection`, `VesselPhase`, `VesselCandidates`):**
  - `VesselProject.Record` / `Compare(timing)` supports stutter-aware untimed and tick-exact timed comparison with projection-independent `WorldRevision`, native per-kind cell lane reads (`VesselLaneRef.Kind`), and per-tick `StructuralRefusals` / `QuantumWorkCapped` capture.
  - `VesselPhase.Check` evaluates contract-first two-lane phase contracts; `VesselCandidates.EvaluateCandidates` lowers shared logical probes across structurally different candidate topologies.
- **Passive expectations, provenance & refinement (`VesselExpectation`, `VesselRefine`):**
  - `Attach` / `CheckPassivity` enforce two-part passivity (materially non-taking + causally unread + tick-for-tick body invariance).
  - `Evaluate`, `Provenance`, and `VesselRefine.Check` remain strictly contract-first with zero host ontology enums.
- **Scoped directed diffs & structured pressure reads (`VesselDiff`, `VesselPressure`):**
  - `VesselDiff.Between` / `Within` / `Lane` classify two recorded samples into `Changed | Unchanged | Unobserved` with per-side `VesselReadGap`, word-refinement tags, and reversible-pipe crossings.
  - `VesselPressureRead.Record` captures pre-tick room, gate evidence, scalar `VesselPressure` events, `VesselAcceptedTransfer`, `VesselTypedAcceptedTransfer`, `VesselUnitTransfer` (capped on fast-path at `MaxQuantumWorkPerTick`), `VesselTypedPressureDetail`, `VesselIdPressureDetail`, per-tick `VesselTickSnapshot` topologies, and `StructuralRefusals`—strictly via `internal` world tables with zero refusal-string parsing.

## Intentional V3 parser tightenings in Core V4

- Inline `//` comments are stripped during parsing and legacy `V 2` headers are accepted alongside `V 3` and `V 4`.
- Malformed trailing tokens on `M` headers (e.g., `M <junk>`), duplicate `#mask` tokens on a single pipe, and stray `ProxyKindMaps` / invalid `ThresholdKind` are now explicitly refused as structured `VesselStructuralRefusal` data rather than silently ignored.
- Redundant all-kinds masks (e.g., `#0` on `K=1` or `#0,1` on `K=2`) are normalized to `null` so `IsPlainV3` and `VesselText.Write` remain canonical.

## Uncertainty, failure states, and limits

- **Four unknowns stay distinct:** unmentioned/absent roles (`AbsentRole`), unbound formal slots (`OpenSlot`), structural or edit/world refusals (`Refusal` / `StitchRefused` / `EditRefused` / `RanWithWorldRefusal`), and runtime unknown/unread values (`Unknown`) never collapse into `Conforming`, `Established`, or `Refines`.
- **No bare boolean certificates:** Every verdict is scoped to its program, projection, probe suite, and horizon (`Revision`, `WorldRevision`, `Scope`).
- **Composites are always re-certified:** Even a strictly read-only word relay adds 1 tick of latency and can break a narrow-window consumer.
- **What this core does NOT establish:**
  - No planning/search or noun-induction logic (`Gojo.EncodingC/Vessel/Plan/` and `Gojo.EncodingC/Vessel/Nouns/` stay outside Core per Axiom 1);
  - No mobile/nested containment (`W-mobile`), 3D geometry, or social/theory-of-mind semantics;
  - No Axiom-12 forgetting crystallization or coarse tick-skipping scheduler.

## Provenance

- **Core `V 3` (2 December 2026):** 18 files (`VESSEL-3` + Layer-2 Stages 0–2 + Milestone 1 Diff & Pressure).
- **Core `V 4` (4 December 2026):** Promoted Milestones 3a (`W-typed`) and 3b (`W-identity`) directly into `Gojo.Encoding/Core/Vessel/` (21 domain-independent source files, namespace `Gojo.Encoding.Core.Vessel`), unifying `Plan/` and `Nouns/` onto the single Core V4 engine and retiring all shadow `Typed/` and `Identity/` directories.

Standalone conformance tests live in
[VesselCoreTests.cs](../../../Tests/Gojo.Encoding.Core.Tests/VesselCoreTests.cs) and
[VesselV4CoreTests.cs](../../../Tests/Gojo.Encoding.Core.Tests/VesselV4CoreTests.cs).
