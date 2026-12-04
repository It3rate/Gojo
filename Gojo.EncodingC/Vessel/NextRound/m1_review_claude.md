# Milestone 1 Phase 2 — Cross-Review & Vote (Claude)

Inputs reviewed: `m1_plan_codex.md`, `m1_plan_claude.md` (my own), `m1_plan_agy.md`, re-checked against the
worktree source at `2b053548` (`VesselRuntime.cs`, `VesselProjection.cs`, `VesselAssembly.cs`, `VesselPhase.cs`).

**Headline:** I vote for the **Claude** plan as the base, but with substantial corrections taken from Codex.
Codex is the most semantically careful of the three, and on four specific points it is right where my plan
was wrong or loose. Antigravity has the most concrete fixture mechanics, but its goal predicates and its
seam-rewire mode smuggle answers or weaken guarantees.

---

## 1. Plan-by-Plan Critique

### Codex

**Sharpest strengths**
- **The best runtime-semantics audit.** It notes that `VesselProject.Record` always calls `Init`, that cloning
  machines does not carry rotors, and that `B = D = F = 0` is *not* proof that a gate opened. It also notes
  that `WorldRevisionOf` is a program-text FNV: it is not a state digest, it is not collision-proof, and it
  is not relabel-invariant, so it must not be the sole visited-state key. All four claims are true in code.
  My plan used the revision hash as the visited set, which is a real flaw.
- **Per-side gap evidence.** It uses `DiffDisposition {Changed, Unchanged, Unobserved}`, and each side keeps
  its own `GapEvidence` list. This is cleaner than my 8-way enum. Mine collapses asymmetric cases (left
  `Open`, right `Refused`) into a single status and loses which side failed.
- **Empty and all-support words are unresolved.** This matches Core's existing convention:
  `VesselPhase.Status` returns `Unknown` when `x.Value == 0`. **My plan contradicted Core here** by treating
  mask 0 as a read value, and I withdraw that.
- **Honest search accounting.** Budgets are charged *before* work, failed forks and probes count, there is a
  total tick-work cap, and a result found after truncation is reported as "minimality unproved". Cost is
  counted per primitive edit, with no hiding inside bundles.
- **Fixture discipline.** It inserts decoy pipes and ports of identical local type. It proves the hand-bound
  repairs reachable *before* building search. For C03 it checks that the auditor survives the redirect
  (a redirected shipment may stop driving an auditor that read the old `c3`), which neither other plan
  caught.

**Weaknesses and risks**
- **`VesselFork` mid-run live continuation is scope creep for M1.** None of the four targets needs it.
  Every target world is reproducible from (program, timed edits), and `Init` is deterministic, so a fresh
  replay with `@t` edits reaches exactly the same rotor states. Building it would touch `VesselRuntime.cs`
  and `VesselProjection.cs`, and possibly `VesselAssembly.cs` and `VesselStitch.cs`. That puts the hardened
  kernel at risk for no M1 gain.
- **Light on concrete planner types.** The planner contracts (`FailureDiff`, `Prerequisite`,
  `SearchLimits`) are thin, and the binder is described only in prose. The walkthroughs give expectations
  rather than traces you could execute row by row. It is the hardest of the three to hand straight to an
  implementer.
- **`Transfer(PipeRole, …)` names a pipe role.** In B07 the decisive pipe does not exist yet. Codex handles
  this with an "open formal role", but that is more machinery than a cell-anchored flow term needs.
- **Placing goals in EncodingC is right for M1 (I now agree).** But Codex then leaves "certify a supplied
  fork" split oddly between Core's `VesselFork` and planning code.

**Adopt:** per-side gaps, mask-0 rule, search accounting and truncation flag, decoys, hand-bound oracle gate,
C03 auditor survival, and the edit-prefix visited key. **Leave:** `VesselFork`, edits to existing Core files,
and the per-capture opaque run identity (an M4 concern).

### Claude (self-critique)

**Sharpest strengths**
- **The most buildable document.** It has complete type sketches on both sides of the boundary, an explicit
  rule for what Core may contain ("returns evidence for one candidate, never enumerates"), and a
  testable reflection gate.
- **`VesselFlowTerm` (origin and agency of accepted flow, anchored on a cell).** It is the only formulation
  that states B07's defect ("whose pipe drained the giver's stock") without naming the repair. A second,
  independent formulation is the inert-receiver counterfactual (`InertMachines`). The test requires the two
  to agree. It also blocks the C03 cheat where the buyer pays itself, via `CounterpartOwners`.
- **Explicit `Live` / `Repair` regimes and a Fiat prohibition.** The classification is per grammar verb.
- **Grammar-forced bundles.** Missing preconditions are computed from public fields, never from refusal
  text. These bundles cross the "zero-gradient plateaus" Antigravity worries about, without answer-shaped
  macros.
- **The sensitivity set.** It is a cross-case Tier-S diff over published words, and it supplies C08's gate
  candidates from what the world shows rather than what the author knows.
- **Minimal-class reporting**, plus the R1–R4 anti-smuggling rules (including that each template must be
  already-reached on one control and unsatisfiable on another).
- **A Target C trace you can check by hand**, including the relapse to cut-the-drain step.

**Weaknesses (conceded)**
1. **Mask 0 treated as a value** contradicts `VesselPhase.Status`. Codex is right.
2. **The 8-way `VesselDeltaStatus` is muddled.** It mixes disposition (changed or not) with gap reason (why
   it is unknown). Codex's disposition plus per-side gap shape is strictly better.
3. **The visited set keyed on `WorldRevisionOf`** is collision-prone and not relabel-invariant. Use the
   canonical edit prefix and binding key instead (Codex).
4. **Instrument landmarks are over-engineered for M1.** They mutate the program text (so the revision
   changes), and they need their own passivity proof per goal. Integer `CountIn(min,max)` / room clauses
   read off projected counts give the same gap direction more cheaply. Counting and comparing is explicitly
   allowed at this level (canonical prompt §9.6). The ODV-gap elegance is not worth the extra moving part now.
5. **`VesselGoal` and `VesselCertify` in Core is premature.** The goal shape is exactly what M1 is still
   discovering. Certification is already "the runtime certifies", because it only calls `Record`, `Evaluate`
   and `Check`. Put the goal types in EncodingC and promote them after M1.
6. **I never said which tick a live action is placed on.** My trace silently used `@1`. Antigravity's rule
   (only witnessed event ticks) fills that gap.
7. **The separate pressure stepping loop** risks drift from `Record`. The settlement law itself is shared
   (`world.Tick()`). Only the edit-application and sampling scaffolding is duplicated, but a parity gate is
   mandatory.

### Antigravity

**Sharpest strengths**
- **The richest pressure taxonomy.** `GateClosed`, `StepZeroOrAmbiguous`, `SpareInactive`,
  `UnboundFormalSocket` and `JoinContradiction` are real, distinct reasons for zero movement that my enum
  under-covered. `StepZeroOrAmbiguous` matters: a `use` word that is multi-bit gives `Step == 0`, and
  neither of the other plans covered that case.
- **The C08 one-tick relay latency trap.** `Gather` runs at the end of the tick, so a gated alert reacts one
  tick later. Antigravity spells out the consequence for fixture windows and for a second intruder slipping
  through. This must be in the fixture.
- **Target C variants.** *C-Build* (no spare, so the clearing pipe must be added) and a finite clearing cell
  (`c2` cap 1). In the second, the drained cell fills up, which structurally prevents the relapse.
  Combined with *C-Exterior* (the relapse, followed by a timed cut), this is a cleaner trio than mine.
- **Live action ticks limited to witnessed event ticks** (`0`, first failure, first failure − 1, first
  conformance). This is a simple, deterministic bound on timed branching.
- **De-risking for loop drift:** an `internal` shared step-callback in `VesselProject.Record`. The fallback
  is reasonable if parity fails.

**Weaknesses and risks**
- **`VesselStructuralPredicateKind.CellNotDirectlyProxiedBy` smuggles B07's answer.** It literally encodes
  "the taker must not proxy the giver's stock cell". `MachineHasActiveFlow(M0)` is cheatable: any internal
  pipe in M0 that shuffles stock satisfies it. An enum of named predicates is also the "operation enum as
  meaning" anti-pattern (canonical prompt §9.1).
- **The `LeafRewire` apply mode** bypasses `VesselAssemble.TryEdit`'s seam guards exactly when a repair is
  hard. This weakens the M1 certificate. A TryEdit-safe additive repair (new proxy plus retarget) exists
  for B07, so the escape hatch is unnecessary.
- **Macro `M3 InsertActiveHandoffMacro` is the B07 repair packaged as a skeleton.** It is not a
  domain-independent wiring idiom. M1 (route) and M2 (gate on a peer word) are acceptable as grammar
  bundles, but M3 is not.
- **`Unobserved` as an enumerated assembly-universe list.** This conflates "not selected" with an
  inventory. It is ill-defined for cross-world sibling diffs, where the two universes do not correspond.
  It also contradicts canonical prompt §7.1: a selection makes no claim about what it omits.
- **`VesselPlanScore` produces one winner** and sums heterogeneous deficits into `TotalDeficit`. That is a
  hidden ranking scalar. Equivalent repairs (the two C08 variants) must remain a class.
- **`CrossProbeDiffs` is populated automatically inside the Core goal verifier.** That puts proposer
  evidence-gathering in the certifier. It belongs in the binder.
- **Some audit claims are overstated.** For example, "`TryEdit` refuses `watch c0 c1`": an append-only
  `watch` keeps lane 0 and is accepted, as Antigravity's own C03 section concedes.

**Adopt:** the pressure-kind additions, C08 latency handling, the Target C variant trio, the witnessed-tick
rule, and the shared-loop hook as a *conditional* fallback. **Leave:** `LeafRewire`, M3, the structural
predicate enum, the universe list, single-winner scoring and `ToDerivationSteps`.

---

## 2. Resolving the Six Forks

### Fork 1: Placement and existing-file policy

**Vote:** Core gets only `VesselDiff.cs` and `VesselPressure.cs`, which are the reads that need `internal`
world access or that M4 will consume. Goals, certifier, skeletons, binder and planner go in
`Gojo.EncodingC/Vessel/Plan/`. **All 16 existing Core files stay untouched.**

The certifier in EncodingC may call only Core APIs, and it must not enumerate candidates. The goal shape is
still exploratory, so it should not enter Core before it has proven itself. Antigravity's `internal`
tick-callback is admitted **only** if the M1.0 parity gate fails. Codex's runtime hooks are deferred.

### Fork 2: Mid-run `VesselFork` vs. fresh replay

**Vote:** use fresh-clone replay via `VesselProject.Record` with `@0`/`@t` timed edits, and defer
`VesselFork`.

Replay is exact for every M1 target, because Init is deterministic and the timed edits are applied before
the tick. Certificates must state their contract plainly ("replay from initial program plus edits"), and
must never claim live continuation (Codex's labeling rule is adopted). Live continuation becomes necessary
only when a consumer holds a world whose state cannot be derived from program plus edits. That is an
M2–M4 trigger, not an M1 one.

### Fork 3: Goal representation

**Vote:** goals are **cases**, each of the form `{Probe edits, InertMachines, Clauses}`. The clauses are:
- `CountIn(lane, window, min, max)`, also used for destination room, from Codex;
- `WordIn(lane, window, mask)`;
- `Phase(VesselPhaseContract)` and `Expect(VesselExpectationContract)`, both existing types;
- `VesselFlowTerm(cell, direction, CounterpartOwners, PipeOwners, window, minAccepted)`, from Claude, with
  Codex's accepted-amount bounds added.

Instrument landmarks are dropped. So are Antigravity's predicate enum and its `CellRoom`-only special case,
because `CountIn` with `max = cap − width` covers room.

The flow term is the one structure that closes both known cheats. Buyer paying itself fails
`CounterpartOwners=[seller]`, and pull masquerading as push fails `PipeOwners=[giver]`, and neither term
names the repair. `InertMachines` gives an independent behavioral cross-check.

### Fork 4: The honest diff shape

**Vote:** use Codex's shape, minus the M4 extras:
- `Disposition {Changed, Unchanged, Unobserved}`, plus an optional `Refinement {Narrowed, Widened}` flag on
  word lanes;
- per side, a `VesselReadGap?` from {`AbsentRole`, `OpenSlot`, `Unknown`, `Refused`, `RanWithWorldRefusal`,
  `OutOfHorizon`};
- `Covers(lane) → Selected | NotSelected` (Claude) for anything outside the projection, with no
  enumerated universe;
- the scope records the projection, plus both sides' `(WorldRevision, Revision, Tick)`;
- unread cells and AllMask or empty words give `Unknown`, so two `?` values read `Unobserved`, never
  `Unchanged`.

This is the minimal shape that keeps the four unknowns distinct *per side*. M4 needs only to retain one
side's sample and decide when a seam refreshes it.

### Fork 5: Skeletons, regimes, B07, class reporting, room split

**Vote, point by point:**
- **(a)** Keep the explicit `Live` / `Repair` regimes, and never allow Fiat edits as actions. All three
  plans agree on the Fiat ban.
- **(b)** Use small primitives plus grammar-forced bundles with computed `Missing` preconditions.
  Antigravity's M1 (route) and M2 (peer-word gate) are acceptable *as bundles*, because they are the same
  as my S9+S6 and S10+S7. M3 is cut. Cost is counted **per primitive edit** (Codex), and step counts are
  reported too.
- **(c)** B07 must be TryEdit-safe and additive (new proxy plus `retarget`, 5 edits). `LeafRewire` is
  rejected. If a sealed text makes additive repair impossible, the result is `Unresolved` and that is a
  finding.
- **(d)** Report the full minimal class, with a cap and a truncation flag ("minimality unproved").
- **(e)** Yes, split `BlockedByRoom` (room 0) from `RoomContested` (room > 0). Also adopt Antigravity's
  `GateClosed`, `StepZeroOrAmbiguous`, `SpareInactive` and `UnboundFormalSocket`.

### Fork 6: Sealed fixtures

**Vote:**
1. M1.0 first requests the sealed `bench_key_*` and packet bodies (texts, horizons, probes) for B06, B07,
   C03, C06–C09 from the coordinator.
2. Each block goes into `m1_fixture_manifest.md` marked `verbatim (sha256)` or `reconstruction`.
3. Every block must pass `VerifyMarkdown(check: true)`.
4. Each reconstruction gets a blind second-model check that it still reads as its catalogued misreading.
5. Hand-bound oracle repairs must certify **before** any search code exists.
6. A gate that depends on missing verbatim assets reports **pending**. It is never passed using a
   reconstruction. Originals are never edited: repairs run on copies only.

---

## 3. Official Vote

**Recommended base plan: Claude.**

It is the only plan with a complete, typed design on both sides of the Axiom-1 boundary. It has a
falsifiable rule for what Core may hold, and the cheat-closing `VesselFlowTerm` plus the inert
cross-check. It has the only sensitivity-set mechanism that derives C08's trigger without authored
knowledge, and an executable row-by-row Target C trace. Its errors are local and fixable, and the
cherry-picks below fix them. Codex's errors are structural (kernel edits for an unneeded live fork).
Antigravity's errors are about honesty (smuggling predicates, `LeafRewire`, a single winner).

**Cherry-picks to fold in (max 6):**
1. **From Codex:** the diff shape (disposition plus per-side `VesselReadGap`) and the rule that mask 0 and
   AllMask read `Unknown`. These replace my 8-way enum.
2. **From Codex:** `CountIn(min,max)` / `WordIn` integer clauses in place of instrument landmarks, and
   accepted-amount bounds on `VesselFlowTerm`.
3. **From Codex:** search accounting (charge before work, count failed forks and probes, total tick-work
   cap), the truncation flag "minimality unproved", per-edit cost, and a visited key of canonical edit
   prefix plus binding key (not `WorldRevisionOf` alone).
4. **From Codex:** decoy pipes and ports in every Target-B fixture; hand-bound oracle repairs certified in
   M1.1 before any search; and C03 auditor-survival clauses in both the delivery and no-delivery cases.
5. **From Antigravity:** the extra pressure kinds (`GateClosed`, `StepZeroOrAmbiguous`, `SpareInactive`,
   `UnboundFormalSocket`), plus the C08 one-tick relay latency built into fixture windows and the
   second-intruder check.
6. **From Antigravity:** the Target C trio (*C-Spare*, *C-Build*, *C-Exterior* relapse with timed cut, and a
   finite-sink no-relapse control), plus live-action ticks restricted to witnessed event ticks.

**Cut or defer (max 5):**
1. Codex's `VesselFork` live continuation and every edit to existing Core files (`VesselRuntime.cs`,
   `VesselProjection.cs`, `VesselAssembly.cs`, `VesselStitch.cs`). Defer to the first consumer that holds
   a non-replayable world.
2. Antigravity's `LeafRewire` mode, macro M3 `InsertActiveHandoffMacro`, and the
   `VesselStructuralPredicateKind` enum (`CellNotDirectlyProxiedBy`, `MachineHasActiveFlow`).
3. Antigravity's enumerated-universe `Unobserved` list, and auto-populated `CrossProbeDiffs` inside the
   goal verifier. The sensitivity scan moves to the binder.
4. My instrument landmarks with their passivity proofs, my 8-way status enum, and my placement of
   `VesselGoal`/`VesselCertify` in Core. They move to `Plan/` until promoted.
5. Single-winner `VesselPlanScore` / `TotalDeficit`, `ToDerivationSteps`, and per-capture opaque run
   identities. These are M2/M4 concerns.

---

## 4. Final Execution Order

Every stage ends with: `dotnet test Gojo.slnx` with **zero regressions** in the existing suites (the count
is re-read from the run; the roadmap baseline is 358 Core + 476 EncodingC), the 36-item blind replay
(36/36, 72/72, zero mutation), a grep gate showing no `double`/`float`/`decimal`/`Math.` in new files,
and a hash check that the 16 existing Core files are byte-identical to `2b053548`.

### M1.0: Fixture provenance, honest diff and pressure (Core reads)

- **Add:** `Gojo.EncodingC/Vessel/NextRound/m1_fixture_manifest.md` (+ `m1_fixtures.md`),
  `Gojo.Encoding/Core/Vessel/VesselDiff.cs`, `Gojo.Encoding/Core/Vessel/VesselPressure.cs`,
  `Tests/Gojo.Encoding.Core.Tests/VesselDiffTests.cs`.
- **Gates:**
  - every fixture block passes `VerifyMarkdown(check: true)` and carries a verbatim or reconstruction label;
  - `PartialProjectionNeverInventsUnchanged` (`NotSelected`; `? vs ?` → `Unobserved`; mask 0 → `Unknown`;
    asymmetric per-side gaps kept);
  - `PressureParity`: per tick, `B`/`D` sums equal `State.B`/`State.D`, `F`/`T` equal
    `Record.PassageSamples`, and the skip count equals `World.Refused` at resolve;
  - `WitnessUsesPreTickRoomAndGate`;
  - Target C diagnostic row gives exactly `BlockedByRoom{t1, B=1, Room 0}`;
  - diff statuses are invariant under relabel and reorient.
- **Fail rule:** if parity fails, add Antigravity's `internal` shared tick hook. That is the only permitted
  edit to an existing file.

### M1.1: Goals and the single-path certifier, proven on oracles (EncodingC)

- **Add:** `Gojo.EncodingC/Vessel/Plan/VesselGoal.cs` (cases, `CountIn`, `WordIn`, `Phase`, `Expect`,
  `VesselFlowTerm`, `InertMachines`, `VesselGoalDiff`), `Gojo.EncodingC/Vessel/Plan/VesselCertify.cs`,
  `Gojo.EncodingC/Vessel/VesselM1GoalTests.cs`.
- **Gates:**
  - hand-bound oracle paths certify `Reached` for Target A both ways, C03, C08 and B07 (additive, 5 edits),
    and Target C;
  - known cheats are `NotReached`: buyer paying itself (C03), push into the exterior (B07), alert cut
    entirely (C08);
  - agency formulation equals inert formulation on every B07 variant;
  - a contested taker gives `Unresolved`, never `Reached`;
  - `CallerUntouched` holds for success, refusal and timed-edit runs;
  - a reflection test shows the certifier never returns more than one path.

### M1.2: Live-regime proposer (EncodingC)

- **Add:** `Gojo.EncodingC/Vessel/Plan/VesselSkeletons.cs`, `Gojo.EncodingC/Vessel/Plan/VesselBinder.cs`,
  `Gojo.EncodingC/Vessel/Plan/VesselPlanner.cs`, `Gojo.EncodingC/Vessel/VesselM1PlanTests.cs`.
- **Gates:**
  - Target C trio, node by node:
    - C-Spare: `recruit`;
    - C-Build: `add`, repair regime only, and `Unresolved(NoLegalAction)` in the live regime;
    - C-Exterior: recruit, relapse, then timed `cut`, with both cut ticks in the class;
    - finite sink: no relapse;
  - gate-chain (3-hop) and contested-taker (`OutsideActorScope`) variants;
  - mutual-blocker cycle, zero-budget exhaustion and impossible goal all return `Unresolved` with residual
    evidence;
  - forks used ≤ a test ceiling below the budget;
  - a shuffled `IVesselBindingSource` gives the same class.

### M1.3: Repair regime, Targets A and B, invariance, regression

- **Add:** `Gojo.EncodingC/Vessel/Plan/VesselGoalTemplates.cs`, `Gojo.EncodingC/Vessel/VesselM1RepairTests.cs`,
  `Gojo.EncodingC/Vessel/NextRound/m1_findings.md`, and a README note in
  `Gojo.Encoding/Core/Vessel/README.md` for the two new Core reads only.
- **Gates:**
  - **L→G:** the class contains the 1-edit `cut`.
  - **G→L:** 1 edit on the minimal pair; on the natural pair, ≥ 4 edits or `Unresolved` (the asymmetry is
    recorded).
  - **Target A equivalence:** `EvaluateCandidates` equivalence, plus a read-only `VesselProbeGen` audit that
    finds no split within its budget.
  - **C03:** the class contains export + proxy + retarget, and the auditor survives.
  - **C08:** the class contains ungate + socket + gate. The class membership is logged, and the latency
    window is respected.
  - **B07:** the class contains the additive 5-edit repair, with no `LeafRewire`.
  - **Templates:** each template is `AlreadyReached` on its control and `Unresolved` on its impossible
    control. Decoys are never bound.
  - **Invariance:** relabel, reorient and lens-stripping invariance hold on all suites.
  - **Pending assets:** any gate that depends on missing verbatim assets is reported as **pending**.
