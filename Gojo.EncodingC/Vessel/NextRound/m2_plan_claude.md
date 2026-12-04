# Milestone 2 Proposal (Claude): Richer Nouns
## Affordances, Avoidances, Facet Slices, Provenance and Two-Way Discovery

*Baseline: `a5b95703` (861/861 tests).*

*How this was produced:*
- The code was read in the worktree, and nothing was built or run.
- Every claim about current behaviour cites a file.
- Anything marked **spike** needs a short experiment before it is built on.

---

## 0. Position in one paragraph

**M2 does not change Core at all.** It is a small, open-world evidence layer in `Gojo.EncodingC/Vessel/Nouns/`. It sits *around* M1:
- It **reuses** `VesselCertify.Path` as the only judge, `VesselExpectation` for normative contracts and replayed derivations, `VesselCandidates` for discriminating experiments, and `VesselPlanner` for repair.
- It **adds** five things:
  - a relabel-invariant body key;
  - a facet slice: a role contract with typed ports plus a *harness* that drives it;
  - a collateral classifier that separates Resists from Breaks against a no-drive control run;
  - a four-valued witness store that is lazy and scoped by horizon and world revision;
  - two bounded discovery procedures: forward (a motif enumerator) and reverse (a version space over grammar-level relation atoms).

**Two stands push back on the brief:**
1. The M1 Repair planner cannot *synthesise* stocked bodies, because its fiat ban forbids pre-filled cells (`VesselCertify.IsFiatAction`). Forward synthesis therefore needs its own tiny motif enumerator. M1 stays the repairer and the certifier.
2. Harness evidence (witnesses earned in isolation) and scene evidence (witnesses earned inside one plan) must stay separate scopes. Pruning a scene on harness evidence is a *conditional* claim, and the result says so.

---

## 1. Audit of M1 and Core primitives for M2

### 1.1 What M2 reuses as-is

| Primitive | File | What it does in M2 |
|---|---|---|
| `VesselExpectationContract` and `Evaluate` (invariant `HoldFrom`, course `ReachBy`, latched `Breach`) | Core `VesselExpectation.cs` | The normative side of a noun ("holds k from t1", "drains by t4"). It is also the collateral monitor: an expectation that conforms in the control run but deviates under the drive means **Breaks**. |
| `CheckPassivity` | same file | Checks that collateral monitors and normative observers never perturb the body (that would be a self-inflicted Breaks). |
| `VesselExpectation.Provenance(machine, derivation)` → `Reproduces \| Differs \| Refused` | same file | Checks that a template plus its edit diff really writes the live body. `Differs` means "inconsistent history", which is never read as intact. |
| `VesselDerivation(Target, Steps, Orient)`; `VesselPartialIndex` and `VesselPartialSignature` | Core `VesselPartialIndex.cs` | Templates are derivations. The signature (counts) is a cheap **pre-filter** for the body key, never the key itself (it is order-free and many-to-one). |
| `VesselRefine.Check` (`Refines \| Violated \| Unresolved`, `MissingProbe` kept separate) | Core `VesselRefine.cs` | Reverse induction verifies the "is a" claim between a synthesised body and an induced contract. `MissingProbe` maps to `Untested`, never to `Resists`. |
| `VesselCandidates.EvaluateCandidates` (per-candidate edits for one logical probe; refusals kept out of separations) | Core `VesselCandidates.cs` | Suite C's discriminating finite-dose experiment across rival topologies. |
| `VesselOutcomeTable` and `Separate` | Core `VesselOutcomeTable.cs` | Reports the earliest tick/lane at which an experiment tells the candidates apart. |
| `VesselPressureRead` (`BlockedByRoom`, `RoomShort`, `ShortAtSource`, `GateClosed`, …) and `VesselAcceptedTransfer` | Core `VesselPressure.cs` | The *Resists cause* comes straight from pressure kinds. *Rupture* is an accepted transfer across a body `P~` pipe that was inactive at t0; recruitment latches (`VesselRuntime.cs:841-844` only ever sets `Active = true`). |
| `VesselDiff.Between` / `Within` | Core `VesselDiff.cs` | Irreversibility: the post-drive body state, compared with the control-run body state on owned cells, with `Unobserved` kept separate. |
| `VesselAssemble.Combine` / `TryEdit`, `VesselOperators.Nest` / `Observe` / `Drive` | Core `VesselAssembly.cs`, `VesselOperators.cs` | Harness composition: the drivers drive the facet ports; normative observers are attached with `Observe`. |
| `VesselCertify.Path` | `Plan/VesselCertify.cs` | **The only judge** of every harness probe, scene fork and synthesised candidate (Axiom 1). |
| `VesselPlanner.Plan` (Repair regime), `IVesselBindingSource`, `VesselStaticBindingSource` | `Plan/` | Suite A repair; the Stage-1/Stage-2 source wraps the static source. |
| `VesselSkeletons.ToDerivation` | `Plan/VesselSkeletons.cs` | Turns a certified repair into a derivation diff, so the repaired body's provenance becomes `template + damage + repair`. |
| `VesselPhysicalGoal`, `VesselExpectationGoalClause`, `VesselFlowTerm` | `Plan/VesselGoal.cs` | Harness response contracts are ordinary goals, so no new contract language is needed. |

### 1.2 M1 audit fixes and what is still open in the current code

The M1 audit fixes have **landed**:
- **M1:** the subgoal is planned on `postZero` (`VesselPlanner.cs:382`).
- **M2:** parent `@0` steps come first in `MergePaths` (`:588`).
- **M3:** only idempotent edits are deduplicated (`IsIdempotentEdit`, `:581`).
- **T1:** `subRes.MinimalityUnproved` propagates (`:384`).
- **T2:** depth-blocked paths that are cheaper set the truncation flag (`:253-258`).
- **K1:** path keys are order-preserving per (tick, machine) (`:622`).

**Still open, and it matters for M2:**
1. **B1: recording-level accounting.**
   - `TryCharge(cases, ticks)` (`VesselPlanner.cs:106`) books one fork per case.
   - `Certify.Path` records at least twice per case (`VesselCertify.cs:294-295`), plus once per Phase, Expectation, Count or Word clause (`:450, :479, :560, :646`).
   - The binder's sensitivity recordings (`VesselBinder.cs:482-483`) are never charged.
   - M2 adds harness probes and collateral control runs, so this undercount compounds. **It lands in M2.0** as an *additive* counter, so existing tests that assert `ForksUsed` keep passing (§4).
2. **No certificate observer.** The planner calls `VesselCertify.Path` internally (`:186`, `:278`) and keeps only winners, `BestPartial` and the trace nodes (which carry no certificate). Lazy write-back from *every* fork needs a read-only hook.
3. **A binding has no machine-readable target.** `VesselSkeletonBinding(Lens, EditClass, Edits, StepWeight)` has no field saying which body or lane it routes to. M2 must not recover that by splitting edit strings or reading `Lens`.
4. **Anchors are extracted by a hard-wired static call** (`VesselStaticBindingSource.ExtractAnchors`, `:399`). That is fine for M2: the noun source acts on anchors and does not need to produce them.
5. **Backlog (not M2.0):**
   - `FirstBlockingPressure` early exit on an unrelated contested taker;
   - the shared `SawCycle` / `SawOutsideActor` flags;
   - `BestPartial` ignores subgoal partials.

### 1.3 What is genuinely missing (M2 builds these)

1. A relabel-invariant **body key**. Core has renumbering-invariant *verification* (`VesselVerifier`) but no canonical form.
2. A **facet slice** (role ports plus a harness) and a **facet binding** (slice ports mapped to a body's published lanes).
3. A **collateral classifier**: control run versus driven run, which gives Resists versus Breaks.
4. A **witness store** with four values and scopes.
5. **Noun records** that link body, origin and normative contracts by reference.
6. A **noun binding source** (Stage 1 and Stage 2) and a **noun planner wrapper** that reports what was pruned, withheld and written back.
7. A **readiness counterfactual**: probe-only fiat state edits.
8. **Forward discovery:** a motif enumerator plus experiment selection.
9. **Reverse discovery:** relation atoms plus a version space plus the Galois closure check.

---

## 2. Design: a firm stand on each of the five forks

### Fork 1: Placement. Everything goes in `Gojo.EncodingC/Vessel/Nouns/`; Core is untouched (all 18 files)

**Stand:** `namespace Gojo.EncodingC.Vessel.Nouns`. **Zero** Core edits.

**Why each new piece stays out of Core:**
- **Body key:** canonical labelling is a bounded *search* over tie-breaking permutations, so it fails Core's "search-free" test.
- **Collateral classifier:** it needs a *policy* about which runs count as the control. The pieces it composes (`VesselDiff`, `VesselPressureRead`, `Evaluate`) are already in Core.
- **Witness store, sources, enumerators:** these are search or policy by definition.

**Firm rule:** no new pure read is needed. Every Core-level read M2 performs is a *composition* of existing Core reads. Promotion candidates are reconsidered only after M2 closes, following the promotion rule in `AGENTS.md`.

**M2.0 gate:** extend the SHA-256 lock to the **18** Core `.cs` files (the 16 frozen plus `VesselDiff.cs` and `VesselPressure.cs`). It goes in a *new* test so the existing lock in `VesselDiffTests.cs` stays untouched.

**Falsifier:** if any M2 suite cannot be expressed without a new Core read, M2.1 stops and that one read gets its own review. We do not quietly patch Core.

### Fork 2: Three records linked by reference: live body, normative expectations and provenance, sparse profile

```csharp
namespace Gojo.EncodingC.Vessel.Nouns;

// (1) LIVE BODY: the machines themselves; the noun record holds only indices into a scene.
public sealed record VesselNounRef(int FirstMachine, int MachineCount);          // a Range inside a scene assembly

// Relabel-invariant structure key and a separate state key. Built from WL-style colour refinement
// over (cells, pipes, gates, spares, joins, ports, sockets), then a capped permutation tie-break.
// If the cap is hit, the key is Unique(serial), which never shares evidence:
// no false sharing, at the cost of cache misses.
public readonly record struct VesselBodyKey(string Structure, string State, bool Unique);

// (2) NORMATIVE EXPECTATIONS + OPTIONAL PROVENANCE: held by reference, shared across instances.
public sealed record VesselNormativeClause(VesselProjection Lanes, VesselExpectationContract Contract, int Ticks,
                                          IReadOnlyList<VesselTimedEdit>? Probe = null);   // probe-scoped (e.g. "when filled")
public sealed record VesselNounTemplate(VesselDerivation Build, IReadOnlyList<VesselNormativeClause> Expectations);

public enum VesselProvenanceStatus { Unknown, Consistent, Inconsistent }        // never "Intact"
public sealed record VesselNounOrigin(VesselNounTemplate Template, IReadOnlyList<string> Diff); // edits after Build

public sealed record VesselNoun(VesselNounRef Body, VesselNounOrigin? Origin);  // Origin null ⇒ Unknown

// (3) SPARSE, LAZY, FOUR-VALUED PROFILE
public enum VesselAffordance { Untested, Supports, Resists, Breaks }            // Untested == "no entry"; never stored as a value
public enum VesselWitnessScope { Harness, Scene }                               // portable vs this-world-only
public enum VesselResistCause { BlockedByRoom, RoomShort, ShortAtSource, GateClosed, DeadlineMissed, PortMismatch, Other }
public enum VesselBreakKind  { NormativeDeviation, ProtectedDeviation, Rupture, ExteriorLoss, Irreversible }

public sealed record VesselCollateral(VesselBreakKind Kind, int Machine, VesselRef Site, int FirstTick);

public sealed record VesselAffordanceWitness(
    VesselAffordance Verdict,                 // Supports | Resists | Breaks (never Untested)
    VesselWitnessScope Scope,
    bool Readied,                             // earned under the readiness counterfactual (§Fork 5)
    VesselResistCause? Resist,
    IReadOnlyList<VesselCollateral> Collateral,
    int Horizon, uint WorldRevision, uint ControlWorldRevision);

public readonly record struct VesselSliceKey(string Value);                     // canonical harness text, lens-free
public readonly record struct VesselProfileKey(VesselBodyKey Body, VesselSliceKey Slice, string FacetMap);

public sealed class VesselProfileStore
{
    public IReadOnlyList<VesselAffordanceWitness> Witnesses(VesselProfileKey k);  // empty ⇒ Untested
    public void Record(VesselProfileKey k, VesselAffordanceWitness w);           // append-only; contradictions kept
    public VesselAffordanceSummary Summarize(VesselProfileKey k, int requiredHorizon, uint? sceneRevision);
}
public sealed record VesselAffordanceSummary(VesselAffordance Verdict, bool Readied, int WitnessCount, bool Contradicted);
```

**Rules (each one has a test, §3):**
- **Untested is the absence of an entry.** `Summarize` returns `Untested` when there are no witnesses, and also when every witness has `Horizon < requiredHorizon`. A Supports earned over 6 ticks does not vouch for 12.
- **Breaks dominates.** If any scope-matching witness says Breaks, the summary is Breaks, and `Contradicted = true` if there is also a Supports. Otherwise Resists, if a Resists witness has a matching horizon. Otherwise Supports. Scene witnesses count only when `sceneRevision` matches.
- **State is in the key.** `VesselBodyKey.State` is part of the key, so an empty bucket and a full bucket do not share evidence. Readiness is factored out explicitly instead (Fork 5).
- **No episode traces are stored.** A witness is a fixed handful of integers plus collateral sites. The certificate that produced it is discarded once classified.
- **Provenance is optional and lives by reference.**
  - 1,000 buckets share one `VesselNounTemplate`.
  - Each instance stores only its `Diff`.
  - `VesselProvenanceStatus` is computed when asked, from `VesselExpectation.Provenance(Build ++ Diff)`, and never cached as "intact".

### Fork 3: A facet slice is a role contract with typed ports and a harness, with no body inside it

```csharp
public enum VesselPortKind { Material, Signal }       // a cell lane vs a word lane, which is the only typing VESSEL-3 offers
public enum VesselPortDir  { In, Out }
public sealed record VesselSlicePort(VesselPortKind Kind, VesselPortDir Dir);

// The harness is ordinary VESSEL-3: driver machines with FORMAL proxies/sockets (one per slice port) and a goal
// over driver lanes only. It never names a body. Response = Goal; Drive = driver machines' own schedule.
public sealed record VesselFacetSlice(
    IReadOnlyList<VesselSlicePort> Ports,
    IReadOnlyList<VesselMachine> Drivers,
    IReadOnlyList<VesselSlotRef> PortSlots,           // Ports[i] is bound through PortSlots[i]
    VesselPhysicalGoal Response,                      // clauses reference driver lanes only
    int DriveOffTick);                                // after this tick the drive is withdrawn (irreversibility window)

// How a slice lands on a body: slice port i -> one of the body's published lanes (O).
public sealed record VesselFacetBinding(VesselNounRef Body, IReadOnlyList<int> PortLanes);

public enum VesselSliceUse { OnInstance, Abstract }
```

**The three uses differ only in what sits next to the harness:**
- **Primary affordance and physical reuse (`OnInstance`):**
  - The harness is `Combine`d with the **whole** body assembly: every machine, every facet, its spares and joins.
  - The noun's normative clauses are attached as passive collateral monitors.
  - The unselected facets therefore keep running and can rupture.
  - "Sit on the egg box" means the support slice is bound to the box's load lane while the egg cell, the gauge landmark and the `P~` stay present.
- **Abstract slice transfer (`Abstract`):**
  - The harness is completed by a *filler* bound into the same formal slots.
  - No machine of the source noun is placed anywhere in the world. This is asserted by body key: `∀ m ∈ world: key(m) ∉ keys(source noun)`.
  - Bringing the literal source instance in is a separate, legal `OnInstance` probe. It is *expected to Resist* when the slice's function relies on a role the source body realises only spatially (§3 Suite B).
- **Dead idioms:** M2 has no language input. A "slice" that does not compile to one fails with `SliceCompile.NoContract`. This covers no ports, a goal clause that mentions no driver lane, or a port with no formal slot. Such a slice can never earn a witness, so it drops out cleanly.

**How the avoidance is classified.** Run the harness twice through `VesselCertify.Path`, on the same composed world and the same horizon:
- the **driven** run, with the drivers active;
- the **control** run, with the drivers' feed pipes cut at `@0` (a probe edit; the body is untouched).

```text
Response not Reached, and no collateral                           → Resists(cause = first blocking pressure on a port pipe:
                                                                     BlockedByRoom | RoomShort | ShortAtSource | GateClosed;
                                                                     DeadlineMissed from the expectation; PortMismatch if a
                                                                     PortLane's kind ≠ port kind; Other otherwise)
Any collateral (whether or not Response was Reached)              → Breaks, where collateral is ANY of:
   NormativeDeviation : a noun normative clause Conforming in control, Deviating in driven
   ProtectedDeviation : a caller goal clause on a body lane, Conforming in control, Deviating in driven
   Rupture            : accepted transfer across a body P~ that was inactive at t0 (latches; VesselRuntime.cs:841-844)
   ExteriorLoss       : accepted transfer from a body owned cell to an exterior cell, not via a bound port pipe,
                        absent in control
   Irreversible       : VesselDiff(control@T, driven@T) Changed on a body owned cell or pipe life (Active/Spare)
                        after DriveOffTick, beyond the net stock that crossed the slice's own ports
Response Reached, and no collateral                               → Supports
Refused / Unresolved / AbsentRole / OpenSlot                      → no witness (stays Untested); counted in the report
```

**Key consequence (Suite A, Suite B):** the control run attributes the damage.
- A colander used as a seat drains in *both* runs, so it is not a Break.
- A cracked bucket's leak is not caused by the drive, so it is not a Break of *that* slice. It is a *normative* deviation, and provenance answers it (Fork 2).

### Fork 4: Two-stage retrieval inside M1

**M2.0 additions to `Plan/`.** These are additive only. Every default keeps M1 behaviour byte-for-byte.

```csharp
// VesselSkeletons.cs: optional machine-readable target (set by the binder when it lowers a route/gate)
public sealed record VesselSkeletonBinding(string Lens, VesselEditClass EditClass,
    IReadOnlyList<VesselTimedEdit> Edits, int StepWeight = 1, VesselLaneRef? Target = null);

// VesselPlanner.cs: read-only observer and recording-level accounting
public interface IVesselCertificateObserver { void Observed(VesselPathCertificate cert, VesselSkeletonBinding? lastBinding); }
public sealed record VesselPlanBudget(..., int? MaxRecordings = null);           // null ⇒ legacy behaviour
// VesselPlanResult gains: int RecordingsUsed (always reported; enforced only when MaxRecordings set)
public static VesselPlanResult Plan(..., IVesselCertificateObserver? observer = null);
```

**Noun layer:**

```csharp
public sealed record VesselNounPolicy(int MaxUntestedPerAnchor = 1, int MaxUntestedPerPlan = 2,
    int MaxHarnessProbes = 8, int MaxRecordings = 2048, int ReadyHorizon = 0 /*0 ⇒ goal.Ticks*/);

public sealed class VesselNounBindingSource : IVesselBindingSource, IVesselCertificateObserver
{
    public VesselNounBindingSource(IVesselBindingSource inner, VesselNounScene scene, VesselProfileStore store,
                                   IVesselSliceOracle slices, VesselNounPolicy policy);
    public int Stage { get; set; }                                     // 1 or 2
    public VesselNounReport Report { get; }                            // pruned, withheld, written back, surprises
}

// Anchor → required slice: structural only (anchor kind, amounts, window); null ⇒ pass-through, no reordering.
public interface IVesselSliceOracle { VesselFacetSlice? SliceFor(VesselAnchor a, VesselPhysicalGoal g, IReadOnlyList<VesselMachine> w); }

public sealed record VesselPruneRecord(VesselLaneRef Target, VesselProfileKey Key, VesselAffordanceSummary Why);
public sealed record VesselNounReport(IReadOnlyList<VesselPruneRecord> Pruned, int UntestedWithheld,
    IReadOnlyList<(VesselProfileKey, VesselAffordanceWitness)> WrittenBack, IReadOnlyList<VesselProfileKey> Surprises,
    int HarnessProbes, int Recordings);

public sealed record VesselNounPlanResult(VesselPlanResult Inner, VesselNounReport Report,
    bool MinimalityUnproved,              // Inner.MinimalityUnproved || UntestedWithheld > 0
    bool MinimalityConditionalOnEvidence, // Pruned.Count > 0 : minimal AMONG UNPRUNED, harness-scoped evidence
    IReadOnlyList<(VesselPathCertificate Cert, IReadOnlyList<VesselCollateral> Warnings)> Annotated);

public static class VesselNounPlanner
{
    public static VesselNounPlanResult Plan(VesselNounScene scene, VesselPhysicalGoal goal, VesselRegime regime,
        VesselPlanBudget budget, VesselProfileStore store, IVesselSliceOracle slices, VesselNounPolicy policy);
}
```

**Stage 1: fast coarse filter, inside `Candidates()`:**
- Pull the inner static bindings.
- For each binding with a `Target` inside a noun, take `key = (BodyKey, SliceFor(anchor), facetMap)` and `s = store.Summarize(key, goal.Ticks, sceneRev)`.
- Tier each binding:

| Tier | Condition | What happens |
|---|---|---|
| 0 | `Supports` and not `Readied` | Emitted first |
| 1 | No target, or no slice | Emitted in the inner source's order |
| 2 | `Untested` | Emitted only while the ration lasts (`MaxUntestedPerAnchor` and `MaxUntestedPerPlan`); otherwise `UntestedWithheld++` |
| 3 | `Breaks`, where no collateral site is referenced by any caller goal clause | Emitted last; any certificate that uses it is **annotated** with the collateral |
| Pruned | `Resists` on the required slice at a matching horizon | Not emitted; a `PruneRecord` is written |
| Pruned | `Breaks` where some collateral `Site` lane is referenced by a caller goal clause (a goal-protected facet) | Not emitted; a `PruneRecord` is written |

- **No clause is ever added to the caller's goal.** A protected facet is defined *only* by the caller's own clauses.
- **Unready-but-structural Supports** (`Readied = true`) goes in Tier 2 with the Untested ones. That is honest: the body as it is now has not been shown to work.
- Every binding still passes `IsBindingAllowed` and `VesselCertify.Path`. **Stage 1 orders and prunes; it never certifies.**

**Stage 2: deep zoom.** It starts when Stage 1 returns `Unresolved`, or a *surprise* occurs, or the frontier is *ambiguous* (only Tier-2 or Tier-3 bindings left).
- **Surprise:** a Tier-0 binding's scene certificate fails. The observer writes a Scene-scope Resists or Breaks, adds the key to `Surprises`, and never deletes the Harness witness.
- **What Stage 2 does:**
  1. For each withheld Untested target (in order of slice-port fit, up to `MaxHarnessProbes`), it runs the **harness probe**. That means two `Certify.Path` calls (driven and control), plus the readiness counterfactual if needed. The result is written back as a Harness witness.
  2. It reruns the planner with Stage 2 rations: the same budget object, so the shared recording counter carries over.
- **Write-back on every fork.** `IVesselCertificateObserver.Observed` receives each certificate together with the binding that last extended the path. If that binding targeted a noun, the certificate is classified *in scene*. The certificate already contains the pressures, so the classifier needs no extra run when the scene goal already protects the facet. Otherwise it charges one control run. The result is written as a Scene witness. Scene witnesses never become portable.

**Never bypassing `VesselCertify.Path`:**
- Harness probes, scene forks, synthesis candidates and induction checks all call `VesselCertify.Path` and nothing else that executes.
- A reflection test (in the M1 style) asserts that `Nouns/` contains no direct calls to `VesselRecorder`, `VesselProject.Record`, `VesselPressureRead.Record` or `VesselWorld`.

### Fork 5: Two-way structural discovery

#### Forward: affordances and avoidances → candidate bodies

**Why this does not use the M1 planner.**
- Bodies that explain a draining observation need stock. A pre-filled cell is fiat (`IsFiatAction`, `VesselCertify.cs:42-55`).
- M1 also adds only unit-capacity cells (see `m1_findings.md` §3).
- So M2 adds a deliberately tiny, bounded **motif enumerator**. It proposes; `Certify.Path` judges.

```csharp
public sealed record VesselMotifGrammar(int MaxStores = 2, int MaxSharedGates = 1, int MaxSpareCouplings = 1,
    IReadOnlyList<int> Caps = default!, int MaxCandidates = 64);   // caps from the observations, never invented
public sealed record VesselObservation(VesselFacetSlice Slice, IReadOnlyList<int> PortLanes, VesselAffordance Seen,
    IReadOnlyList<VesselTimedEdit>? Dose = null);                   // probe edits; may contain fill (probe-only fiat)
public sealed record VesselSynthesisResult(IReadOnlyList<VesselMachine> Class, bool Truncated,
    IReadOnlyList<VesselTimedEdit[]>? Discriminator, IReadOnlyList<VesselPrediction> Predictions);
public enum VesselPredictionKind { Agreed, Ambiguous }               // never "safe" unless every member agrees
public sealed record VesselPrediction(VesselObservation Query, VesselPredictionKind Kind, VesselAffordance? Value);
```

**The algorithm:**
1. **Enumerate** bodies over the shell's published ports. Bodies are shaped by:
   - stores (each a cell with cap from `Caps`, init 0);
   - outlet pipes;
   - an optional shared gate (one landmark or word gating several pipes);
   - an optional `P~` coupling (a load gauge landmark triggers a spare from store to exterior).

   Duplicates are removed by `VesselBodyKey.Structure`. Each candidate is ordered by element count.
2. **Keep** a candidate if *every* observation reproduces. Each observation is run as harness driven plus control through `Certify.Path`, with the dose's `fill` probes giving the stock, and classified as in Fork 3. **The class is the set of all survivors at the lowest element count that has any**, together with `Truncated` if `MaxCandidates` stopped the enumeration.
3. **Discriminate.** If the class has more than one member, pick an experiment from a bounded menu: "drain dose d on port i, then read every port", for d from 1 up to the max cap.
   - Each menu item is one logical `VesselRoleProbe` with per-candidate edits, passed to `VesselCandidates.EvaluateCandidates`.
   - Choose the item whose `Timed` separation gives the most groups, with the smallest d breaking ties.
4. **Predict.** For any query, answer `Agreed(v)` only if every class member gives `v`. Otherwise answer `Ambiguous`. **This is the zero-false-safe guarantee**: Supports is never predicted while some live member Breaks.

#### Reverse: nouns → a verb role contract

**Readiness is factored out first.** For each body in the pool, run the slice harness:
- **as is**;
- **readied**: probe-only state edits, never structure. The menu is {all owned cells filled to cap, all owned cells emptied}, applied as `@0` `fill` probes. `fill` is fiat, but probes may use fiat (`VesselCertify.IsFiatAction` doc).

| As-is result | Readied result | Class |
|---|---|---|
| Supports | — | `Ready` |
| Resists | Supports | `RightStructureUnready` |
| Resists | Resists | `WrongStructure` |
| Breaks (either run) | — | `Breaks` |
| Anything else | — | `Undetermined` (stays out of induction) |

The readiness menu is deliberately small. A body that needs a non-uniform state stays `WrongStructure` *with* `ReadinessMenuExhausted = true`, which is reported and never hidden.

**Relation atoms** are grammar-level and parametric, not capability tags:

```csharp
public enum VesselPathGating { Any, Gated, Ungated }
public abstract record VesselAtom;
public sealed record ReachAtom(int FromPort, int ToPort, bool ViaOwnedStore, VesselPathGating Gating, int MinCap) : VesselAtom;
public sealed record LeakAtom(int StorePort, VesselPathGating Gating) : VesselAtom;            // store→exterior, not via a port
public sealed record SpareAtom(int FromPort, int TriggerPort, int AtOrBelowLoad) : VesselAtom;  // a P~ the slice's own load recruits
public sealed record VesselAtomLiteral(VesselAtom Atom, bool Positive);
public sealed record VesselRoleContract(IReadOnlyList<VesselAtomLiteral> Literals, VesselFacetSlice Slice);
```

- Atoms are computed by graph reads over the body and the facet binding. Ports are referred to by *slice port index*, never by cell number, so they are relabel-invariant by construction.
- The atom universe is finite: |ports|² × gating × a few caps, under 200 for 3 ports.

**Induction:**
- **S** = the atoms true of *every* structural positive (`Ready ∪ RightStructureUnready`): the least general generalisation and FCA intent A′.
- **G** = the minimal subsets of S, plus negated atoms that are false for all positives, that exclude every negative (`WrongStructure ∪ Breaks`). Enumeration is capped. If the cap is hit, the result is `Unresolved` with S still reported.
- If more than one minimal G exists, the result is the **class**. Nothing is picked from it.

**Closure and the Galois round trip:**
1. **Closure:** A″ = {pool bodies satisfying S} must equal the structural positives. If it does not, the atom language cannot separate the pool, and the report names the offending pair. That is the "underdetermined" verdict.
2. **Round trip:**
   - Run the forward enumerator restricted to the atom literals of the minimal G, producing synthesised bodies B*.
   - Every body in B* must harness-classify as `Ready` or `RightStructureUnready`. That is soundness: zero false-safe.
   - Re-run induction on B* ∪ the original negatives. It must recover the same G, or a G′ whose literals imply G's on the pool. That is A″ = A on the closed set.

---

## 3. The four test suites (all fixtures have their names stripped)

*Fixture conventions:*
- `Lens`, `Target` and `Name` strings are set to `""` in a **lens-stripped twin** of every test.
- Each twin asserts identical verdicts, classes, contracts and recording counts.
- Each Suite D test also runs a **renumbered twin**: owned cells permuted and the same map applied to the edits. It must produce identical outputs.

### Suite A: provenance versus live behaviour (`VesselM2ProvenanceTests.cs`)

**Fixtures:**
- **Template T_hold (a bucket):** store `c0` (cap 4); exterior `c1`; release pipe `c0→c1` gated on a published signal port word (closed by default); port `O c0 K0`.
  - Normative clause: **hold.** With probe `fill 0 4`, `c0 ≥ 4` from t1 to T (invariant).
- **Template T_drain (a colander):**
  - The *build* is T_hold's build plus `add 0-1 1` (an ungated leak).
  - Normative clause: **drain.** With probe `fill 0 4`, `c0 ≤ 0` by t4 (course).
- **Cracked bucket** = T_hold plus diff `["add 0-1 1"]`. **Colander** = T_drain with an empty diff. **Mystery** = the same machine with `Origin = null`.

**Assertions:**
1. **A1, identical live behaviour.** `VesselProject.Compare(cracked, colander, timing: true)` gives `Identical` on all owned cells and ports under the fill probe. The written machine text is also equal.
2. **A2, provenance is consistent for both:**
   - `Provenance(cracked, Build ++ Diff)` gives `Reproduces`, and so does `Provenance(colander, Build)`.
   - A wrong diff (`"add 0-1 2"`) gives `Differs`, which maps to `VesselProvenanceStatus.Inconsistent`.
3. **A3, normative split:**
   - The cracked bucket's own template clause (hold) is `Deviating` with cause `Deviated`.
   - The colander's own template clause (drain) is `Conforming`.
   - Replaying the cracked bucket's template **without** the diff makes hold `Conforming`. So the deviation is attributed to `Diff[0]`, and `VesselDamageReport.Cause = DiffStep(0)`.
4. **A4, the M1 repair restores retention:**
   - Run `VesselPlanner.Plan(Repair, goal = the template's hold clause as a VesselExpectationGoalClause)` on the cracked bucket.
   - It is `Certified` with a 1-edit minimal class (`cut <leak pipe>`) and no `MinimalityUnproved`.
   - `ToDerivation(winner)` appended to `Build ++ Diff` reproduces the repaired body.
   - It matches T_hold's body under `VesselProject.Compare` on `c0` and the ports.
5. **A5, no repair is owed for the colander.** Its own clause conforms, so `Owed = false`. Hold-repairing a colander is *possible*, but asking for it is not an implied goal. The test asserts that the noun layer never adds that request.
6. **A6, unknown history stays unknown.** For the mystery body:
   - provenance is `Unknown`;
   - the damage question gives `Unknown`, never `Intact` and never `Damaged`;
   - its live profile entries can still be earned.
7. **A7, sharing works and nothing is copied.**
   - 1,000 cracked buckets referencing one template allocate one `VesselNounTemplate` (a reference-equality assertion).
   - The profile store holds **one** Harness entry per (key, slice) after probing all 1,000.
   - The recording count equals the count for one probe.

### Suite B: facets, avoidances, two-stage retrieval, abstract transfer (`VesselM2RetrievalTests.cs`)

**B-phys scene: one load-giver machine `P` (stock k = 2 in `c0`) and four candidate bodies.** The goal is written by the caller:
- `P.c0 ≤ 0` over [3..T]: the load has left the giver;
- a `VesselFlowTerm` into *any* noun's load lane;
- in variant B-phys-protected, also an expectation clause on each egg cell: `≥ 3 over [0..T]`.

| Body | Structure | Expected harness verdict on the support slice (accept 2, hold to T) |
|---|---|---|
| sturdy | load cell (cap 4) | Supports |
| flimsy | load cell (cap 1) | Resists (`RoomShort`) |
| egg-box | load cell (cap 4); egg cell (cap 3, normative hold ≥ 3); gauge landmark on the load cell (threshold 2); `P~` egg → exterior `^gauge:+` | Breaks (`Rupture`, plus `NormativeDeviation` on the egg cell) |
| mystery | Structure hidden from Stage 1: no witnesses | Untested |

1. **B1, harness classification.** Each verdict above, with collateral sites named, and the control run showing no rupture.
   - The egg-box **support response is Reached**. The verdict is Breaks *only* through collateral: the unselected facet stays live.
2. **B2, Stage 1 (protected variant, store pre-filled with the B1 witnesses).**
   - Emission order: sturdy is in Tier 0.
   - Flimsy is pruned (Resists) and egg-box is pruned (Breaks on a goal-protected egg lane).
   - Mystery is withheld (the ration was not needed).
   - Result: `Certified`, and the winning path targets the sturdy body.
   - `Report.Pruned.Count == 2` and `MinimalityConditionalOnEvidence == true`.
   - **No certificate in `MinimalClass`** has an egg-cell deviation.
3. **B3, Stage 2 (the sturdy body is removed from the scene).**
   - Stage 1 is `Unresolved`, and Stage 2 harness-probes the mystery body (built safe, as a sturdy twin with relabelled cells).
   - A Harness Supports is written back, and the rerun is `Certified` on the mystery body.
   - Assert the order in `Report.WrittenBack` and `HarnessProbes == 1`.
4. **B4, a dangerous mystery body.** Same as B3, but the mystery body is an egg-box twin with relabelled cells.
   - The Stage 2 probe writes Breaks, and the egg-box twin is pruned as protected.
   - The final result is `Unresolved` with `BestPartial` kept. **No returned certificate crushes eggs.**
   - Crushing happened only on counterfactual clones: `CallerUntouched` holds on every certificate.
5. **B5, unprotected honesty.** Without the egg clause, egg-box is Tier 3. If it is chosen, its certificate appears in `Annotated` with `Rupture` collateral. The goal is never silently extended.
6. **B6, surprise.**
   - Pre-seed a *false* Harness Supports for flimsy (a horizon-3 witness, while the goal horizon is 8).
   - `Summarize` treats it as Untested because the horizon is too short.
   - Re-seed it at horizon 8. The scene certificate then fails, a Scene Resists is written, and `Surprises` contains flimsy.
   - The Harness witness remains, and the contradiction is recorded.
7. **B7, sharing by key.** Two relabelled sturdy twins share one Harness entry. A full and an empty sturdy body do **not** share one (state is part of the key).

**B-abstract: a bridge across a temporary feed pause (no source instance).**
- **The slice "bridge":**
  - driver `U`: exterior feed → pipe → handoff, with probe edits `cut` at t2 and `recruit`/restore at t6 (the pause window [2..5]);
  - driver `D`: intake cell, consuming 1 per tick to a sink;
  - **ports:** Material Out → `D.intake` (a formal proxy), and Signal In ← `U.flowing` (a formal socket).
  - **Response:** a `VesselFlowTerm` into `D.sink`, with `MinAccepted = 1`, on each tick window [t, t] for t from 2 to 7 (alive through the pause), *and* a `VesselFlowTerm` with `MaxAccepted = 0` out of the filler after t7 (temporary: it stops once the feed is back).
- **Fillers** (abstract role bodies, no source machines):
  - `F_timed`: reserve cell holding 4 (stock comes from a probe `fill`), release gated on the socket word "feed absent";
  - `F_late`: the same reserve, but release is gated through a 3-tick relay chain;
  - `F_endless`: reserve released ungated.

1. **B8:** `F_timed` gives Supports. `F_late` gives Resists with `DeadlineMissed` or a cause from the first starving tick (t2). `F_endless` gives Resists, because the "temporary" clause fails *and* its reserve is drained before the pause. The first failing clause is asserted.
2. **B9, no source instance.** The certified world's body keys are disjoint from the keys of a physical-bridge noun (two bank cells plus a span pipe). That disjointness is asserted for every `Abstract` use.
3. **B10, the literal source breaks the metaphor.**
   - Bind the physical-bridge body `OnInstance` into the same slots. It offers passage but no stock, and its upstream is cut.
   - The result is **Resists with `ShortAtSource`**. That is the collapse, shown structurally.
4. **B11, a dead idiom.** A slice whose response mentions no driver lane, or has a port without a formal slot, fails with `SliceCompile.NoContract`. The store gets no entry and the planner is unaffected.

### Suite C: forward synthesis and shared store versus shared gate (`VesselM2ForwardTests.cs`)

**Shell:** two outlet ports (Material Out) and one optional load port. Grammar: `MaxStores = 2`, `MaxSharedGates = 1`, `MaxSpareCouplings = 1`, `Caps = {3}`.

1. **C1, positives only.**
   - Observations: "open outlet 1 → ≥1 crossing by t3" and "open outlet 2 → ≥1 crossing by t3", each with the store pre-filled by a probe.
   - The class at the minimal element count contains **exactly** {S1 = one store feeding two gated outlets, S2 = two stores, S3 = two stores behind one shared gate}.
   - The test asserts membership by structure key and `Truncated == false`.
   - Every untested query, such as "load port ≥2 → outlet-2 store keeps 3", returns `Ambiguous`, or `Agreed` only where all three agree.
2. **C2, avoidance forces coupling.**
   - Add the observation: "load 2 on the load port → outlet-2 store is lost to exterior (Breaks, Rupture)".
   - No member without a `P~` survives. The class becomes the `P~`-coupled variants only, for example a load gauge triggering a spare from store 2 to exterior over the S1, S2 or S3 base.
   - With `MaxSpareCouplings = 0`, the class is **empty** and the result is `Unresolved`, **never** "no body explains it".
3. **C3, finite-dose discrimination.**
   - The menu chooses "drain dose 1 on outlet 1 (gate 1 open for t1 only), then open outlet 2 and read both outlet crossings over [1..6]".
   - Expected `Timed` separation, with three groups:
     - S1: outlet 2 yields 2, because the shared store went down;
     - S2: outlet 2 yields 3, and outlet 2 does not flow during the dose;
     - S3: outlet 2 flows *during* the dose, because the gate is shared.
   - Assert that the separation lands at the earliest tick where S3 diverges (t1 or t2 per relay latency), and that the chosen d is the minimum.
4. **C4, zero false-safe.**
   - For each query in a fixed list of 12, compare the prediction with ground truth from each class member.
   - It must never happen that the prediction is `Agreed(Supports)` while some member Breaks or Resists.
   - The count of `Ambiguous` predictions is asserted, so the test also shows the class is not over-pruned.
5. **C5, bounds.** `MaxCandidates = 4` makes C1 return `Truncated = true` with a partial class. Recordings stay at or below the budget.

### Suite D: reverse role induction, readiness, Galois round trip, hygiene (`VesselM2ReverseTests.cs`, `VesselM2HygieneTests.cs`)

**Slice "store-then-release":**
- **Ports:** In (material), Out (material), Release (signal).
- **Response:** accept 2 by t2; hold ≥ 2 over [2..5]; after the Release word at t5, deliver ≥ 2 to Out by t8.

**Pool** (9 bodies; the expected class is in brackets):

| # | Body | Expected class |
|---|---|---|
| 1 | intact store and gated release, pre-stocked | Ready |
| 2 | the same, empty (In unused, Out needs stock) | RightStructureUnready |
| 3 | store with an ungated leak to exterior | WrongStructure (`LeakAtom` Ungated) |
| 4 | sealed store, no release pipe | WrongStructure |
| 5 | zero-cap wall | WrongStructure |
| 6 | coupled relay: store with `P~` to exterior triggered by load ≥ 2 | Breaks |
| H7 (held out) | #1 renumbered, plus an inert extra cell | Ready |
| H8 (held out) | two parallel stores, both gated on Release | Ready |
| H9 (held out) | release gated on the wrong signal lane | WrongStructure |

1. **D1, readiness.**
   - #2 is `RightStructureUnready`, not `WrongStructure`.
   - As-is cause `ShortAtSource`; the readied run gives Supports.
   - Its key's `State` differs from #1's, and its `Structure` is equal.
2. **D2, induction from #1–#6.**
   - **S** contains `Reach(In→store, owned, cap≥2)`, `Reach(store→Out, Gated by Release)`, `¬Leak(store, Ungated)` and `¬Spare(load≤2)`.
   - **G** = a unique minimal contract, asserted literally. Its literals refer only to slice ports, and it contains **no** state atoms (readiness was factored out).
3. **D3, generalisation.** The held-out H7, H8 and H9 are classified correctly by the contract, and the contract's predictions agree with their harness runs.
4. **D4, Galois closure.** A″ over the pool equals {#1, #2, H7, H8}. A deliberate twin with the same atoms but a different behaviour, for example a release delayed past t8 by a relay, makes closure **fail** with that pair named. The report says the atom language is too coarse, and the test asserts that this report exists rather than a guess.
5. **D5, round trip.** Synthesise bodies from G (forward, restricted). Every one is Ready or RightStructureUnready in the harness, and re-induction recovers G.
6. **D6, invariance.**
   - The renumbered and lens-stripped twins give identical classes, S, G and closure.
   - Shuffling the pool order gives an identical result (sets, not sequences).
7. **D7, hygiene (`VesselM2HygieneTests.cs`), source scans over `Gojo.EncodingC/Vessel/Nouns/*.cs`:**
   - no `float`, `double`, `decimal` or `Math.`;
   - no string operations (`Contains`, `StartsWith`, `Split`, `IndexOf`, regex) on any `Refusal` or `Detail` field;
   - no read of `Lens`, `Target`, `Name` or `Assumption` (reflection plus scan);
   - no enum member or identifier from a short list of banned capability words (`Container`, `Fragile`, `Support`, …);
   - the "only judge" reflection check (Fork 4);
   - SHA-256 of the 18 Core files;
   - `CallerUntouched` on every certificate observed in Suites A–D;
   - the existing 861 tests, the 36/36 + 72/72 sealed replay, and the M1 tests run unmodified.

   *A note on the banned-word scan:* it guards against capability *fields*, not against comments. Slice instances in fixtures are named `S0`, `S1`, and so on.

---

## 4. Phased implementation plan

### M2.0: plumbing, honesty and keys (target: about 18 tests)

**Files:**
- `Plan/VesselSkeletons.cs`: the `Target` field. The binder sets it in `BuildCrossMachineRoute` and `BuildCrossMachineWordGate`.
- `Plan/VesselPlanner.cs`: `IVesselCertificateObserver`, `RecordingsUsed`, and optional `MaxRecordings`.
- `Plan/VesselCertify.cs`: return `Recordings` on the certificate. This is an additive field, computed by counting the `Record` calls it already makes.
- New `Nouns/VesselBodyKey.cs`, `Nouns/VesselProfile.cs` (enums, witness, store, summary) and `Nouns/VesselNoun.cs` (template, origin, noun, provenance status).
- Tests: `VesselM2FoundationTests.cs` and `VesselM2HygieneTests.cs` (scaffold, 18-file SHA).

**Gates:**
- (a) All 861 existing tests are unchanged and green. `ForksUsed` and `TicksExecuted` keep their old values.
- (b) `RecordingsUsed` equals an *independently counted* number of recordings on 3 fixtures, including a binder sensitivity case.
- (c) The body key is equal across 20 random renumberings of 5 fixtures and differs across 10 near-miss pairs. On a forced cap hit the key is `Unique` and the store shares nothing.
- (d) `Summarize` truth table: empty gives Untested; a short horizon gives Untested; Breaks plus Supports gives Breaks with `Contradicted`; a scene witness with a mismatched revision is ignored.

**Biggest risk:** the body key. Canonical labelling is graph isomorphism.

**De-risk:**
- WL refinement plus a permutation cap (720).
- The `Unique` fallback guarantees *no false sharing*.
- Measure the hit rate on the existing 36-item corpus bodies before M2.1.

### M2.1: provenance, slices, harness and avoidance classifier (Suite A, Suite B B1, B7–B11; about 20 tests)

**Files:**
- `Nouns/VesselProvenanceRead.cs`: the consistency check, the normative evaluation, and damage attribution by replay without the diff.
- `Nouns/VesselFacetSlice.cs`: slice, ports, `SliceCompile`, facet binding.
- `Nouns/VesselHarness.cs`: compose `OnInstance` or `Abstract`; driven and control runs through `Certify.Path`; readiness probes.
- `Nouns/VesselCollateralClassifier.cs`.
- Test fixtures in `VesselM2Fixtures.cs`.

**Gates:** A1–A7 and B1, B7–B11 as written. The classifier is total: every certificate pair maps to exactly one of {Supports, Resists(cause), Breaks(collateral), no-witness}.

**Biggest risk:** attributing Breaks.
- Control runs could differ for reasons unrelated to the drive, such as a driver's own exterior.
- The `Irreversible` check could fire on stock that legitimately crossed the slice's ports.

**De-risk with a spike first**, on the egg-box and the colander-as-seat: confirm that rupture is visible as an accepted transfer on the `P~` index, that the colander drains equally in both runs, and that netting stock through port pipes is exact. If netting proves ambiguous, `Irreversible` degrades to "reported, not Breaks" until fixed. That is honest, and it is recorded in the findings.

### M2.2: two-stage retrieval inside M1 (Suite B B2–B6; about 12 tests)

**Files:**
- `Nouns/VesselNounBindingSource.cs`;
- `Nouns/VesselSliceOracle.cs`: structural anchor → slice (CellOutflow/CellInflow with amount and window → a sink-hold or source-give slice; otherwise null);
- `Nouns/VesselNounPlanner.cs`: the Stage 1 → Stage 2 driver, the report, the annotation.

**Gates:**
- B2–B6.
- **The baseline equivalence gate:** with an empty store and a slice oracle that always returns null, `VesselNounPlanner` gives a result identical to `VesselPlanner.Plan` (same `MinimalClass` keys, `ForksUsed` and trace) on all M1 plan and repair fixtures.
- **The budget gate:** harness probes and plan forks share one recording counter that never exceeds `MaxRecordings`.

**Biggest risk: context dependence.** A harness witness may not transfer into a scene: different horizon, a different neighbour contesting a port.

**De-risk:**
- Harness evidence only *orders and prunes*, and the result carries `MinimalityConditionalOnEvidence`.
- Scene surprises are written back and never overwrite anything.
- B6 is the canary test. Write it first.

### M2.3: two-way discovery (Suites C and D; about 16 tests)

**Files:**
- `Nouns/VesselMotifEnumerator.cs`: grammar, enumeration, survivors.
- `Nouns/VesselExperimentChooser.cs`: dose menu → `EvaluateCandidates` → best partition.
- `Nouns/VesselRoleAtoms.cs`: atom extraction by graph reads.
- `Nouns/VesselRoleInduction.cs`: readiness classes, S and G, closure, round trip.

**Gates:**
- C1–C5 and D1–D7.
- The final integration: the 861 baseline tests plus about 66 new ones, all green.
- The sealed 36/36 + 72/72 replay.
- SHA of the 18 Core files.
- An M2 findings doc written in the M1 style, including every `Unresolved` and every `ReadinessMenuExhausted` that was hit.

**Biggest risk: the expressiveness of the motif grammar and the atom language.**
- Too weak, and C1 or D2 cannot separate their cases.
- Too rich, and the class explodes.

**De-risk:**
- Freeze the grammar *before* writing the fixtures.
- Hard-cap candidates at 64 and the G enumeration at 256 subsets.
- D4 deliberately proves that the system *reports* a too-coarse language instead of guessing.
- If C1 does not produce exactly three members, fix the fixtures' observation horizon, never the classifier.

---

## 5. What M2 does **not** claim, and where the M3 walls cut

- **W-typed (mixed stock):**
  - "Holds water but not sand" cannot be expressed.
  - Every store holds one undifferentiated count.
  - Port *kinds* (Material versus Signal) are the only typing.
- **W-mobile:**
  - "Carry the filled box elsewhere" cannot be expressed.
  - A body never changes its neighbours during a run.
  - Physical reuse is limited to bodies that are already placed in the scene.
- **W-identity:**
  - Profile sharing is *by structural and state key*. "This particular box I tested yesterday" has no identity beyond that key.
  - Two isomorphic boxes with the same state are evidentially the same box. That is correct in this world, and it is not yet individual identity.
- **Geometry:**
  - Height, fit and orientation cannot be expressed.
  - "Support" here means accepting and holding a load count, not being raised off the floor. The fixtures are named S0, S1, and so on so that nobody reads more into them.
- **Minimality and completeness:**
  - Always relative to the motif grammar, the atom language, the readiness menu and the budgets, as stated in each result.
  - `Truncated`, `MinimalityUnproved`, `MinimalityConditionalOnEvidence` and `ReadinessMenuExhausted` are reported and never folded into a verdict.
