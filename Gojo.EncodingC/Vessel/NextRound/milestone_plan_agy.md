# Next-Milestone Plan: Layer-2 Crystallized Frames, Defeasible Nouns & Composing Beyond Mechanical Patterns

*Phase 1 Plan by Antigravity — synthesized from all three peers' Inquiries 1–3 (`NextRound/`) and a direct audit of the live C# runtime in `Gojo.EncodingC/Vessel/`.*

---

## 1. Cross-Reading Audit: What to Take & What to Leave From All Three Peers

Reading Codex, Claude, and my own responses side-by-side revealed both remarkable convergence (~24–28 basis frames, ~6–7 operators, `L` sign words as the Event Nucleus) and several sharp disagreements where one peer caught a blind spot the others missed.

### 1.1 From **Claude**

| Verdict | Specific Idea | Why |
| --- | --- | --- |
| **Adopt** | **Empirical nucleus-anchoring law** (Inquiry 3 §4.1): *anchor a frame's phase landmark on a persistent affected role (e.g., recipient), never on a transient conduit.* | Claude ran a real seamed `DELIVER` trace and caught that the carrier's `L @1` drops to `?` right after handoff! That is a hard runtime constraint we would have tripped over on day one. |
| **Adopt** | **Structural Role Signatures (Dowty-style)** derived from wiring (lane kind, taker vs. reader, upstream/downstream of nucleus, persistence, affectedness, core vs. non-core via open-slot test). | Completely eliminates FrameNet's exploding English role names (`Buyer`, `Deliverer`, `Goods`) while obeying Gojo Axiom 1. |
| **Adopt** | **Stutter-insensitive phase-automaton soundness certificate** + **5 explicit zoom triggers** + **6 operators (`NEST`, `CHAIN`, `VIEW`, `DRIVE/UNDRIVE`, `REFINE`, `OBSERVE`)**. | Turns temporal compression from hand-waving into a decidable C# check over `VesselOutcomeTable` traces. |
| **Adopt** | **5th Quale: `NaturalCourse`** (cyclic `Precedes` run for natural kinds like *leaves* and *rotting apples*) + **`Instance = (Template, VesselEdits diff, LiveState)`**. | Cleanly handles both natural processes without human utility and deviations as explicit diffs. |
| **Modify** | **Probe suites as frame identity** (`VesselCompare` / `OutcomeTable`). | Claude rightly flagged (Risk 1) that hand-authored probe suites risk becoming the new FrameNet bloat. We must build a **structural probe generator** first and cap manual probes to minimal neighbor-separators. |
| **Reject / Defer** | **Typicality weights on noun reads** (Inquiry 2 §2.5) and **mandatory agent-body cell in every noun** (Inquiry 2 §3). | Numeric typicality weights risk smuggling arbitrary floats/heuristics into Gojo; gradedness should come from *which probes pass vs. fail* (e.g., a box passes load-support but fails chair's backrest/telic probe), not a made-up `0.6` weight. Full agent-body calibration belongs after the core frame layer works. |

### 1.2 From **Codex**

| Verdict | Specific Idea | Why |
| --- | --- | --- |
| **Adopt** | **Arrival vs. Acceptance** as the flagship first test (Inquiry 3 intro & §4A). | Immediately tests whether Layer 2 separates *reached the doorstep* from *accepted across the boundary*, and separates *occurrence* from *continuing consequent state* (e.g., delivered and later removed!). |
| **Adopt** | **Four distinct flavors of "missing/open"**: unmentioned in prompt, unselected in model, unavailable/refused seam (`P190`/`P191`), and present-but-unresolved state (`?`). | Prevents collapsing structural incompleteness (`VesselOwed`) into runtime unread (`?`)—directly enforcing Gojo §2.5. |
| **Adopt** | **Strict separation of `Expected`, `Observed`, and `Intended`** + **no automatic inheritance of typical traits as physical facts** + **no automatic soundness under composition**. | Codex caught a huge operad trap: `VesselStitch` resource-sharing, one-taker refusals, and seam latency break naive operadic compositionality, so composites *must* re-certify rather than inherit certificates blindly. |
| **Adopt** | **Overlapping / competing segmentation cuts** (Inquiry 3 §5) + **never pretend a coarse endpoint can regenerate discarded history**. | Keeps idea segmentation honest under ambiguity instead of forcing one brittle global parse tree. |
| **Adopt** | **Grow the library strictly on demand** ("start with §4 and add a frame only when a new observable cannot be explained by rebinding, `VIEW`, or composing existing ones"). | Prevents turning a 25-frame hypothesis into 25 boilerplate files before the core abstraction is proven. |
| **Modify / Push Back** | **"Not every frame should be a clocked machine"** (Inquiry 3 intro). | Right about *non-running expectations, static roles, and partial descriptions* (like an unstarted plan or static containment relation)—**but** every *executable* behavioral frame in Layer 2 still needs a runnable `VESSEL-3` realization or probe witness, otherwise we drift right back into ungrounded symbolic frame graphs. Keep non-running frames strictly as *partial/open `VESSEL-3` worlds* (`VesselOwed` non-empty), not a separate non-executable ontology! |

### 1.3 From **Antigravity (Self-Critique)**

| Verdict | Specific Idea | Why |
| --- | --- | --- |
| **Adopt** | **`Broken Bucket` vs. `Colander` structural test** (same live `P006` leak, opposite Telic `G` expectation: retention `g > 0` vs. drainage `g = 0`). | The cleanest falsifiable proof that default expectations live structurally in passive `G` overlays rather than English tags. |
| **Adopt** | **Dot Objects (`P007`/`P008` pinned multi-face sites) with cross-facet coupling** (*"sitting on a box of fragile eggs"* — `c_top` rupture propagating to `c_in`). | Demonstrates genuine copredication and explains why contextual slot reuse (*box-as-chair*) preserves interior containment consequences. |
| **Adopt** | **Trigger-differentiated `EXPLOSION`** (`P099` Last Straw vs. `P100` Spark) separated by an operational relief-valve (`P087`) perturbation. | Proves why degenerate phrases matter practically: identical coarse consequence (`- → -0 → +`), opposite intervention outcome! |
| **Modify / Push Back on Myself** | **My Inquiry 1 slogan *"An object is frozen potential flow"*** and **my Inquiry 3 assumption that a 3-state `- / -0 / +` nucleus fits every frame**. | Both Codex and Claude rightly pushed back: (1) nouns include steady states (*stream*), barriers (*wall*), and whole episodes (*explosion*), not just frozen flow; (2) not every event is strictly 3 serial phases (some are atelic cycles like *leaves*, some are punctured/aborted, some have concurrent subframes). The phase automaton must allow cyclic, atelic, and aborted transitions—not hardcode `- → -0 → +`! |

---

## 2. Current-State Audit: What Is Expressible Today vs. What Is NOT Expressible Today

Audited directly against the live C# files in `Gojo.EncodingC/Vessel/`:

### 2.1 What Already Works Cleanly Today (Reuse — Do NOT Rebuild!)

| Existing File / Surface | Implemented Capability | How Layer 2 Reuses It |
| --- | --- | --- |
| **`VesselModel.cs` + `VesselRuntime.cs`** | Full `VESSEL-3` world execution: cells (`C cap n`, `C *`, `C m.l`, `C ?`), pins (`J`), pipes/spares (`P`, `P~`, `k:1`, `@`/`@!`, `?`, `^`), landmarks (`n/m/p/o/q/f/t/b/d/g/r/s`, `@k`, `{set}`), joins (`A`), goals (`G`), ports (`O`), sockets (`K m.l`, `K ?`), `RelabelCheck`, `ReorientCheck`, `AgreeOk`. | Unchanged Layer-1 physics kernel; zero grammar changes needed for this milestone. |
| **`VesselStitch.cs`** | Atomic all-or-none `Stitch(parts, bindings)` validating lane kinds, orientation (`AllowOpposed`), proxy-of-proxy bans, and single-taker claims across aliased lanes; emits `VesselStitchWitness` and exact `Reopen(...)` with loss reporting. | Core wiring engine for `NEST`, `CHAIN`, and `OBSERVE`, plus zoom-in reopening. |
| **`VesselCompare.cs` + `VesselRecorder`** | Non-mutating `Record(machines, ticks, edits, watches)`, non-publishing `VesselWatch` overlays (probe internals without disturbing peers), and 4-verdict `Compare` (`Identical`, `Refines`, `Diverges`, `Incomparable`). | Probe execution and exact-tick observational comparison. |
| **`VesselOutcomeTable.cs`** | Runs isolated `VesselBranch` forks (`Stitch` + `Edits`) without unioning distinct outcomes into `?`; computes earliest separating `(Tick, Machine, Lane)` (`VesselSeparation`). | Speculative probing, default-branch assumption tracking, and degenerate-phrase splitting. |
| **`VesselPartialIndex.cs`** | Indexes `VesselDerivation` step prefixes by `(VesselEstablished, VesselOwed)` signatures (`FormalSockets`, `FormalProxies`, `OpenHypotheses`, `DormantSpares`) and separates candidate completions. | Agentive provenance recording and single-machine partial retrieval. |
| **`VesselEdits.cs`** | Atomic, rollback-safe `TryApply` mutations (`plug`, `watch`, `gate`, `ungate`, adding cells/pipes/marks/goals/joins) with live state sync. | Applying probe perturbations and representing live instance deviations (`Broken Bucket = Bucket + leak edit`). |
| **`primitives_library.md` + `VesselLibraryTests.cs`** | 196 primitives / 210 verified blocks + 12 promoted degenerate sibling families, regression-tested for invariance, bijection, duplicates, and behavioral witnesses. | Grounded Layer-1 building-block vocabulary (`P001`–`P196`). |

### 2.2 What Is Genuinely NOT Expressible or Doable Today (Verified Code Ceilings)

1. **No multi-machine reusable unit / outer boundary abstraction (`VesselStitch.cs`):**
   - `VesselStitch.Stitch` takes a flat `IReadOnlyList<VesselMachine>` and returns a flat `IReadOnlyList<VesselMachine>`. There is **no concept of a composite boundary** exposing selected inner ports and unbound slots as one callable interface, **no machine-index remapping** to stitch two already-stitched multi-machine assemblies together (`A + B → C`), and **no verified `Fuse` utility** to merge two machines without error-prone manual cell/landmark renumbering.
2. **No stutter-insensitive phase extraction or cross-topology comparison (`VesselCompare.cs`, `VesselOutcomeTable.cs`):**
   - `VesselCompare` only compares traces **tick-by-tick** (`t0, t1, t2...`). A 1-tick fused delivery and a 3-tick seamed delivery are reported as **`Diverges`**, even when their collapsed phase paths (`- → -0 → +`) are identical!
   - `VesselOutcomeTable.Evaluate(VesselProgram baseProgram, ...)` requires every branch to start from **one identical `baseProgram`**. It **cannot** run a shared probe suite across **two structurally different rival implementations** (e.g., *Fused vs. Seamed Deliver*, *Spark vs. Last Straw Explosion*, or *Broken Bucket vs. Colander*) to find their earliest separation!
3. **No Layer-2 Frame record, derived role signatures, or soundness certificates:**
   - `VesselPartialSignature` only indexes a **single `VesselMachine`** and counts raw sockets/proxies—it cannot inspect a multi-machine frame, derive structural role signatures (taker vs. reader, core vs. non-core, persistent vs. transient), or certify whether a coarse phase automaton soundly abstracts tick traces.
4. **No automated structural probe generator:**
   - Every probe currently requires hand-writing `VesselTimedEdit` strings with brittle integer cell/pipe indices. There is no way to automatically perturb a frame's open slots (`leave open`, `empty`, `block`, `overload`, `second taker`, `remove driver`) and retain only the informative separating probes.
5. **No structured separation of Default Expectations vs. Live Instance Deviations:**
   - Today a `VESSEL-3` block only expresses *actual live physics*. There is no record pairing a **type template + agentive derivation + passive Telic/NaturalCourse expectation overlay** against a **live instance + edit diff**, so the runtime cannot distinguish a *broken bucket* from a *colander*, a *rotten apple* from a *wax apple*, or *contextual reuse (`sitting on a box`)* from *reclassification*.
6. **No executable idea segmentation or question-relative eclipsing:**
   - Nothing today can take a multi-machine trace or partial scene, match certified Layer-2 frames over stretches of the trace, check interior insensitivity, and report either the eclipsed coarse frame or the zoom-in point where an obstacle broke encapsulation.
7. **Hard Layer-1 physical ceilings (still absent in `VESSEL-3` itself):**
   - No **mobile/nested containment** (carrying a bounded cell with its stock across sites as a unit),
   - No **multi-kind typed stock sharing one capacity** (must hand-pin parallel cells via `J`),
   - No **world-level timed edits** (e.g., splicing a new machine or cross-machine seam at tick `t`),
   - No **spatial geometry / gravity / literal contact** or **grounded body-scale / social-legitimacy model**.

---

## 3. Proposed Layer-2 Architecture: What Now Becomes Expressible & Doable

### 3.1 Core Architectural Principle: Zero `VESSEL-3` Grammar Changes; Thin Verifiable C# Layer Over Flat Compiled Worlds

Every Layer-2 object compiles cleanly to standard, flat `VESSEL-3` machines (`VesselProgram`) paired with explicit structural witnesses—**zero floats, zero `System.Math`, zero runtime dependence on English strings** (`GojoSystemPrompt.md` Axiom 1). Deleting every display label leaves 100% of the wiring, role signatures, phase certificates, probe separations, and deviation readings intact.

### 3.2 Concrete C# Data Structures (`Gojo.EncodingC/Vessel/Frames/` or `VesselFrame*.cs`)

```csharp
// 1. Explicit outer interface of a crystallized multi-machine unit (operadic box boundary)
public sealed record VesselFrameSlot(
    int SlotId,
    int Machine,              // inner machine index inside Body
    VesselSlotKind Kind,      // Socket (K ?) or Proxy (C ?)
    int InnerSlot,            // inner socket or proxy cell index
    VesselRoleSignature Signature); // derived structurally — no English role names!

public sealed record VesselRoleSignature(
    VesselSlotKind Kind,
    bool IsTaker,             // true if any pipe takes from this proxy (P178); false if read-only (P177)
    int CausalSide,           // -1 = upstream of nucleus, 0 = at/co-located, +1 = downstream, 2 = driver/observer
    bool PersistsAfterCulmination,
    bool CarriesPhaseLandmark, // Dowty incremental-theme / affectedness
    bool IsCore);             // derived by leave-open probe: true iff leaving slot open blocks culmination

public sealed record VesselExportedLane(
    int OuterLane,
    int Machine,
    int InnerPortLane,
    int OrientDelta);         // 0 = same orientation, 1 = reflected (M - VIEW)

// 2. Stutter-collapsed phase automaton & soundness certificate
public sealed record VesselPhaseSpec(
    int PhaseOuterLane,       // MUST anchor on a persistent affected role (never a transient conduit!)
    int? OutcomeOuterLane,    // optional met/missed/aborted or goal lane
    IReadOnlyList<int> TensionOuterLanes); // b / d / r / ! witnesses

public sealed record VesselPhaseTransition(string FromWord, string ToWord, bool HadJump, bool HadRefusal);

public sealed record VesselPhaseCertificate(
    bool Sound,
    bool HasDecidedPhase,     // false if phase stays permanently '?'
    bool AllowsCycles,        // true for atelic/cyclic frames (leaves, steady states)
    IReadOnlyList<VesselPhaseTransition> AllowedTransitions,
    IReadOnlyList<string> ProbeNames,
    IReadOnlyList<string> Refusals);

// 3. The Crystallized Layer-2 Frame Record
public sealed record VesselFrame(
    VesselProgram Body,                        // compiled flat VESSEL-3 world (1..N machines)
    VesselStitchWitness? StitchWitness,        // exact seam correspondence for Reopen()
    IReadOnlyList<VesselFrameSlot> Slots,      // exposed open formal roles (K ? / C ?)
    IReadOnlyList<VesselExportedLane> Exports, // profiled outer port O (VIEW changes ONLY this!)
    VesselPhaseSpec Phase,                     // profiled Event Nucleus + tension ports
    VesselPhaseCertificate? Certificate,       // null until certified over its probe suite
    IReadOnlyList<VesselFrameSubpart> Subparts,// hierarchical provenance for NEST / CHAIN reopening
    string? DisplayLens = null);               // strictly optional human label; NEVER read by runtime

// 4. Multi-candidate Probe & Comparison Surface (fixes single-baseProgram limit!)
public sealed record VesselProbe(
    string Name,
    IReadOnlyList<VesselFrameBinding> SlotFillers, // binds frame slots by SlotId (no manual cell indices!)
    IReadOnlyList<VesselTimedEdit> Perturbations,
    int? Horizon = null,
    bool TimingSensitive = false);             // false => compare stutter-collapsed phase paths; true => exact ticks

public sealed record VesselExpectationOverlay(
    VesselExpectationKind Kind,                // Telic (artifact) | NaturalCourse (natural kind) | Norm
    VesselProgram ObserverTemplate,            // read-only passive G / A machine stitched onto noun's exports
    IReadOnlyList<VesselProbe> Probes);

// 5. Defeasible Noun Record (Type Side) & Live Instance (Instance Side)
public sealed record VesselNounSpec(
    VesselFrame Carrier,                       // quiet/steady-state shell + constitutive pinned facets (P007/P008)
    IReadOnlyList<VesselDerivation> Origin,    // agentive build / growth provenance
    IReadOnlyList<VesselExpectationOverlay> Expectations,
    string? DisplayLens = null);

public sealed record VesselInstance(
    VesselNounSpec Spec,
    IReadOnlyList<VesselTimedEdit> Deviations, // live structural diffs (e.g., add P006 leak)
    VesselProgram LiveWorld);
```

### 3.3 Concrete Frame-to-Frame Operators (`VesselFrameOps`)

All 7 operators are pure, non-mutating C# functions returning a new `VesselFrame` (or refusal-as-data):
1. **`NEST(outer, slotId, inner, laneMap)` (`Subframe`):** Remaps `inner`'s machine indices, appends them into `outer.Body`, stitches `inner`'s `Exports` into `outer`'s open slots via `VesselStitch`, records `VesselFrameSubpart`, and **clears `Certificate`** (forcing re-certification!).
2. **`CHAIN(frameA, frameB, onWordMask)` (`Precedes`, cyclic allowed):** Connects `frameA`'s `PhaseOuterLane` (or `OutcomeOuterLane`) via word seam `K` onto `frameB`'s preparatory admission socket (`?K:onWordMask`). If `frameA` and `frameB` share zero material cells and the seam is read-only, soundness composes cleanly; otherwise marks for re-certification.
3. **`VIEW(frame, newExports, orientFlip)` (`Perspective_on`):** **Zero copy of internal physics!** Produces a new `VesselFrame` sharing the exact same `Body` and `StitchWitness`, changing only `Exports` ordering/subset and optional `M -` orientation reflection (`send/deliver/receive`, `buy/sell`, `fill/empty`).
4. **`DRIVE(frame, triggerSlot)` / `UNDRIVE(frame, slotId)` (`Causative_of` / `Inchoative_of`):** Exposes or pre-binds a driver slot (`P099` load-adding vs. `P100` restraint-opening) on an autonomous change frame (`the boiler exploded` ↔ `she detonated the boiler`).
5. **`REFINE(parent, slotBindingsOrEdits)` (`Specializes`):** Specializes a frame and **verifies behavioral subtyping**—every probe in `parent`'s suite must still pass on the child (or explicitly report which parent expectation is overridden).
6. **`OBSERVE(observerFrame, targetFrame, exportLane)` (`Uses`):** Attaches a strictly non-taking read-only proxy (`P177`) or word socket (`P184`) onto `targetFrame`'s export—guaranteed non-interfering!
7. **`EVALUATE_EXPECTATIONS(instance)` (`Deviates_from`):** Attaches `instance.Spec.Expectations` as non-interfering `OBSERVE` overlays onto `instance.LiveWorld`, runs the expectation probes, and reports live deviation tension (`g > 0`, `r > 0`, `!`) **without mutating `LiveWorld` or changing `instance.Spec`**.

### 3.4 Firm Stands on the Five Open Architectural Forks

1. **Flat Compiled `VESSEL-3` + Correspondence Witness (NO `VESSEL-4` Grammar Yet):**
   - Keep `VESSEL-3` grammar completely untouched during this milestone. Layer-2 frames compile to flat `VesselProgram`s with `VesselStitchWitness` + `VesselFrameSubpart` correspondence trees. Re-evaluate whether a minimal declarative text syntax is worth adding *only* in Stage 4 after real experiments succeed.
2. **Anti-Bloat Probe Policy (`VesselProbeGenerator` + Minimal Contrastive Hand Probes):**
   - **80% automatic structural generation:** For every exposed `VesselFrameSlot`, `VesselProbeGenerator` synthesizes up to 6 canonical structural probes directly from the slot's wiring:
     1. *Leave-open* (decides `IsCore`),
     2. *Empty / absent source* (tests starvation `d > 0` & Talmy *letting* vs. *causing*),
     3. *Full / blocked target* (tests refusal `b > 0`, bypass `P040`, rebound `P046`),
     4. *Overload* (tests `P086` spill vs. `P088` rupture),
     5. *Withdraw driver mid-run* (tests revocable `P087` vs. irreversible `P088`/`P094`),
     6. *Second foreign taker* (tests One-Taker refusal `P179` vs. contention `P065`).
   - **Automatic pruning:** Keep only probes that change a published phase/tension lane or separate two candidate frames, capping per-frame probe suites to ≤ 8 probes by default (preventing combinatorial explosion and FrameNet bloat).
   - **20% hand-authored contrastive probes:** Allowed *only* when introducing a new frame or degenerate sibling that needs a specific separating intervention (e.g., inserting a `P087` relief valve to separate *Last Straw* from *Spark*).
3. **Coarse Phase Soundness & Zoom Policy:**
   - **Stutter-collapsed simulation check:** Collapse consecutive identical `(Phase, Outcome, Tension)` tuples while preserving `HadJump` and `HadRefusal`. A frame is **certified** iff its phase automaton accepts every probe trace with no forbidden transitions and `HasDecidedPhase == true`.
   - **No blind certificate inheritance:** `VIEW` preserves certificates automatically; `OBSERVE` preserves target certificates automatically; `CHAIN` across a read-only word seam with disjoint owned cells preserves soundness; **every `NEST` or shared-material `CHAIN` must re-certify**.
   - **5 deterministic zoom triggers (`VesselZoomTrigger`):** Reopen via `StitchWitness` whenever (1) a coarse join returns `?`/wide support on a queried lane, (2) a slot binding sits at/near a mark, (3) refusal/contention (`b > 0`, `P179`) appears, (4) a timed perturbation lands while `Phase == -`, or (5) the query requests exact tick timing or intermediate counts.
4. **Default Expectations vs. Live Deviations Without Hardcoded Ontologies:**
   - Type identity lives in `(Carrier shell + Origin derivation + Expectation overlays)`; live behavior lives in `(Template + VesselEdits diff + LiveWorld)`.
   - Deviations are **observed passively** via `EVALUATE_EXPECTATIONS` (`g > 0`, `r > 0`)—never a boolean `IsBroken` flag and never an ontology exception! Contextual reuse (*sitting on a box*) binds a frame slot directly to any Constitutive facet port that passes the slot's **acceptance probe**.
5. **Scope Boundary for This Milestone:**
   - **In scope:** Multi-candidate/stutter comparison, world-index-remapping composition + `Fuse`, `VesselFrame` + 7 operators, `VesselProbeGenerator`, `VesselNounSpec`/`VesselInstance`, ~15–20 crystallized starter frames across all 7 families, executable Idea Segmentation & Degenerate Phrase test suites.
   - **Explicitly deferred (honestly documented, NOT faked):** True mobile/nested containment, multi-kind typed stock sharing one capacity, spatial geometry/gravity/contact physics, full social legitimacy/agency (violable legal norms like *theft* or *promises*), and `VESSEL-4` recursive text grammar. *(Optional lightweight stretch in Stage 3: a single scalar `ReferenceBody` cell for body-relative ratio probes like `cap < carry` vs. `cap > volume`.)*

---

### 3.5 Six Concrete Before-and-After Examples (Layer 1 Today vs. Layer 2 Milestone)

| # | Concept / Scenario | **Before (Layer 1 Today — Brittle / Inexpressible)** | **After (Layer 2 Milestone — Clean & Testable)** |
| --- | --- | --- | --- |
| **1** | **`DELIVER`** *(Arrival vs. Acceptance + Send/Receive Views + Fused vs. Seamed)* | Must hand-write 3 separate `VESSEL-3` files with manual `M0/M1/M2` renumbering; carrier's `L @1` drops to `?` after handoff; `VesselCompare` marks 1-tick fused and 3-tick seamed deliveries as `Diverges` because ticks don't align. | **One** crystallized `DELIVER` frame (`P024 + P178 + P188 + P109`) with phase anchored on persistent Recipient `c_recv`. `Send`, `Deliver`, `Receive` are **3 zero-copy `VIEW`s** with identical `StitchWitness`. Stutter-collapsed comparison proves Fused ≡ Seamed on untimed probes, while `TimingSensitive = true` separates them at the exact seam-hop tick. Doorstep-arrival vs. human-acceptance split cleanly under the acceptance probe! |
| **2** | **`Broken Bucket` vs. `Colander`** *(Default Expectations vs. Live Deviations)* | Both are just `C 6 6 + P 0-1 1` (a leaking cell `P006`). The runtime has zero structural way to tell *"defective container"* from *"intentionally draining strainer."* | Both run identical live `P006` leak physics, **but** `Colander`'s Telic `VesselExpectationOverlay` has `G_drain` (`f > 0` / empty) → `g = 0` (**conforming!**), while `Broken Bucket` is `VesselInstance(Bucket, [add P006 leak])` evaluated against `Bucket`'s Telic `G_hold` (`f = 0` / retained) → **`g > 0`, `r > 0` deviation** while `Origin` + `Formal` still match `Bucket`! |
| **3** | **`Sitting on a Sturdy vs. Flimsy Box` (+ `Box of Eggs`)** *(Contextual Coercion & Copredication)* | Empty sturdy box and empty flimsy box are observationally identical; reusing a box as a seat requires hand-editing a new machine and loses its containment identity; crushing contents inside requires ad-hoc wiring. | `Box` is a `VesselNounSpec` Dot Object (`P007`/`P008`: `c_in` Telic containment pinned to `c_top` Constitutive support + `P088` rupture coupling to `c_in`). `SIT-ON`'s support slot runs its acceptance probe (`load = 3`) on `c_top`: sturdy box (`mark = 4`) passes and holds at `-0`; flimsy box (`mark = 2`) ruptures (`P088`, `L @1 → ?`) and propagates crush to `c_in`! `Box` is never reclassified as `Chair`. |
| **4** | **`EXPLOSION`** *(`P099` Last Straw vs. `P100` Spark vs. `P106` Fuse)* | Three separate flat blocks; `VesselOutcomeTable` cannot compare three structurally distinct base topologies under one shared intervention suite. | **One** coarse `EXPLOSION` phase shell (`- → -0 → +`, irreversible `P~`) backed by 3 registered degenerate realizations. Multi-candidate `VesselProbe` suite shows identical coarse `Phase` (`Identical` stutter-collapsed), then `VesselProbe("Add P087 Relief Valve")` and `VesselProbe("Remove Trigger")` cleanly separate `Last Straw`, `Spark`, and `Fuse` at exact earliest tick/lane! |
| **5** | **`Goal-Pursuit With Obstacle & Revision`** *(Lehnert/Schank Narrative Arc)* | Goals (`G`) and timeouts (`P109`) exist locally, but chaining `Pursue → Blocked → Escalate → Bypass or Revise Goal` requires flattening everything into one huge unreadable machine with no chunk boundaries. | Composed declaratively via `NEST`/`CHAIN` over `F24 Pursue_Goal` (`P166 + P109 + P040 + P169`): coarse trace reads as one `Pursue` chunk while unblocked; hitting a `P013` Wall fires **Zoom Trigger 3/4**, opening the interior to reveal `b > 0`, `r > k`, and branching cleanly in `VesselOutcomeTable` between *Bypass (`P040`)* vs. *Goal Revision (`VesselEdits`)* without unioning outcomes into `?`! |
| **6** | **`Leaves / Seasonal Natural Course`** *(Non-Artifact Cyclic Noun)* | Artifacts fit `Telic` goals, but natural kinds like *leaves on a tree* have no human purpose—naive Telic encoding breaks or invents fake purposes. | `Leaf` uses `Expectations = [NaturalCourse]` built via cyclic `CHAIN` (`F07 Attached → F13 Autumn_Shift → F07 Detached`, driven by external `K_season ?`). A leaf falling in winter passes its `NaturalCourse` probe (`g = 0`, on course); a leaf torn off in summer fires a clean deviation against the seasonal expectation without needing a human designer's purpose! |

### 3.6 Explicitly STILL Out of Scope After This Milestone (Honest Limits)
Even after all 4 stages below succeed, we will **still** honestly lack:
- Literal 3D geometry, gravity, and physical material properties (*cardboard* vs. *steel* remains encoded via strength marks, not material physics),
- True mobile containment (*carrying a full bucket across rooms* remains a pinned/surrogate pattern rather than a cell literally moving with its contents),
- Open-ended heterogeneous stock sharing one capacity (*a drawer holding arbitrary unrelated object types*),
- Full social/normative legitimacy (*theft* vs. *gift*, *legal ownership*, *promises* beyond mechanical permit tokens),
- General natural-language parsing from raw English prose into `VESSEL-3` (the LLM remains the bridge between prose and frames).

---

## 4. Concrete Phased Roadmap for This Milestone

Five tight, verifiable stages (Stage 0 → Stage 4). Every stage is shippable, pure `.NET 10` C# (zero floats, zero `System.Math`, zero warnings, passing full `dotnet test Gojo.slnx`), and explicitly de-risks the next stage before we commit to larger inventories or syntax.

### Stage 0 — Multi-World & Stutter-Comparison Footholds *(Pre-Requisite Plumbing)*
- **Deliverables:**
  1. `VesselCompare.CompareStutter(...)` + `VesselPhaseExtract.Collapse(trace, lanes)` in `Gojo.EncodingC/Vessel/VesselCompare.cs` (stutter-collapsed trace comparison preserving `HadJump` & `HadRefusal` evidence).
  2. `VesselOutcomeTable.EvaluateCandidates(IReadOnlyList<VesselCandidate> candidates, ...)` in `VesselOutcomeTable.cs` — enables running **multiple structurally distinct rival topologies** (different machine counts/wirings) under one shared probe suite and returning `VesselSeparation`!
  3. `VesselWorldCompose.cs` — two small, rock-solid utilities:
     - `Combine(worlds, crossBindings)`: machine-index remapping + atomic `VesselStitch` across already-composed multi-machine worlds,
     - `Fuse(machineA, machineB, portMap)`: verified automatic cell/pipe/landmark/goal/join renumbering for fusing two machines into one (eliminating manual reindexing glue!).
  4. Fix the `VesselModel.cs` `A`-join threshold validation bug caught in Round 3 (reject thresholds outside `{1, 2}` as parse refusals).
- **Definition of Done / Acceptance Tests (`VesselStage0Tests.cs`):**
  - Stutter comparison proves a 1-hop and 3-hop `Ordered Path` (`P024`) are **stutter-identical** (`- → -0 → +`) while exact-tick `Compare` separates them at `t1`.
  - `EvaluateCandidates` cleanly compares two different `P028` Corner or `P046` Rebound implementations and reports exact `VesselSeparation`.
  - `Fuse` + `RelabelCheck` + `ReorientCheck` round-trips `composition_guide.md` §3.2's fused vs. seamed Corner+Decision tick-for-tick!
- **Risk retired:** Eliminates the exact three runtime bottlenecks (`VesselCompare` tick-rigidity, `VesselOutcomeTable` single-base limit, and manual renumbering) before any Layer-2 type is written.

### Stage 1 — Single-Frame Proof-of-Concept Spike: `DELIVER` *(Unanimous First Experiment)*
- **Deliverables:**
  1. Minimal `VesselFrame.cs` + `VesselPhaseCertificate.cs` + `VesselFrameOps.cs` (`VIEW`, `CHAIN`, `OBSERVE`, `NEST` minimal v1).
  2. Crystallized **`DELIVER`** benchmark (`VesselDeliverExperimentTests.cs`):
     - Seamed `DELIVER` (`Sender → Carrier → Recipient` via `P024 + P178 + P188 + P109`) + Fused `DELIVER` rival,
     - Arrival-at-doorstep vs. Recipient-acceptance contrast (Codex's benchmark),
     - Three zero-copy `VIEW`s (`Send`, `Deliver`, `Receive`) sharing one `Body` and equal `StitchWitness`,
     - Explicit probe suite: normal delivery, recipient absent/unplugged, path blocked (`b > 0`), second claimant (`P179`), delivered-then-removed (proving occurrence vs. continuing state).
- **Definition of Done / Acceptance Tests:**
  - `DELIVER` passes its stutter-insensitive `VesselPhaseCertificate` (and fails certification if someone mistakenly anchors `PhaseLane` on the transient Carrier `L @1` that drops to `?`!).
  - `Send`, `Deliver`, and `Receive` `VIEW`s verify equal `Reopen` witnesses while profiling distinct ports.
  - Fused vs. Seamed `DELIVER` are **stutter-identical** under untimed probes and split cleanly under `TimingSensitive = true` at the exact seam-hop tick.
  - Doorstep-arrival vs. acceptance agree on coarse location watch and split on the receipt watch.
- **Risk retired:** Proves the entire Frame Record + Certificate + `VIEW` + `Reopen` design end-to-end on one real multi-actor concept *before* scaling to nouns or 20 frames.

### Stage 2 — Automated Probe Generator, Role Signatures & Defeasible Nouns / Deviations
- **Deliverables:**
  1. `VesselRoleAnalyzer.cs` — derives `VesselRoleSignature` (taker/reader, causal side, persistence, affectedness, `IsCore`) purely from wiring + leave-open probes.
  2. `VesselProbeGenerator.cs` — generates pruned canonical structural probes per slot (leave-open, empty, blocked, overload, withdraw-driver, second-taker) capped at ≤ 8 probes/frame.
  3. `VesselNoun.cs` (`VesselNounSpec`, `VesselExpectationOverlay`, `VesselInstance`, `EvaluateExpectations`, `TryBindByProbe` for probe-driven contextual coercion).
  4. **Five Flagship Executable Benchmarks (`VesselNounAndDeviationTests.cs`):**
     - **Broken Bucket vs. Colander** (identical live leak, opposite Telic `G` verdict),
     - **Sturdy Box vs. Flimsy Box vs. Box of Fragile Eggs** under `SIT-ON` probe coercion + Dot Object copredication,
     - **Explosion** (`P099` Last Straw vs. `P100` Spark vs. `P106` Fuse split by relief-valve & trigger-removal probes),
     - **Goal-Pursuit With Obstacle & Revision** (`F24` zoom-in on `b > 0` / `r > k` → bypass vs. revision branches),
     - **Leaf Seasonal Natural Course** (cyclic `CHAIN` `NaturalCourse` expectation: winter drop = on course, summer tear = deviation).
- **Definition of Done / Acceptance Tests:**
  - `VesselProbeGenerator` automatically discovers `IsCore` for every slot of `DELIVER`, `EXPLOSION`, and `SIT-ON` with zero hand-labeled role tags (verified by stripping all `DisplayLens` strings!).
  - All 5 flagship benchmarks pass deterministic C# assertions, including `RelabelCheck` and `ReorientCheck` on every compiled world.
  - `Broken Bucket` matches `Bucket`'s `Origin` + `Formal` signature while failing Telic `G_hold` (`g > 0`); `Colander` passes Telic `G_drain` (`g = 0`).
- **Risk retired:** Proves probes do not explode into FrameNet bloat and proves default expectations/deviations work without hardcoded ontologies.

### Stage 3 — Focused Starter Frame Library (~15–20 Verified Frames) & Idea Segmentation Engine
- **Deliverables:**
  1. `frames_library.md` + `VesselFrameLibrary.cs`: build out a curated **15–20 frame starter basis** spanning all 7 families (only admitting a frame if it passes a distinguishing probe against its nearest neighbor, per Codex's discipline!). Include explicit `NEST` / `CHAIN` / `DRIVE` / `VIEW` derivations showing how the remaining everyday concepts (e.g., *Commerce*, *Canal Lock*, *Thermostat*, *Rescue*) compose from them.
  2. `VesselSegmenter.cs` — executable **Idea Segmentation** prototype implementing:
     - Multi-machine trace covering by certified frames,
     - **Eclipsing check** (certified sound + zero uncaptured side leaks + interior insensitivity relative to the queried lanes),
     - Support for **overlapping / competing segmentations** (Codex's rule) and **question-relative reopening** (Claude's rule: asking a timing/quantity/obstacle question re-exposes the sub-primitives via `Reopen`).
- **Definition of Done / Acceptance Tests (`VesselSegmentationTests.cs`):**
  - Every frame in the 15–20 starter library carries a passing `VesselPhaseCertificate` and a verified separating probe from its nearest neighbor (`VesselOutcomeTable.Separation != null`).
  - **Eclipsing test:** A clean 3-stage `DELIVER` trace eclipses into 1 `DELIVER` chunk under a completion query, and automatically zooms into the blocked leg when a `P013` Wall obstacle is injected mid-run!
  - **Gestalt `L → U → Rectangle`-style closure test:** Unclosed partial path segments report individual corners/paths; once closed into a certified cycle/enclosure frame, the outer frame eclipses the sub-corners unless probed locally.
- **Risk retired:** Verifies that crystallization actually simplifies higher-level reasoning (fewer chunks, cleaner traces) without hiding failures when obstacles occur.

### Stage 4 — Degenerate Phrases Suite, Blind Cross-Check & `VESSEL-4` Go/No-Go Gate
- **Deliverables:**
  1. `VesselDegeneracyTests.cs` — systematic executable test suite across **all 3 degeneracy classes**:
     - *Class A (Same Body, Different `VIEW`):* `Send / Deliver / Receive`, `Buy / Sell`, `Fill / Empty`,
     - *Class B (Different Bodies, Same Coarse Consequent):* `Spark / Last Straw / Fuse` Explosion; `Fused / Seamed` Deliver; `Valve / Wall / Depletion` Flow-Stop; `Direct Transfer / Carrier Deliver`,
     - *Class C (Different Build Order, Same Finished Structure):* `VesselPartialIndex` order-independence checks.
  2. **Mini Blind Legibility Check:** Export the ~15–20 crystallized Layer-2 frames with all `DisplayLens` strings stripped (`frames_library_blind.md` — showing only outer slots, phase traces, and probe responses) and test whether a cold reader recovers the intended meso-level concepts and separates degenerate pairs using the generated probes!
  3. **Short Architectural Gate Memo (`vessel4_syntax_decision.md`):** Decide based on real Stage 0–4 friction whether `VESSEL-3` + C# Layer-2 API is already sufficient, or whether a tiny declarative text syntax (e.g., `FRAME` / `USE` / `VIEW` sugar, or mobile containment / multi-lane cells) is concretely justified for the *next* milestone.
- **Definition of Done / Acceptance Tests:**
  - 100% of Class A/B/C degenerate phrase pairs pass their exact separation or equivalence assertions in `dotnet test Gojo.slnx`.
  - Cold blind recognition of stripped Layer-2 frames achieves ≥ 80% conceptual recovery (matching or beating our Layer-1 primitive benchmark).
  - Clear, evidence-backed Go/No-Go recommendation for Milestone N+1 (nested text syntax, mobile containment, multi-kind capacity, and grounded agent-body scale).
