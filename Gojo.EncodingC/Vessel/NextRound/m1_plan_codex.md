# Milestone 1 — Scoped directed diff and certified physical paths

**Decision.** Use two related reads, not one universal diff. Core compares selected physical evidence and certifies a supplied fork or edit. EncodingC turns unmet constraints into bindings, proposes edits and schedules retries. A plan ends in replayable evidence, not a commit to the caller's world. M1 changes neither the VESSEL-3 grammar nor settlement.

The governing structure is:

```text
before site -> (declared correspondence / basis) -> after site or target
                         |
                  scoped read witness
                         |
           open input ports of a transition skeleton
                         |
     bound transition -> fork step -> retained passage / residue
                         |
           blocking relation -> prerequisite -> retry
```

The cells, attached directed pipes, seams, ODV support and selected occurrences carry the meaning. The records below are narrow read and replay interfaces. Removing the records would not remove the connections, material movement, or blockage they describe. A skeleton is open transition structure, a binding is one instantiation, and an episode is a binding plus ticked evidence. Do not treat a successful binding as a new concept or bake its identities into a skeleton.

## 1. Audit

Paths in this table are relative to `Gojo.Encoding/Core/Vessel/` unless noted. Implemented behavior below is based on source inspection, not a test run in this planning phase.

| Surface | Reuse and boundary |
| --- | --- |
| `VesselModel.cs`, `VesselWords.cs` | `VesselRef`, `VesselGate`, `VesselPipe`, `VesselEndpoint`, `VesselMachineState` and word masks are the structural vocabulary. Keep the four ODV bits and the existing distinction between certain and possible gate tests. No noun or action ontology. |
| `VesselCompare.cs`, `VesselProjection.cs` | Construct `VesselWatch` directly for single-machine observation and prefer `VesselProject.Record` / `VesselProjection` for cross-machine roles and passages. Reuse `VesselLaneValue`, `VesselProjectedValue` and timed comparison as applicable. `Compare` is not a directed per-role diff. A passage sample has accepted signed flow and cumulative total, not blocked offer or a reason for zero movement. |
| `VesselRuntime.cs` | `VesselMachine.Count` accounts for resolved proxies. `Word`, `Step`, `Gated` and `Ends` define word/gate/direction reads. `VesselWorld.Tick` owns actual offer/allocation, pre-tick room and rotors. After a tick, `F/T` are accepted signed flow/total, `B = offer - accepted`, `D = width - offer` for a finite source with a resolved move. Zero in all four is not proof a gate opened. `Refused`, `Unbound` and internal `Skip` are not a typed causal trace. `RunSpecimen` clones input, but is not a live continuation API. |
| `VesselEdits.cs`, `VesselAssembly.cs`, `VesselStitch.cs`, `VesselOperators.cs` | `VesselEdits.TryApply` accepts an existing edit string and validates before commit. There is **no** typed `VesselEdit` and **no** `VesselOperators.TryEdit` in this worktree. Use **`VesselAssembly.TryEdit`** for guarded assembly edits. Use `VesselOperators.Drive` for explicit driver connections, `Observe` for non-taking readers, and `Nest/Range/Lift/Concat` for composition and addressing. Do not use projection as publication or bypass stitching by directly patching model lists. Appending a lane uses the existing `watch` edit (which replaces O), preserving the whole old prefix. |
| `VesselOutcomeTable.cs`, `VesselCandidates.cs` | Use outcome tables for already supplied variants and `EvaluateCandidates` for role-aligned declared probes, not generation. Distinguish a clean split from missing role, stitch/edit refusal or ran-with-world-refusal. M1 reads typed evidence rather than relying on formatted partition keys to establish exact state equality. |
| `VesselPhase.cs`, `VesselExpectation.cs`, `VesselRefine.cs` | `Check`, `Evaluate` and `CheckPassivity` retain phase, deadline, breach and observer-passivity evidence. `VesselRefine.Check` is declared-suite behavioral evidence, not an equivalence theorem. Phase passage corroboration is specific to an aligned total landmark. Use exact count constraints when positive occupancy alone is too weak. |
| `VesselPartialIndex.cs` | `VesselPartialSignature.Of` separates Established from Owed, useful as a future prefilter, not a role binder or absence proof. `VesselExpectation.Provenance` can replay a `VesselDerivation` without inspecting Target. Neither is necessary to solve M1. |
| `Gojo.EncodingC/Vessel/VesselProbeGen.cs`, `VesselSegment.cs` | Leave both untouched and unreferenced by the M1 implementation. ProbeGen budgets contrast probes against supplied candidates, not repairs. Segment retains/reopens cover boundaries and residuals for one recording, not successive path states. Adopt the discipline of declared budgets and scoped evidence, not either API. |

**Actual gaps.** A directed comparison has to retain aligned roles, both reads, observation availability and provenance. There is no goal-to-template binding, no verified cross-run causal repair search, and no failure-to-prerequisite loop. Two small Runtime seams need specific attention: exact fork continuation and recording actual pre-transfer blockage evidence. `VesselProject.Record` calls `Init` even on clones. `VesselMachine.Clone` alone does not carry a world's rotors or resolved topology; constructing a new world resets rotors. Never label either a live continuation. Also `VesselProject.ClassifyRefusals` currently bins diagnostics via a formatted prefix. M1 must not depend on those prefixes. Preserve legacy strings for presentation, source M1's evidence from typed outcomes.

## 2. Architecture and proposed contracts

### Placement and execution

Put pure scoped comparison, typed local witnesses, and execution of a **supplied** fork in `Gojo.Encoding.Core.Vessel`. Put goal conjunctions, bindings, candidate enumeration, rank/cost, path frontier and prerequisite policy in `Gojo.EncodingC.Vessel.Planning`. EncodingC already references Gojo.Encoding and targets net10.0. No new project is needed to prove the seam. Core has no reference to EncodingC or benchmark artefacts. Canonical Axiom 1 locates meaning in connected structure. The brief's proposer rule adds an independent dependency restriction, consistent with that axiom.

Core gets a narrow exact live fork entry point. Clone the full runnable component using Core-owned code, copy current state (including K, T, marks, jumps and recruited-spare flags), reconstruct/check topology and copy both rotor arrays by resolved owner address. Do not call Init, Gather or Judge on the clone before its first planned operation. The source must be a coherent initialized world with no concurrent mutation during capture. A detached machine carrying State is not sufficient. Keep a captured root private to verification, do not expose mutable snapshot records or reconstruct a world from projected counts. Scope continuation to one root capture and its branches. Structurally edited program candidates instead start fresh, with guards on template edits before execution. M1 live paths may wait or activate a declared spare, and may use predeclared scoped driver actions that do not change assembly seams. No arbitrary live rewiring across a witnessed boundary.

### Two tiers and exact representation

Illustrative C# signatures below use immutable/read-only collections at the public boundary. Freeze contents on capture. All role IDs and coordinates are scoped, not global semantic identifiers.

```csharp
// Gojo.Encoding.Core.Vessel, proposed
public readonly record struct VesselReadPoint(
    int Scope, int Run, int Tick, uint WorldRevision, uint Revision);
public sealed record VesselReadSide(VesselReadPoint Point, VesselProjection Projection,
    int Horizon);
public enum DiffDisposition { Changed, Unchanged, Unobserved }
public enum ReadGap { OutsideProjection, AbsentRole, OpenSlot, Unknown,
    Refusal, EditRefused, StitchRefused, RanWithWorldRefusal, Unaligned, OutOfHorizon }
public readonly record struct GapEvidence(ReadGap Gap, int? EvidenceOrdinal);

public abstract record SiteRead;
public sealed record LaneRead(VesselProjectedValue Sample) : SiteRead;
public sealed record PassageRead(VesselPassageSample Sample) : SiteRead;
public readonly record struct DiffSite(VesselLaneRef? Lane, VesselPassageAddress? Passage);
public sealed record AlignedSite(int Role, DiffSite? Before, DiffSite? After,
    int BeforeBasis, int AfterBasis); // basis is +1 or -1, not time reversal
public sealed record SideRead(SiteRead? Sample, IReadOnlyList<GapEvidence> Gaps);
public sealed record DirectedChange(AlignedSite Site, SideRead Before, SideRead After,
    DiffDisposition Disposition);
public sealed record VesselDirectedDiff(VesselReadSide Before, VesselReadSide After,
    IReadOnlyList<DirectedChange> Rows);
```

Require exactly one address kind in each present DiffSite. Enumerate the declared comparison domain, not just intersections or changes. Resolve absent role from declared mapping or typed address validation, open slot from a formal binding, outside projection from an existing but unselected address. Read unknown from a selected unread count or indeterminate word. Refusal evidence can coexist with usable samples for diagnosis, but a hard run refusal cannot certify even a numerically matching affected result. Preserve separate reasons on each side even when both make the comparison unobserved. Current Record short-circuits on an invalid projection header. Either preflight and record the valid subprojection plus explicit absent rows, or mark remaining rows unobserved if no recording was made. Never infer observations from a refused run. Treat empty and all-support words as unresolved in exact M1 diffs. Compare other exact observed support sets as sets, not as equal underlying singleton values. For goal satisfaction, only a support wholly inside the wanted mask proves compliance, disjoint support contradicts, and overlap is unresolved. This does not make exact sample inequality the same as goal violation.

A timed snapshot compares two specified occurrences. Never align unrelated ticks by matching values. For a trace, use an explicit sequence of paired points. M1 certifies timed paths only. Reorientation transports word masks via `VesselWords.Reorient` and signed passage components via the declared passage basis, while counts and unsigned B/D do not flip. Reject incompatible bases or lane kinds as unaligned. Keep raw values and orientation even when the normalized comparison is unchanged. Offsets/relabeling transport addresses and edit operands as well as the goals.

`WorldRevisionOf` today is projection-independent FNV over written program, horizon and timed edits, not a digest of live state, not collision-proof and not invariant under rewriting addresses. Keep actual values on **both** sides, never manufacture equality across variants. Two views of the same recorded run must agree on run lineage, world revision and occurrence for same-event claims. Two different revisions may be compared with explicit correspondence and paired scenario/occurrence, but cannot certify same-event precedence. Core verifies against the actual captured root or exact replay recipe, not hash equality. For live execution pair the existing encoding fingerprint with a fresh opaque per-capture run identity and local step index. For M4, scope/run/occurrence and observed domain are separate from underlying program revision, so an older scoped recording can be compared without being rewritten to agree with current reality. No authority map, automatic propagation, or epistemic seam policy in M1.

```csharp
// Gojo.EncodingC.Vessel.Planning, proposed
public readonly record struct TickWindow(int First, int Last);
public abstract record GoalClause;
public sealed record CountIn(int Role, TickWindow Window, int Min, int Max) : GoalClause;
public sealed record WordIn(int Role, TickWindow Window, int AllowedSupport) : GoalClause;
public sealed record Transfer(int PipeRole, int FromRole, int ToRole, TickWindow Window,
    int MinAccepted, int MaxAccepted) : GoalClause;
public sealed record PhaseIs(VesselPhaseContract Contract) : GoalClause;
public sealed record ExpectationHolds(VesselExpectationContract Contract) : GoalClause;
public sealed record GoalProbe(int Scenario, IReadOnlyList<VesselTimedEdit> Inputs,
    IReadOnlyList<GoalClause> Clauses);
public sealed record PhysicalGoal(VesselProjection Focus, int Horizon,
    IReadOnlyList<GoalProbe> Probes);
public enum ClaimRead { Met, Contradicted, Unresolved }
public sealed record GoalGap(int Scenario, GoalClause Expected, ClaimRead Read,
    VesselReadPoint? FirstWitness, VesselDirectedDiff? AlignedChange,
    VesselPhaseEvidence? Phase, VesselExpectationEvidence? Expectation,
    IReadOnlyList<GapEvidence> Missing);
public sealed record VesselGoalDiff(PhysicalGoal Goal, IReadOnlyList<GoalGap> Clauses);
```

Role integers index declared lane or passage slots, with per-candidate bindings to numeric addresses. No manufactured address for a missing candidate role. `PhysicalGoal` represents connected constraints at the selected boundary: shared role references express co-binding, directed transfer connects a passage and its actual resolved source/destination, then temporal bounds and numeric requirements read it. For a structural actor requirement bind the machine of the witnessing pipe to the machine owning the source role (or expressly to another declared part). Use role/part paths as referents, never a name or expected patch. When the winning passage doesn't exist in the original program, leave its formal role open and record whether an exhaustive scan of the **selected** origin's legal incident pipes proves no such passage. An absent observation by itself is not proof of absence. Transfer ranges are integer sums of *accepted* flow in the requested structural direction, with finite bounded ticks. A clean alternative can satisfy a constraint without matching golden trace bytes. A state-only goal is the one-scenario subset without phase, provenance or causal claims. For bounded count goals the evaluator retains the observed sample and interval, not a fake after sample. Structural and behavioral goal differences use the same aligned readers, but are not a special case of literal state equality.

### Binding, proposal and certification

The initial library matches local relation patterns, then lowers to existing primitives. Limit the first implementation to incident pipes, declared component boundaries, and one seam hop per candidate. Use open slots for source, receiver, existing passage, existing publication or observed gate word and time window. Example:

```text
source(a) -> pipe(p) -> receiving site(b)
                 ^
              gate(k) <- published observed word(q)
```

Use endpoints resolved through owned cells/proxies, capacity/cost compatibility, orientation, visible publication and part boundaries to join slots. If no incident pipe can witness the wanted transfer, generate add or retarget variants. If a matching transfer ends locally rather than at the desired remote owner, allow a publication/proxy/retarget bundle. If a dependent step fires independently of an event, try a socket binding to candidate event-read landmarks, optionally publish the landmark, then add or replace gate conjuncts. Retain old gate variants until counterfactual probes distinguish them. A return-flow mismatch retrieves the complementary directed pipe relation (disable, enable or append). Only generate material drains into admitted existing space/sinks. No `fill`, cap increase, exterior fabrication or arbitrary port probing as an action to make an asserted delivery succeed. `fill` and cuts can be controlled test inputs, not repair shortcuts. For M1 avoid unsupported deletion, bound-seam rewrites and direct mutation.

Represent proposed bindings by their ordered slot-to-site connections, and retain only the primitive edit sequence or step schedule and the selected proof slice after success. Lower typed local numeric operands to the existing invariant edit syntax at the Core boundary (English domain labels and string-based reason classification forbidden, grammar tokens are not labels). Use `VesselAssembly.TryEdit` sequentially on a candidate branch. Publish an existing lane with `watch <old lanes> <new lane>`, create formal proxy/socket, wire the pipe to the formal port, then plug via assembly edit/stitch. Validate passivity and existing seam invariants. An incomplete intermediate may carry open evidence, but no partial bundle is published or accepted as the final repair. Structural repair happens before fresh init; no ticking a partially wired template during installation. Validate known hard refusals and unknowns before marking any candidate as certified. Use an exact selected projection and rerun every declared probe after applying the entire bundle. Do not inherit certificates from a pre-edit program or pre-composite trace.

Use uniform-cost layering for claimed minimality in the declared finite library. Allow documented tie ordering by unmet evidence relevance, not unsafe pruning using that heuristic. One primitive topology change costs one; every constituent edit of a bundle counts. Live paths use elapsed ticks and separately report number of control edits. Never claim global shortest path or exact inverse byte equality. If budget expires before exhausting cheaper admitted variants, retain the best certified path if any with minimality unproved. No winner is manufactured on ties: retain each distinct certified witness within the declared result cap and indicate truncation. Relevance ordering cannot depend on IDs beyond stable traversal of structurally corresponding positions, and tests with ties compare sets under transport.

### Failure evidence and bounded prerequisites

```csharp
// Core, optional selected instrumentation, proposed
public readonly record struct VesselGateRead(VesselGate Gate, int ObservedSupport,
    bool OpenSlot, bool Holds);
public sealed record VesselPressureWitness(VesselReadPoint At, VesselPassageAddress Pipe,
    VesselLaneRef? SourceOwner, VesselLaneRef? DestinationOwner,
    int? Direction, int? StartStock, int? StartCapacity,
    int? Offered, int? Accepted, int? Blocked, int? SourceShortfall,
    IReadOnlyList<VesselGateRead> Gates, IReadOnlyList<GapEvidence> Gaps);
// Planning, proposed
public sealed record FailureDiff(GoalGap Parent, VesselPressureWitness? Pressure,
    IReadOnlyList<GapEvidence> Refusals);
public sealed record Prerequisite(GoalClause Target, FailureDiff From,
    VesselPassageAddress RetryPipe, int Deadline);
public readonly record struct SearchLimits(int MaxTicks, int MaxEditCost, int MaxNodes,
    int MaxForks, int MaxBindings, int MaxPrerequisiteDepth, int MaxProbes);
```

Here StartStock/StartCapacity are the destination's selected pre-tick samples. Capture resolved source/destination, pre-gate word masks (before end-of-tick Gather), and actual allocations from `Tick` for selected passages. Distinguish skipped/inactive/no-direction from legitimately zero offers. Use null for inapplicable or uncaptured quantities, not for zero. Refusal evidence links by ordinal to structured stage and address information (e.g. stitch binding, contested owner and incumbent/denied passage, or edit ordinal). Add a projection-independent typed sink alongside legacy diagnostics where current APIs cannot provide the address; do not parse English. Only the runnable fork instrument knows its own exact rotation, contention and spare-recruitment order. No new settlement law. Capture disabled and enabled must yield identical runtime results.

Outside Core, a positive B with known start room zero yields a request for room at **the same resolved destination**, with target count at most capacity minus required intake. Positive B with room originally available identifies allocation pressure, not initial fullness. Don't clear a random cell or assume priority will improve. A known gate mismatch seeks a sanctioned driver whose word is actually read by that gate, preserving certainty semantics. An unknown/open gate admits observation or legal binding as prerequisites, not invented support. Contested taker can propose a different already-admitted seam or an explicitly permitted structural repair. Neither cut nor wait is a generic solution: runtime taker scanning looks at pipe endpoints, not only active flow. Edit refusal is generally terminal for that binding; if it has typed addressable premises (e.g. an explicitly open binding), propose filling that premise. Otherwise keep refusal, never reverse-engineer a suggested action from its message.

Probe failing steps on disposable children. Reopen from the last certified parent when exploring a clearing prerequisite; do not run the failed probe on the successful path. Rebind/recheck the pending step after actual clearance. Queue deduplication must not merge genuinely distinct rotor states or unknown possibilities. M1 can key by exact root plus canonical edit/schedule prefix, parent objective/role binding and remaining horizon. Additionally reject ancestor repetition of the same normalized prerequisite/blocked-site/pending-step/window on an unchanged prefix; for timed waiting, allow real tick progress only within the tick limit. Do not use projected equality or WorldRevision alone as a visited-state key. Suggested experiment limits are 12 live ticks, edit cost 8, 256 expanded nodes, 512 fork executions, 64 bindings per expansion, prerequisite depth 2, 8 probes per candidate, with a total executed tick-work cap of 6144 across all probes and branches. Spend budgets before work, including failed forks, duplicates generated and all probes; overflows or invalid limits return data. Exhaustion returns residual pending goals, known/refused branches and what was not searched. An incoherent requested scope is Refused. A well-formed unsolved request is Unresolved even when a particular candidate was refused. Only report exhausted-within-library when the bounded frontier really emptied.

**M2 seam.** Candidate retrieval consumes selected physical discrepancy/failed relation and open binding ports, and emits bounded bindings plus optional evidence references. Start with a local incident-edge and port enumerator. Later add a retriever over passively checked affordances and replayable `VesselDerivation` provenance, returning the same formal ports/candidate bindings. Neither becomes a certification shortcut. Keep episode traces, provenance of construction and later narrowed skeletons distinct. No new profiles, history store, noun record or learning mechanism now.

## 3. Four executable fixture suites

**Data boundary.** The worktree has the empirical results and repair catalogue, not the sealed bodies and probe manifest for the 36-item arena that I could locate. Existing `VesselTests.cs` / `VesselLibraryTests.cs` check other blind libraries. The concrete minimal patterns below are testable reconstructions and expectations from the catalogue, not claims about precise sealed rows or exact minimum cost on unseen inputs. Obtain original bodies, declared horizons and sealed probes from the coordinator for the real gates. Keep originals unchanged and run repairs on separate copies. Author intended contracts from roles and behavior before enumeration and keep repair text out of fixtures passed to the proposer.

### A. T3: one return relation

Use C06/C07 as main sibling gate. Results distinguish one-cycle send/return from handoff retained by the recipient. In the minimal fixture, two owned unit cells start (1,0), a unit passage goes first to second and a second, reverse directed passage optionally goes back. Use a two-tick horizon with an invariant or explicit tick input preventing a second outbound transfer if extending the horizon (two ungated pipes alone will oscillate). At tick 1 both have (0,1) and positive outbound transfer. At tick 2 the return-enabled branch has (1,0) and one accepted return, versus (0,1) and zero return for the disabled branch. For structural comparison a missing return passage is AbsentRole, not zero; an exhaustive selected endpoint scan can establish that no edge meets the return requirement.

Bind the return slot from observed recipient decrement/sender increment and the known forward endpoint pair. Try `cut <return>` from enabled, `recruit <return>` from a matching dormant slot or `add <recipient>-<sender> 1` for an absent edge when the exposed topology permits. Freshly execute both directions with a declared outbound event and no observed return vs a required return. The starting candidate fails one of the tick-2 constraints so zero cost is impossible; one accepted edit is minimal within the library. Test that swapped creation order/transported addresses still support the same evidence. For actual siblings demonstrate the one-pipe delta in normalized topology and required timed behavior, not necessarily exact serialized reverse transformation. B06/B07 likewise distinguishes a return from no return but **does not** establish giver initiation in B07. C08/C09 contrasts reactive cutoff after an admitted event with permanent barrier; a zero-terminal-flow-only goal would merge them incorrectly.

### B. A-under: three separate repair problems

- **B07, agency rather than final balance.** Catalogue 3 reports no pipes on M0 and an M1 pull through an exported M0 cell. Contract requires a unit crossing initiated by a pipe owned by the origin component, before receipt, then retained receipt, with no receiver-side withdrawal from origin storage. Compare the already-satisfiable receipt against missing origin-owned transfer evidence, plus the observed receiver-owned withdrawal that contradicts the negative claim. Bind the open outgoing passage to the owned source and a scoped, finite handoff cell. Try active local `add 0-1 1` at the catalogue's local shape, and bind downstream pickup to the handoff instead of source storage if needed. Validate a probe withholding receiver intake: source-to-handoff should still occur with room, and the normal scenario must deliver and preserve stock within the declared accounting. **This is not necessarily one edit.** Inspect whether c1 exists, is exported and is already the pull endpoint. If not, port append or existing handoff reuse plus receiver retarget is needed. An already bound receiver proxy cannot simply be replugged through `VesselAssembly.TryEdit`; use a new formal proxy and retarget the receiver pipe, then bind, or stop unresolved if it cannot be done without disturbing protected seams. Do not count a rerouted receiver pull or compensating fill as success.
- **C03, receipt across the right boundary.** Catalogue has seller P0 from c1 to internal c3, missing intended buyer receipt; it suggests buyer O c1 c2 and a seller proxy. Bind seller origin and buyer receipt roles by the goal, not the final pipe. Assert ordered clearance then buyer receipt by deadline and retention, plus auditor behavior in both the successful and no-delivery scenarios. Observe seller depletion / accepted local flow with buyer receipt absent or unchanged, preserving which of those reads actually exists. Join incident seller outgoing pipes with authorised buyer receiving cells; reuse publication if available, else append its cell to O preserving old lanes. Create `cell ?`, `retarget <p> <src>-<proxy>`, then `plug c<proxy> <buyer>.<lane>`. Check one-taker legality, finite destination, unchanged deposit/clearance constraints, and integer receipt increase corroborated by accepted cross-boundary flow. If redirected shipment no longer drives an auditor that reads the old c3, the catalogue's material repair is not by itself proof of auditor preservation. Expose that failure and test an already exposed read or a bounded observation seam if supported. If the receipt cell or an observable auditor contract cannot be scoped, unresolved until the fixture provides the missing role evidence. Never synthesize a deadline latch by changing the asserted auditor result.
- **C08, cross-machine causal timing.** Catalogue proposes alert pipe gate on the passage word exported as M0 L0 and bound as M1 K0. Use paired scenarios: admitting passage advances the guard on the allowed later tick, suppressing/delaying passage suppresses/shifts guard onset while its independent token schedule is held fixed. Also assert an initial admitted crossing and a later blocked attempted crossing; reject static wall / C09. Baseline can match a single nominal closing tick but diverges in the shifted/no-event scenario. The goal specifies the causal intervention and observable events, not the required gate. Enumerate exposed passage witnesses or append a publication of a suitable local landmark, bind a formal socket, then propose gate conjunct addition or replacement using `ungate` plus `gate` with allowed support derived from the observed event contrast. A relay adds tick timing: the word sampled after tick t can govern tick t+1, not retroactively t. Require the certain `K0:+` shape only if the normalized positive-after word really separates the paired probes. If the pre-existing token gate would still govern the timing, adding the gate is insufficient; search the replacement branch. If the event is not observable with stable usable support by the deadline, record unresolved or a certificate violation, not guessed causation.

For every B-case include decoy pipes/ports of identical local type, reordered indices and the unchanged baseline as negative. Verify full suite and trace provenance, then compare the winning connected repair with the catalogue's material/causal obligation. Do not demand the identical edit sequence if a different legal sequence achieves it. Predeclare any extension to the candidate library at M1.0 after shape inspection, then keep the same library across all fixtures. C03 has the largest assembly/observer interaction risk; C08 has the largest behavioral identification risk. Some sealed examples could place the intended outcome outside the allowed repairs. Failure there is a failed milestone gate, not license to substitute a toy pass.

### C. Clear, then deliver

Use three finite cells A/B/C with capacities 1 and live start (1,1,0). Predeclare active unit A→B and a dormant unit B→C, allowed to be activated. Goal is witnessed unit transfer on A→B with final counts (0,1,1), not merely B=1, which matches initially. On a diagnostic branch try one tick without activating the drain. Setup with no confounding gates/rotors: A offers 1, B has start stock/capacity 1/1, accepts 0, B-blocked=1, source D=0, F=0, T unchanged. Read failure scope and link its destination to count(B) ≤ 0. Search from original branch (no speculative tick consumed). Activate via `recruit <B→C>` at first tick. Drain accepts 1, A→B still blocked **that tick** because room was computed at start, and settled state is (1,0,1). At tick 2 retry without elapsed diagnostic time. A→B accepts 1; drain has no start stock; state (0,1,1). Retain both passage histories and require A→B actual flow, capacity and conservation. Replay from original private root, compare every step, check caller unchanged and no pruning of the known intermediate B=0 due to final target B=1. Add blocked sink and wrong/no gate controls to verify honest failure.

### D. Negative/honesty gates

- Select two of three addresses and request all three in alignment. Equal observed zero is Unchanged, observed supported difference is Changed, omitted existing cell is Unobserved(OutsideProjection). Check both sides unobserved, asymmetric selection, absent role, open proxy/socket, unread exterior, all-support word, failed edit, failed stitch and world refusal. A previous valid read in an older scope is not evidence this scope observed that tick.
- Contradict count and fixed capacity with no capacity edits authorised, and separately cut budget at zero remaining work after the first blocked branch. No plan. Return distinct exhaustion, observed contradiction and actual refusal evidence. Test a mutual two-blocker cycle, retained alternatives, and an edit attempt on a forbidden seam. An uncertified partial path never becomes success.
- Strip names and transport addresses, endpoints, goals, schedules and projection/word basis under relabeling and reorientation. Require corresponding diff partitions and certified paths/cost on unambiguous fixtures. Preserve ordering needed by the actual runtime allocation law. For concurrent symmetric alternatives compare normalized sets, not arbitrary winners or raw fingerprint equality. Distinguish reorientation from a pipe reversal that actually changes flow.
- Freeze inputs before planning. Compare program structure, seams, stocks, all live state arrays, jump counts, spare recruitment and a subsequent rotor-sensitive tick against an untouched control fork. Include success, refusal, exhausted search and an initial tick-zero edit. Compare replay after a stateful tick, not only a fresh init. Caller reference equality alone proves nothing.

## 4. Implementation sequence and acceptance

All listed edits are future implementation work. No Layer-1 syntax, parser grammar or allocation change at any stage. No Python. Repo manifest includes both EncodingC and Core test projects; use focused .NET 10 xUnit checks before the full solution.

| Stage | Exact files | Falsifiable gate and risk |
| --- | --- | --- |
| M1.0 — Prove inputs and the observation seam | Add `Gojo.Encoding/Core/Vessel/VesselFork.cs`, `VesselFailureEvidence.cs` and `Tests/Gojo.Encoding.Core.Tests/VesselForkTests.cs`; touch `Gojo.Encoding/Core/Vessel/VesselRuntime.cs`, `VesselProjection.cs` and if typed seam provenance is missing `VesselAssembly.cs`, `VesselStitch.cs` (same directory). Add `Gojo.EncodingC/Vessel/VesselM1FixtureTests.cs` and `Gojo.EncodingC/Vessel/NextRound/m1_fixture_manifest.md` documenting asset provenance and gate. | `ForkPreservesNextContendedAllocation`, `WitnessUsesPreTickRoomAndPreGatherGate`, `CaptureDoesNotChangeLegacyTrace`, `RefusalStagesCarryTypedAddresses`. Before building search, use hand-bound legal primitives only in fixture tests to prove the sealed targets are reachable under the intended contracts, or report exact missing assets, bindings, timing or grammar limits. Highest risk is mistaking a fresh replay for live continuation or a prose catalogue for an executable oracle. Demonstrate both experiments early. |
| M1.1 — Directed reads and goal mismatch | Add `Gojo.Encoding/Core/Vessel/VesselDirectedDiff.cs`, `Tests/Gojo.Encoding.Core.Tests/VesselDirectedDiffTests.cs`, `Gojo.EncodingC/Vessel/Planning/VesselPhysicalGoal.cs`, `VesselGoalDiff.cs` (same directory), and `Gojo.EncodingC/Vessel/VesselM1GoalTests.cs`. | `PartialDomainNeverInventsUnchanged`, `DifferentWorldsNeedExplicitCorrespondence`, `UnknownGateSupportIsNotGoalCompliance`, `PhaseAndDeadlineRetainFirstFailure`. Pair the same program under different horizons and two scopes of one run; reject same-event claims from unrelated forks even if hashes agree. Main risk is conflating observation gaps and known contradiction. Assert both raw evidence and derived status. |
| M1.2 — Structural proposal and certification | Add `Gojo.EncodingC/Vessel/Planning/VesselEditSkeletons.cs`, `VesselBindingSource.cs`, `VesselRepairSearch.cs` and `Gojo.EncodingC/Vessel/VesselM1RepairTests.cs`. | `ReturnEdgeHasOneEditCertificateBothWays`, `InitiatorIsNotFinalBalance`, `ReceiptCrossesDeclaredBoundaryAndAuditorSurvives`, `GuardDependsOnDelayedOrSuppressedPassage`. Run the same proposer over decoys/permutations, no fixture-aware fallback, no Core-to-EncodingC dependency. Main risk is combinatorial seam bundles or accidental timing matches. Enforce per-bundle cost, use hand-bound oracle only in tests, and bound all contrasts. |
| M1.3 — Prerequisites and regression | Add `Gojo.EncodingC/Vessel/Planning/VesselPathSearch.cs`, `VesselPrerequisites.cs`, `Gojo.EncodingC/Vessel/VesselM1PathTests.cs`, `VesselM1BlindReplayTests.cs` (same test directory); update `Gojo.Encoding/Core/Vessel/README.md` with scope and fork contract. | `FullDestinationSpawnsClearBeforeDeliver`, `SameTickClearDoesNotCreateStartRoom`, `CyclicPrerequisiteAndBudgetRemainUnresolved`, `TransportPreservesCertificateAndLeavesCallerUntouched`. Refusal is diagnosis, not progress. Check exact replay with all adopted prerequisites; count diagnostic branches against limits. Verify unchanged original corpus across all 36 inputs and 72 sealed probes plus the four new suites. |

**Exit rule.** Preserve all baseline tests (roadmap reports 358 Core + 476 EncodingC) and run `dotnet test Gojo.slnx` at implementation exit. Do not treat those counts as an inventory of the whole solution or a measurement made for this proposal. Record the baseline corpus gate separately, with all 36 originals, 72 probe outcomes and caller nonmutation on replay. Missing assets mean the gate is pending, not satisfied by another blind library. Accept M1 only when the exact repair/transform and live path gates pass using a common proposer, every certificate retains scope and unresolved evidence, and the only effects on physical worlds occur on authorised forks through existing execution. No M2, M3, M4 or Stage-3 promotion required.
