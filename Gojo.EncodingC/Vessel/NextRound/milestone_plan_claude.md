# Next-Milestone Plan: Layer-2 Frames over VESSEL-3

**Author:** Claude. This is the Phase 1 planning synthesis.

**What I read:**
- `NextRound/milestone_plan_prompt.md`.
- All nine peer reports from Inquiries 1–3 (Codex, Claude, Antigravity).
- `NextRound/README.md`.
- The canonical `Gojo/docs/GojoSystemPrompt.md`, especially:
  - Axioms 1 and 12;
  - §4.1, §4.6, §4.7;
  - §5.3, §5.4;
  - §7.3, §8.3;
  - §9.1, §9.3, §9.6;
  - §11–§13.
- The current runtime in `Gojo.EncodingC/Vessel/`:
  - `VesselModel.cs`, `VesselRuntime.cs`, `VesselEdits.cs`;
  - `VesselCompare.cs`, `VesselStitch.cs`;
  - `VesselOutcomeTable.cs`, `VesselPartialIndex.cs`.

**How claims are labelled.** Every claim about present behaviour is checked against code. Status labels follow the canonical prompt §1:
- **implemented**: in code and covered by tests;
- **proposed**: part of this plan;
- **exploratory**: open.

**Specimens.** The VESSEL specimens quoted here were run through `VesselVerifier.VerifyMarkdown(…, check: true)` during this round. All of them passed, including the renumbering and reorientation invariance checks.

---

## 0. The plan in one page

**Goal.** Build Layer 2 as a *discipline over VESSEL-3 structure*, not as a new symbolic layer on top of it.

The canonical prompt rules out the most obvious design: a C# `Frame` record with fields for roles, defaults, probes and lenses.
- Axiom 1 says a record "may describe or project meaning; it cannot be the only place meaning exists".
- §9.1 lists "wrapper objects whose fields are the only connection between participants" and "metadata bags and hidden side tables" as forbidden canonical meaning.

My own Inquiry-3 proposal had exactly that shape. This plan corrects it. Every Layer-2 notion must be one of two things:
1. **VESSEL structure:** machines, cells, pipes, landmarks, goals, sockets, proxies and ports, stitched together with a witness.
2. **A reconstructible read over that structure:** recordings, projections, certificates and signatures, computed and never authoritative.

The milestone delivers five capabilities, in this order:

| # | Capability | Status today | What it unlocks |
|---|---|---|---|
| 1 | **Assemblies:** compose composites with composites (flat compile + nested witness) | missing: `Stitch` uses absolute machine indices, has no offset or concat, and a composite has no outer face | NEST / CHAIN without manual renumbering |
| 2 | **Role-lane projection and phase reads:** compare realizations with different interiors, read the nucleus, certify it | missing: `VesselCompare` returns *Incomparable* whenever machine count or port arity differ | VIEW, degeneracy across interiors, temporal compression |
| 3 | **Expectation machines:** defaults and deviations as ordinary VESSEL observers with goals | **already expressible** (verified below); there is no library or convention yet | broken bucket versus colander, leaves, sitting on a box |
| 4 | **Generated probe suites:** perturbations derived from structure, kept only if they move a selected lane | missing: probes are hand-written `VesselTimedEdit` lists | non-bloated frame identity, separation |
| 5 | **Segmentation and degeneracy experiments** over a small certified frame library | missing | the user's two next explorations |

**Firm decisions (defended in §3.2):**
- **No VESSEL-4 nesting syntax this milestone.** Frames compile to flat VESSEL-3 plus a nested correspondence witness.
- **Probes are generated** from a fixed perturbation vocabulary, filtered by relevance. They are evidence, never meaning.
- **Phase soundness is checked, not assumed.** Certificates are contextual ("not split within budget"), and every composite is re-certified.
- **Defaults are expectation machines.** A deviation is an expectation and an observation that disagree (§9.3), and both are kept.
- **In scope:** body-relative comparison (atom marks), and the reader/taker field distinction.
- **Deferred:** mobile containment, typed stock, geometry and gravity, legitimacy of possession and obligation, and unit identity.

---

## 1. Cross-reading audit: what to take and what to leave from the three peers

### 1.1 What all three agree on (adopted, with one correction)

| Shared conclusion | Verdict |
|---|---|
| A small basis of about 25 frames plus 6–7 operators, not FrameNet's ~1,200 frames | **Adopt the size discipline. Reject the numbered inventory as canonical.** An `F01…F24` list is an enum taxonomy, which §9.1 forbids as meaning. The basis is a *library of verified specimens*: membership is earned by a certificate, not by an ID. This milestone certifies **8 frames**, not 25 (§4, Stage 4). |
| The phase nucleus is read as a sign word on a landmark, anchored on a role that persists | **Adopt.** Claude's seamed `DELIVER` trace showed the carrier's `L @1` dropping to `?` after the handoff, while the recipient's `L n1 0` reached `+`. |
| `Perspective_on` means one body with different faces | **Adopt, but change the mechanism** (see §1.4). |
| Crystallization means stitch, then encapsulate, then certify, then reuse | **Adopt, but split the two acts** that Axiom 12 keeps apart (see the Codex section). |
| The first experiment should be `DELIVER` with arrival versus acceptance | **Adopt.** It becomes the Stage 2 acceptance test. |

### 1.2 Codex

**Adopt:**
- **Arrival versus acceptance** is the sharpest test anyone proposed. One token entering a destination supports both "it got there" and "it was delivered" only under a contract that treats that location as acceptance.
  - Codex's probe is concrete: a parcel waits at final staging with acceptance withheld, then accepted. The two runs should be *identical at a location watch* and *different at the receipt watch*.
  - That becomes a required test (Stage 2, test D3).
- **Four kinds of unknown must not share one flag.** A role can be:
  - *unmentioned*;
  - *unselected* (no slot);
  - *unavailable* (a refused binding);
  - *unresolved* (a `?` word or unread count).

  The runtime already separates three of these: a formal slot, a `VesselStitchRefusal`, and `?` or `Unread`. Layer 2 must keep them apart, never merge them.
- **Strong crystallization is reserved for a stable promise** (Axiom 12). Packaging a delivery network as a black box is *not* crystallization. This plan therefore separates:
  - **assembly**: composition with a retained correspondence, which is what this milestone builds;
  - **crystallization**: a standalone unit that forgets its construction and owns a tick promise, which is deferred until assemblies are readable.
- **Flattening a word seam changes timing.** A word gathered at the end of tick *t* is usable at *t+1*. A material proxy settles in the same tick. Nested and flat builds must be tested for both *required* equality and *required* inequality (Stage 1, tests A2 and A3).
- **A conventional sequence is not an observed one.** A script may suggest a bill; it does not prove payment.
  - In this plan, scripted expectations are *expectation machines*. They never assert that events happened.
- **The goal arc is a frame that uses other frames, not universal glue.** Leaves and ruptures are not goal pursuits. Adopted.
- **Segmentation should allow overlapping reads and competing cuts.** Adopted: Stage 4 produces *sets of covers*, not one parse.
- **Inquiry 2: a quiet trace is ambiguous.** It may mean equilibrium, a missing input, a blockage, or no route. Adopted as negative tests: the projection must not collapse a formal-slot `?` with a settled `0`.
- **Inquiry 1: grouping does not establish control.** Adopted. An assembly's boundary is *derived* from actual seams and publications, never declared.

**Modify:**
- Codex says *"frames you can use without running"*: standing descriptions that need not run.
  - I agree this is real (conditional reasoning from a contract).
  - For this milestone, **every frame must have at least one runnable realization**. A certificate has to be grounded in recorded runs before reasoning from it without ticks is legitimate.
  - Pure standing descriptions are deferred.

**Reject:** nothing substantive. Codex's report is the most cautious of the three, and its warnings are kept. The cost is that it proposes few concrete mechanisms. This plan has to provide them.

### 1.3 Antigravity

**Adopt:**
- **Broken bucket versus colander** is the best single example in the corpus.
  - Both have the same leak in the live body.
  - The colander's expectation *wants* the drainage.
  - The bucket's expectation *wants* retention.

  I verified that this is expressible **today** with no new code, using ordinary expectation machines (P177 reader plus P156 conformance goal):

  ```vessel
  V 3
  T 5
  M
  C 4 4
  C *
  P 0-1 1
  O c0
  M
  C 0.0
  L n0 3
  G L0 +
  O G0 L0
  ```

  | Variant | Goal `G0` and ledger | Reading |
  |---|---|---|
  | Broken bucket (above) | `G0` reads `+` from t1, and the unmet run `r0` grows 1, 2, 3, 4, 5 | a persistent deviation; the instance stays a bucket |
  | Intact bucket (same, no leak pipe) | `G0` holds at `{-0,+0}` with `g0 = 0` | met |
  | Colander (same leaky body; the expectation is `L n0 0` / `G L0 0`) | starts unmet (`g0 = 4`, word `-`) and is **met from t4** (`g0 = 0`, word `-0`) | the drainage *is* the expected course |

  M0's trace is **identical** in the broken bucket and the colander. The bodies are degenerate, and only the expectations separate them.

  This also shows a subtlety. The colander's expectation is about a *course*, not an instant: it is unmet at t0. Expectations of a course need a deadline or eventual-satisfaction read (P109 Timeout / P171 Meta-Goal), not a bare instantaneous `G`. That goes into the Stage 3 design.
- **Expectations as passive goals that never crash.** Adopted. This is §9.3 ("an error is an expectation and an observation that disagree; keep both") expressed in VESSEL.
- **The relief valve as the probe that separates spark from last straw.** Adopted as a target for the probe generator: it must find this probe, or an equivalent one, without being told.
- **A confirmation word returned to the sender** (an acceptance variant of Deliver). Adopted as one of the two `DELIVER` contracts.
- **Inquiry 2: the mirror-image toy-apple trap.** An affordance-only system cannot tell apple from pear, or steel box from cardboard box at rest. Adopted as a scope statement: VESSEL is the *causal spine*, and perceptual and origin evidence sits beside it.
- **Inquiry 2: ratio ladders and capability cliffs.** Partly adopted, as body-relative atom marks (§3.2, decision 5).

**Modify:**
- **Phase-word table.** Antigravity fixes `-0` = culmination and `+0` = reversal. That is **wrong for VESSEL-3 semantics**: `-0` and `+0` both mean "inside the mark's band"; they differ only in the edge the read came in by (`format_spec` §4.1).
  - In the verified explosion, the fuse read `+0` at its *forward* culmination (it reached 0 from above).
  - Phase must be read through the whole sign algebra on a declared landmark: "at" = `{-0,+0}`. It must never be read off a fixed glyph.
- **The "Compression Soundness Contract"** says: private interior + constant sockets ⇒ an episode jump is sound.
  - This is useful as a *necessary* condition and as a zoom trigger.
  - It is not *sufficient*: internal races and P039 deadlock exist even with private interiors.
  - So it is kept as a cheap pre-check, and certification still runs.
- **Dot objects via `J`.** Kept, with a caution. A pin shares a *site*. The coupling between two facets ("sitting crushes the eggs") is extra structure that must be authored and tested. It is not "for free".

**Reject:**
- Overclaims such as "zero special-case rules", "copredication works for free" and "almost every everyday event … is one of these 24". None is backed by a specimen, and the plan must not inherit them as acceptance criteria.
- Frame IDs as canonical names (see §1.1).

### 1.4 Claude (my own Inquiries 1–3)

**Keep:**
- The nucleus anchored on a persisting, affected role. This is verified.
- Coercion by probe (*sitting on a box*), and the verified sturdy versus flimsy pair.
- Role signatures *derived* from structure (lane kind, taker versus reader, causal position, persistence).
- Core slot = leaving it open prevents culmination.
- The operator set NEST / CHAIN / VIEW / DRIVE / REFINE / OBSERVE.
- Degeneracy of explosion causes (fuse, spark, last straw).
- Zoom triggers.

**Correct:**
1. **The `Frame = ⟨Body, Slots, Phase, Probes, Defaults, Certificate, Lenses⟩` record.** Under Axiom 1 and §9.1, Defaults and Lenses cannot be record fields.
   - Defaults become **expectation machines**: real structure.
   - Lenses stay entirely outside, like `VesselBranch.Assumption` and `VesselDerivation.Target`, which the runtime never reads.
   - Probes and certificates are *reads and evidence*, reconstructible from structure plus a generation rule.
   - What remains as structure is the assembly itself.
2. **"Crystallization = stitch + profile + abstract + certify + register."** This conflated assembly with Axiom-12 crystallization. It is renamed *assembly with certificate*. True crystallization (a standalone unit that forgets its construction, §7.3) is deferred until assemblies have been readable for a while.
3. **"VIEW = equal `Reopen` witnesses."** Too weak and partly wrong.
   - VIEW should *not* edit the body's `O` lines. Editing them changes the machine text and the timing of peers that read those lanes.
   - **VIEW is a set of non-publishing `VesselWatch` overlays over one unchanged body.** That surface is already implemented and does not disturb peers.
4. **28 basis frames.** That is too many to certify in one milestone. Eight first.

---

## 2. Current-state audit: what is expressible today and what is not

### 2.1 What works cleanly and should be reused, not rebuilt

| Surface | What it gives Layer 2 | Status |
|---|---|---|
| VESSEL-3 grammar and `VesselRuntime` | runnable machines; certain and possible gates; `^` recruitment; landmarks `n/m/b/d/f/t/@k/{…}`; goals with `g/r/s` ledgers; joins `A`; formal sockets `K ?` and proxies `C ?`; renumbering and reorientation invariance checks | implemented (210 blocks verified) |
| `VesselStitch.Stitch` | atomic all-or-none binding of sockets and proxies; lane-kind checks; the **one-taker law across existing and new bindings** (`CheckTakers`); `VesselStitchWitness` with prior endpoints, publications and orientations | implemented |
| `VesselStitch.Reopen` | lifts witnessed seams back to formal slots; **reports drift and live-state loss as data** instead of repairing | implemented |
| `VesselEdits.TryApply` | validated T+1 edits, refused as data. Vocabulary: `cut, recruit, reverse, reorient, width, cost, gate, ungate, use, retarget, add, spare, cell, cap, fill, pin, landmark, mark, res, agree, goal, want, invert, negate, watch, socket, plug` | implemented |
| `VesselRecorder` / `VesselWatch` | port traces `[tick][machine][lane]`; **non-publishing overlays** that replace a machine's recorded lanes without touching its port | implemented |
| `VesselCompare` | four verdicts (Identical / Refines / Diverges / Incomparable), contextual wording ("this probe and horizon only") | implemented |
| `VesselOutcomeTable` | branches = bindings + timed edits on isolated copies, each with its assumption; refusals kept as rows; **earliest separation** (tick, machine, lane, groups); never unions outcomes | implemented |
| `VesselPartialIndex` | recorded derivation prefixes; order-free (established, owed) signature; exact or signature match; `Separate` completes candidates into an outcome table | implemented |
| Library | P177 reader, P156/P157 conformance, P109 timeout, P171 meta-goal, P184/P188 sockets, P178/P179 seams, P024 path read, P088/P099/P100/P106 rupture family, P192/P193 degeneracy seeds | implemented specimens |

### 2.2 What is not expressible or doable today

Each bottleneck is checked against code.

| # | Bottleneck | Evidence in code | Consequence |
|---|---|---|---|
| B1 | **No composition of composites.** `Stitch(parts, bindings)` addresses machines by absolute index in one flat list. Bound proxies and sockets already inside a part (`VesselEndpoint(Peer, Lane)`) are also absolute. There is no concat or offset-remap helper. | `VesselStitch.cs` (binding and endpoint use raw `Peer`); no remap in `VesselRuntime`/`VesselText` | Nesting a stitched `DELIVER` inside a larger scene means hand renumbering. This is the "manual renumbering" friction from Inquiry 1, now blocking NEST. |
| B2 | **A composite has no face.** The result of `Stitch` is a list of machines, each with its own `O`. Nothing says which lanes are "the frame's" surface. Proxy-of-proxy export is refused ("only an owned cell can be exported"), so a material slot cannot be forwarded through an outer boundary. | `VesselStitch.Check` | A host cannot bind "the frame's recipient slot" without knowing the frame's internal machine index. Slots of a frame and pending internal slots are indistinguishable. |
| B3 | **No comparison across different interiors.** `VesselCompare` returns *Incomparable* when sample count, machine count, port arity or lane kind differ. `Separate` walks every lane of every machine in index order. | `VesselCompare.Compare(VesselRecording, VesselRecording)`; `VesselOutcomeTable.Separate` | Fused (1 machine) versus seamed (3 machines) `DELIVER`, or spark versus last straw with different cell counts, **cannot be compared at all**. Degeneracy across realizations is untestable. |
| B4 | **No phase read.** No de-stuttering, no transition extraction, no restriction of separation to chosen lanes, no record of jumps per lane. (The runtime counts "marks passed between samples" only in its printed trace.) | absent | The Event Nucleus exists only by reading traces by eye. Temporal compression is not computable. |
| B5 | **Probes are hand-written.** There is no generator over the edit vocabulary. | absent | Every frame identity, every separation and every coercion test depends on an author's choice of probe. This is the FrameNet-bloat risk moved into tests. |
| B6 | **Partial index is single-machine.** `VesselDerivation` builds *one* `VesselMachine`, and the signature is counts only. | `VesselPartialIndex.Add` | No retrieval of multi-machine frames from an incomplete scene. Owed roles across seams are invisible. |
| B7 | **No unit identity.** Stock is counts. | model | "Which parcel was accepted" cannot be read with two or more indistinguishable parcels. Tests must use single-unit payloads or separate lanes. |
| B8 | **Expectations exist only by hand.** There is no convention for attaching an expectation machine to a body, and no course-level ("eventually") reading. | shown in §1.3 | Defaults versus deviations works, but nothing makes it repeatable or comparable. |
| B9 | **The physics stand-ins are crude.** No gravity, height, contact or geometry. A container cannot move with its contents (no mobile containment). Stock is untyped. | grammar | SUPPORT is faked as "load cell + strength mark". Carry and tip cannot be literal. |
| B10 | **Non-physical fields.** Possession and obligation have no legitimacy structure. Goals belong to machines, not to agents with bodies. | grammar | ATRANS, theft, promise and debt are only half grounded. |

B1–B6 are **milestone work**. B7 is worked around by test design. B8 is a convention plus one read. B9 and B10 are **explicitly deferred** (§3.4).

---

## 3. Proposed Layer-2 architecture

### 3.1 Representation

**Principle.** The *assembly* (flat VESSEL-3 machines plus a nested correspondence witness) is the only authoritative structure. Everything else is a read that can be recomputed from it. A test enforces this (the **name-stripping test**, §4, Stage 1):
- replace every lens string (branch names, assumptions, derivation targets) with a random token;
- every Layer-2 result must be byte-identical apart from those tokens.

**Proposed C# types.** These are new files in `Gojo.EncodingC/Vessel/`, which remains the experiment home. Promotion to `Gojo.Encoding/Core` follows the AGENTS promotion rule *after* the milestone. There are no floats, no `System.Math`, and nothing that throws on input.

```csharp
// ---- Stage 1: assemblies (structure + correspondence) ----
public sealed record VesselPartRange(int Start, int Count);           // where a sub-assembly's machines sit in the flat list
public sealed record VesselAssemblyWitness(                            // nested correspondence, no names
    IReadOnlyList<VesselPartRange> Parts,                              // one per placed sub-assembly, in placement order
    IReadOnlyList<VesselAssemblyWitness?> Inner,                       // each part's own witness (null for a primitive)
    VesselStitchWitness? Seams);                                       // the seams made at this level
public sealed record VesselAssembly(IReadOnlyList<VesselMachine> Machines, VesselAssemblyWitness Witness);

public static class VesselAssemble
{
    // Concatenate sub-assemblies, remapping every bound endpoint's Peer by its part offset (pure relabel).
    public static VesselAssembly Place(params VesselAssembly[] parts);
    // Place + VesselStitch.Stitch with bindings addressed as (part, machine-in-part, slot) -> (part, machine-in-part, lane).
    public static VesselAssemblyResult Nest(IReadOnlyList<VesselAssembly> parts, IReadOnlyList<VesselPartBinding> bindings);
    // Inverse: reopen one level (delegates to VesselStitch.Reopen), return parts + losses as data.
    public static VesselAssemblyReopen Reopen(VesselAssembly a);
    // Derived, never stored: the remaining formal slots (= the assembly's open roles) and all published lanes (= its face).
    public static IReadOnlyList<VesselSlotRef> OpenSlots(VesselAssembly a);
    public static IReadOnlyList<VesselLaneRef> Face(VesselAssembly a);
}

// ---- Stage 2: projection, phase, certificate (reads) ----
public readonly record struct VesselLaneRef(int Machine, VesselRef Ref);          // one observable lane of an assembly
public sealed record VesselProjection(IReadOnlyList<VesselLaneRef> Lanes);       // an ordered role-lane selection
public static class VesselProject
{
    // Record via VesselWatch overlays so the body's ports are untouched; output [tick][lane].
    public static VesselRoleTrace Record(VesselAssembly a, VesselProjection p, int ticks, IReadOnlyList<VesselTimedEdit>? edits = null);
    // Compare two assemblies through projections of equal arity and lane kinds (fixes B3).
    public static VesselComparison Compare(VesselRoleTrace left, VesselRoleTrace right, bool timing);
}
public sealed record VesselPhaseStep(IReadOnlyList<string> Words, int FirstTick, int Jumps); // a de-stuttered row
public sealed record VesselPhaseRun(IReadOnlyList<VesselPhaseStep> Steps);                   // timing kept, but separable
public sealed record VesselPhaseCertificate(                                                   // contextual evidence
    VesselProjection Lanes,
    IReadOnlyList<(VesselPhaseStep From, VesselPhaseStep To)> Transitions,
    IReadOnlyList<string> BranchesSeen,
    int Horizon,
    string Scope);                                                     // e.g. "17 probes, horizon 12: not split within budget"
public static class VesselPhase
{
    public static VesselPhaseRun Read(VesselRoleTrace t);
    public static VesselPhaseCertificate Certify(VesselAssembly a, VesselProjection p, IReadOnlyList<VesselBranch> probes, int ticks);
    public static VesselConformance Check(VesselPhaseCertificate c, VesselPhaseRun r);   // conforms | first violating step
}

// ---- Stage 3: probes, roles, refinement (reads) ----
public static class VesselProbeGen
{
    // Deterministic perturbations from structure; keep only those whose projected phase run differs from baseline.
    public static VesselProbeSuite Generate(VesselAssembly a, VesselProjection relevance, VesselProbeBudget budget);
}
public sealed record VesselRoleSignature(                              // derived from structure + baseline run
    VesselSlotKind Kind, bool Taker, int CausalSide, bool Persists, bool Affected, bool Core);
public static class VesselRefine
{
    // REFINE / behavioural subtyping: the child, through a role map, must conform to every parent certificate transition seen.
    public static VesselConformance Check(VesselPhaseCertificate parent, VesselAssembly child, VesselProjection childLanes, IReadOnlyList<VesselBranch> probes);
}
```

**Specimen text format: zero grammar change.** Assemblies are written in markdown as several fenced `vessel` blocks, plus one fenced `assembly` block with lines of the form:
- `place <block-name>`
- `bind <part>.<machine> K<j>|C<i> <part>.<machine>.<lane>`

A ~100-line reader turns this into `VesselAssemble.Nest`. VESSEL-3 itself does not change. The `assembly` lines are a *build recipe*, the same status as `VesselDerivation.Steps`.

**How each Layer-2 notion is represented.** Each row says whether it is structure or a read.

| Notion | Representation | Kind |
|---|---|---|
| **Crystallized frame** (this milestone: *certified assembly*) | `VesselAssembly` + its `VesselPhaseCertificate` over a generated probe suite | structure + read |
| **Role signature** | `VesselRoleSignature`, computed per open slot from pipes touching the slot (taker versus reader), pipe order (causal side), and baseline run (persists / affected / core) | read |
| **Phase nucleus** | an ordinary VESSEL landmark (`L @k`, `L n…`, `L t…`, or `G`) on the *affected persisting role*, selected by a projection | structure, selected by a read |
| **Certificate** | `VesselPhaseCertificate`: transitions seen over a probe suite, with scope | read (evidence) |
| **Default expectation / noun** | an **expectation machine**: P177 non-taking proxies or P184 sockets onto the body, plus landmarks and goals (P156/P157), and for courses, P109/P171 deadlines; attached by OBSERVE | structure |
| **Deviation (`Deviates_from`)** | expectation goal unmet (`g > 0`, `r` growing, or deadline crossed), read at the expectation's face | structure + read |
| **NEST** | `VesselAssemble.Nest`: operadic substitution realized flat | structure |
| **CHAIN** | a word seam: B's preparatory gate `?K j:+` plugged into A's phase lane (P184); latency of one tick is part of the contract | structure |
| **VIEW** | a `VesselProjection` recorded through `VesselWatch` overlays over the unchanged body; orientation views use `M -` only when the *body* is mirrored | read |
| **DRIVE / UNDRIVE** | bind or leave formal a driver slot (P099 load, P100 restraint-opening, P106 countdown, or a P184 word) | structure |
| **REFINE** | a child assembly (slot pre-bound, mark tightened, sub-part specialized) that passes `VesselRefine.Check` against the parent certificate | structure + check |
| **OBSERVE** | a P177 proxy or P184 socket seam with no pipe touching the proxy; the stitch's taker check proves it takes nothing | structure |

### 3.2 Key architectural decisions

#### Decision 1. Flat compiled VESSEL-3 plus a nested witness. No VESSEL-4 syntax this milestone.

*Why flat:*
- Every existing guarantee runs on flat worlds today: `RelabelCheck`, `ReorientCheck`, one-taker, `Reopen` drift, outcome tables.
- A nested syntax would need a new scheduler semantics for "inner settles before outer?". That is exactly the seam-versus-fused timing question we do not yet understand.
- §4.7 says local structures settle independently and connect only through ports. In VESSEL-3 every `M` is such a local structure, and stitch seams are its ports. Flat compilation therefore *already is* the right semantics. Nesting is a property of the *witness* (which machines came from which sub-assembly), not of execution.

*What would change my mind:* Stage 1 test A4 shows that the witness tree cannot be kept consistent under `VesselEdits` applied to a composite. For example, an `add` that changes a machine's lane count would shift publications. If keeping it consistent needs more than "refuse edits that change a seamed publication", nesting may have to become first-class.

*Corollary:* a frame's "outer port" is **derived** (`Face`) and **selected** (`VesselProjection`), never declared. That avoids a second, unverified surface.

#### Decision 2. Probe suites are generated from structure, filtered by relevance, and capped by a budget.

`VesselProbeGen.Generate` enumerates a **fixed vocabulary** of structure-derived perturbations:

| Target | Perturbations |
|---|---|
| each **open material slot** | bind to a fixture source of 0, 1 and *k* units (*k* = the slot cell's capacity, and capacity + 1 to probe overload); bind to a fixture sink |
| each **open word slot** | plug to fixture words `+`, `-` and `0`, and a delayed `+` (plugged at t = 2) |
| each **owned pipe** | `cut` at t = 0 and at mid-horizon (obstacle); `width 1` |
| each **read mark** | `mark ±1` (marginal fit) |
| each **dormant spare** | `recruit` at t = 0 |

*Relevance filter.* Keep a probe only if its projected phase run differs from the baseline, or from an already-kept probe. Collapse duplicates.

*Budget.* At most `4·slots + 2·pipes + marks + spares` candidates (a linear bound). The kept set is reported with its size. Nothing is enumerated combinatorially: no pairs of perturbations in this milestone.

*Fixtures.* These are four tiny verified machines, listed in the specimen library and not created in code:
- a source of *k*;
- a sink of capacity *k*;
- a constant word (`L {+}` published);
- a delayed word.

*Status of probes.* Probes are **evidence about** structure (§5.1 "every important read has a witness"). They are not the frame's meaning. Hand-written probes are allowed only for *named contrasts the user cares about* (for example arrival versus acceptance). They are tagged as such and counted separately, so bloat stays visible.

*Falsifiable claim:* for the three degenerate families in Stage 4, the generator finds a separating probe in each pair *without* hand-written probes. If it fails, we learn which perturbation kind is missing. That is a finding, not a reason to hand-patch.

#### Decision 3. Phase soundness is checked, never assumed. Composites are re-certified. Zoom is a read with five triggers.

- `VesselPhase.Certify` runs the probe suite as an outcome table. It projects each run onto the phase lanes, de-stutters it, and collects observed transitions.
- The certificate's scope sentence uses `VesselCompare`'s own wording: "not split within budget", never "always".
- **No compositional soundness theorem is claimed.** NEST and CHAIN produce a new assembly that is **re-certified**.
- `VesselPhase.Check` reports the *first violating step* when a composite's run leaves the union of its parts' certificates. That is the measurable answer to "does compression lie under composition?" (risk R2).

**Temporal compression in this milestone** means three things:
1. reading before / at / after from phase lanes, instead of counting ticks;
2. CHAIN gating on phase words;
3. **answering order questions from certificates alone.** "Can B's consequent hold while A is still preparatory?" is a lookup in the composite's certificate transitions, without a run.

Ticks still run underneath to *produce* certificates. A tick-free coarse simulator is deferred, and the plan says so plainly.

**Zoom triggers.** These are computed reads that return the lanes needing a fine run:
1. a phase word in the certificate is undecided (`?` or a wide support) on a lane the question projects;
2. **marginal fit**: a `mark ±1` probe flips the phase run;
3. **contention**: the stitch is refused by the one-taker check, or a P065/P068 structure lies inside the assembly;
4. **mid-episode perturbation**: a timed edit lands while the phase is preparatory;
5. the question projects a count, `t`, or timing.

**Zoom** = `VesselAssemble.Reopen` to the smallest sub-assembly covering the trigger's lanes, then record it with watches. Losses are reported, never repaired. Codex's warning holds: discarded history is **not** regenerated from a coarse endpoint. A zoom *replays* from retained compatible state, or says it cannot.

#### Decision 4. Defaults are expectation machines; "what it is" and "what it does" are separate reads. No ontology.

- A **noun specimen** consists of:
  - a **body** assembly, with its recorded derivation (the agentive quale);
  - **one or more expectation machines**, each observing the body and holding goals (telic, or natural course).
- **"What is it?"** is a partial-index match on the *body derivation and structure*. That needs B6 lifted to assemblies (Stage 3).
- **"What will it do?"** is a run of the *instance*: template + `VesselEdits` + live state.
- **"Is it as expected?"** is the expectation face: `G` word, `g`, `r`, and course deadlines (P109/P171).

**Worked cases:**

| Case | Body | Expectation | Reading |
|---|---|---|---|
| **Broken bucket** | bucket + `add` a leak pipe (P006) | retention: `G L(n) +` | unmet with `r` growing; still matches the bucket derivation; "broken" = the deviation lens |
| **Colander** | the same leaky body | drainage *course*: P109/P171 "empty within *h*" | met; a different derivation, because the leak is a designed step, not an edit |
| **Leaves** | leaf cell attached in a branch machine; detachment = P088 / P094 recruitment to the ground | natural-course cycle expectation (CHAIN over a season word socket, P036/P112) | an early-torn leaf: the detachment phase occurs while the season word is still `-`, which is a deviation. An evergreen has a *different derivation and expectation*, not a deviation. |
| **Sitting on a box** | the box keeps its containment expectation | the `SIT-ON` frame's support slot is bound by the **acceptance probe** (the generated load probe with the sitter's body as source) | no reclassification; the box's own expectation face is unchanged and is asserted in the test |

**Where expectations come from.** They are library specimens attached by derivation, the way a VesselDerivation's steps are. There is no class hierarchy, no enum of kinds, and no global classifier (§8.3 "prefer local discovery").

#### Decision 5. Scope of body, scale, mobility, stock types and non-physical fields.

| Item | This milestone? | How, or why not |
|---|---|---|
| **Body-relative scale** (minimal) | **in** | A *reference body* is a cell, and comparisons use **atom marks**: `L n<i> n<body>`, `Sides.Compare`, P128. "Fits", "carryable" and "bears" become ratios with no absolute numbers, which keeps the giant's bucket a bucket. Ratio ladders (`k:1`, P016) are allowed but not required. |
| **Information versus material field** | **in** | Reader versus taker is already structural (P177 versus P178, enforced by `CheckTakers`). TELL / SENSE frames must certify that the source does not deplete. |
| **Agents with bodies and goals** | **partial** | A body cell plus goals on a machine. There is no agent identity across frames. A "goal arc" frame is certified, but no theory of agents is claimed. |
| **Mobile containment** (bucket moves with its contents) | **deferred** | VESSEL cannot move a cell. Faking it by co-moving pinned lanes would hard-code exactly the geometry we lack. Revisit with GojoCAD geometry. |
| **Typed stock** | **deferred** | Use separate pinned lanes when needed (P007). A typed-stock grammar is a VESSEL-4 question. |
| **Gravity, contact, height** | **deferred** | SUPPORT stays a stand-in (load cell + strength mark + rupture), and every report says so. |
| **Possession legitimacy, obligation, permission violation** | **deferred** | Needs a violable-permission structure, which the composition-guide assessment lists as missing. ATRANS is modelled only mechanically (a permit token) and marked half-grounded. |
| **Unit identity** | **deferred** | Tests use single-unit payloads or separate lanes. "Which parcel" questions are refused as out of scope, not answered from counts (Axiom 2). |

### 3.3 Before and after: six concrete examples

**Example 1. `DELIVER`: arrival versus acceptance; send / deliver / receive; fused versus seamed.**

*Before:*
- The fused (1-machine) and seamed (3-machine) deliveries both verify.
- `VesselCompare` on them returns *Incomparable* ("machine counts differ"), so their equivalence cannot even be asked.
- Arrival versus acceptance exists only as two hand-read traces.
- Send / receive are just words.

*After:*
- Both realizations are assemblies. The projection is `[payload position (path read), recipient holds (n ≥ 1), acceptance word]`.
- `VesselProject.Compare(timing: false)` returns **Identical** for the de-stuttered phase runs.
- `timing: true` **separates** them at the culmination tick. The seam adds latency.
- The acceptance contract adds a P188 request–grant seam. The probe "grant withheld" gives:
  - **identical** traces on the location lane;
  - **different** traces on the acceptance lane (Codex's test).
- `send`, `deliver` and `receive` are three projections over the *same* body. Each is certified separately:
  - `send`'s certificate admits runs that never reach the recipient's `+`;
  - `deliver`'s does not.

  That is the entailment difference, now checkable.

**Example 2. Broken bucket versus colander.**

*Before:* expressible by hand (shown in §1.3), but nothing ties the expectation to the body, reads "course" satisfaction, or answers "what is it".

*After:*
- Two noun specimens share one leaky body structure and differ in derivation (designed leak versus an edit) and in expectation.
- Test:
  - the body traces are **identical**;
  - expectation faces **diverge** (bucket: unmet with a growing `r`; colander: met before the deadline);
  - partial-index "what is it" returns *bucket* for the edited instance and *colander* for the designed one.
- The name-stripping test confirms that no label decides any of this.

**Example 3. Sitting on a sturdy versus a flimsy box (contextual slot-filling).**

*Before:* two hand-written single-machine blocks with a different strength mark. They are verified: the flimsy one ruptures at t3–t4, and the seat read becomes `?`. The box's containment role is not present at all.

*After:*
- `SIT-ON` is an assembly with an open support slot.
- The sturdy and flimsy box *noun specimens* (body + containment expectation) are bound to it through the slot.
- The generated `mark`/overload probe is the **acceptance probe**:
  - while dormant, the two bound scenes are identical;
  - under the sitter's load, they separate.
- The flimsy outcome is reported as a refusal of the support role, with its rupture witness. It is not reported as "the box is not a box".
- Asserted in the test: each box's containment expectation face is unchanged by being sat on (sturdy), and is *affected* only through explicit facet coupling, when the authored coupling exists.
- Body-relative: the strength mark is written against the sitter's body cell (an atom mark), not an absolute integer.

**Example 4. `EXPLOSION`: spark versus last straw versus fuse (degenerate causes).**

*Before:* P099, P100 and P106 exist as separate specimens of different shapes. "Same consequent" is a prose claim, and the separating probes are a prose claim too.

*After:*
- Three assemblies share one projection: `[restraint intact?, charge (n vs. full), surroundings filled?]`.
- Their phase certificates have the **same consequent step**: degeneracy, measured.
- `VesselProbeGen` must find, without hand-written probes, separating perturbations equivalent to:
  - *remove the trigger*: P100 never fires, while P099 still fires under continued load;
  - *add one unit*: only P099 responds;
  - *recruit a relief spare*: it prevents P099's cliff, but not P100's opening.

  Each pair is classified as **mechanistic degeneracy**, with its minimal separating probe.

**Example 5. Goal pursuit with an obstacle and a revision.**

*Before:*
- P166 (route goal), P109 (timeout), P040 (bypass) and P169 (goal conflict) exist separately.
- A combined scene is one long hand-written block that cannot be decomposed again, and nobody can say where "the obstacle episode" begins.

*After:*

```
PURSUE = NEST[ route (P024 + P166) ]
       CHAIN timeout (P109) on its unmet run
       CHAIN bypass recruitment (P040)
```

- An obstacle is a generated `cut` at mid-horizon.
- The certificate shows the transitions: preparatory, then stalled (unmet `r` rising), then escalated, then the bypass is taken, then met.
- **Revision** is a second goal CHAINed from the escalation word, with P171 watching the first goal's ledger. Abandoning is distinguished from failing (Codex's warning) as *different outcome words*.
- **Segmentation:** the run's phase transitions are the cut points. Stage 4 checks that `PURSUE` eclipses its route when there is no obstacle, and *exposes* the obstacle sub-episode when there is one.

**Example 6. Leaves: a seasonal natural course.**

*Before:* there is no way to say "expected to detach in autumn" without a goal, and that goal would be a purpose, not a course.

*After:*
- The leaf body is a cell attached in a branch machine. Detachment is a P094-recruited outlet to the ground.
- A *natural-course expectation* reads a season word socket and the leaf's attachment landmark. It expects detachment within *h* ticks after the season word turns `+`.
- Cases:

  | Case | Reading |
  |---|---|
  | Ordinary leaf | met |
  | Leaf torn off early | **deviation**: detachment phase while season is `-` |
  | Evergreen | a different derivation and expectation; *not* a deviation |

- This demonstrates cyclic CHAIN (FrameNet's cyclic `Precedes`) with a certificate that contains a cycle.

### 3.4 What is still out of scope after this milestone

- **Mechanics:**
  - true mobile containment (carry or tip a bucket with its contents);
  - typed or heterogeneous stock;
  - gravity, contact, height, shape, enclosure geometry;
  - "pour", "tilt" or "stack" as anything more than control words.
- **Agents and social structure:**
  - agents as persistent participants across frames;
  - legitimacy of ownership and obligation;
  - theft, debt and promise as anything beyond mechanics;
  - Lehnert-style affect and plot units beyond goal-word wiring.
- **Identity and inventory:**
  - individual unit identity ("which parcel");
  - perceptual, origin and material evidence (apple versus pear, steel versus cardboard at rest). That belongs beside VESSEL, not inside it.
  - the full ~25-frame basis; only eight are certified here.
- **Reasoning and syntax:**
  - a tick-free coarse simulator. Certificates are produced by ticks, and order questions are answered from certificates.
  - compositional soundness *theorems*; re-certification replaces them.
  - VESSEL-4 syntax, Axiom-12 crystallization into standalone forgetting units, and promotion to `Gojo.Encoding/Core`.
  - natural-language parsing; frames are reached from structure, never from text.

---

## 4. Phased roadmap

Every stage ends with:
- `dotnet test Gojo.slnx` green;
- all new specimens passing `VesselVerifier` (including relabel and reorient invariance);
- a short findings note in `NextRound/`.

**No `.cs` files are changed by this plan document itself.** The deliverables below are proposals for the implementation phase.

### Stage 0: Baseline and pinned bottlenecks (about 1–2 days; no new runtime code)

**Deliverables:**
- `NextRound/layer2_specimens_stage0.md`, all verified:
  - fused and seamed `DELIVER`;
  - the acceptance variant with P188;
  - explosion via fuse, spark and last straw;
  - sturdy and flimsy box;
  - intact bucket, broken bucket and colander with expectation machines (§1.3);
  - a seasonal leaf.
- `VesselLayer2BaselineTests.cs`, pinning *today's* behaviour, including the negative tests:
  - B0.1: `VesselCompare` returns **Incomparable** for fused versus seamed `DELIVER` (pins B3);
  - B0.2: the broken-bucket and colander body traces are **Identical**, while their expectation `G0` words diverge;
  - B0.3: the carrier's path read becomes `?` after the handoff, and the recipient reads `+`;
  - B0.4: a stitch that would give a second taker of one exported cell is refused (one-taker across composites);
  - B0.5: a hand-renumbered nested composition is reproduced, recording the manual-renumbering cost (pins B1).

**Definition of done:** every §2.2 bottleneck marked "milestone work" (B1–B6) is either pinned by a failing or limited test, or **struck from the plan because it is not actually a bottleneck**. This is a falsification gate: for example, if a projection-free comparison turns out to work, drop it.

**Risk retired:** building infrastructure for problems that do not exist.

### Stage 1: Assemblies, the nested witness and the name-stripping discipline (about 1 week)

**Deliverables:**
- `VesselAssembly.cs` (`Place`, `Nest`, `Reopen`, `OpenSlots`, `Face`).
- The `assembly` markdown block reader.
- `VesselAssemblyTests.cs`.

**Acceptance tests:**

| Test | Requirement |
|---|---|
| A1. Relabel | `Place` with offsets is a pure relabel: the recorded port traces of placed, unstitched parts equal each part run alone (per-machine projection). |
| A2. Required equality | `Nest(Nest(a, b), c)` equals `Nest(a, Nest(b, c))` (operadic associativity), with flat-equal traces. |
| A3. Required inequality | Seamed `DELIVER` versus fused `DELIVER` must **differ** in timing. A test that finds them identical with timing fails the stage. |
| A4. Edit consistency | `VesselEdits` that change a seamed publication are refused or reported through `Reopen` losses; the witness never silently drifts. |
| A5. One-taker across levels | A binding that creates a second taker across two nesting levels is refused with the existing reason. |
| A6. Round trip | `Reopen(Nest(...))` restores every formal slot, and losses on live assemblies are reported. |
| A7. Name-stripping | Replace every lens string with random tokens; every result and trace is identical. |
| A8. Invariance | `RelabelCheck` / `ReorientCheck` pass on every assembly. |

**Risk retired:** that flat compilation cannot represent nesting faithfully (Decision 1's falsifier). If A4 needs more than refusal, stop and open the VESSEL-4 question with evidence.

### Stage 2: Projection, phase reads and certificates; `DELIVER` end to end (about 1–1.5 weeks)

**Deliverables:**
- `VesselProject.cs` (`VesselProjection`, `Record` via watches, `Compare(timing)`).
- `VesselPhase.cs` (`Read`, `Certify`, `Check`, zoom-trigger read).
- `VesselPhaseTests.cs`.
- `NextRound/layer2_deliver_findings.md`.

**Acceptance tests (the `DELIVER` suite):**

| Test | Requirement |
|---|---|
| D1 | Fused versus seamed: `Compare(timing: false)` is **Identical**; `timing: true` **Diverges** at the culmination. |
| D2 | send / deliver / receive as three projections over one body. `send`'s certificate contains a run with no recipient `+` (dispatch, then recipient absent); `deliver`'s does not. |
| D3 | Arrival versus acceptance: withholding the grant gives **identical** traces on the location lane and **divergent** traces on the acceptance lane. |
| D4 | The nucleus anchoring rule as a test: projecting the phase on the carrier gives `?` after the handoff, and `Certify` flags it as *not anchored on a persisting role*. |
| D5 | **Negative.** A *received-then-removed* run (an edit draining the recipient later) must violate any certificate that treats `+` as absorbing. `Check` must report the first violating step, not pass. |
| D6 | **Composition.** `CHAIN(DELIVER, OPEN-PARCEL)` is re-certified. `Check` of the composite's runs against the union of its parts' certificates either conforms or reports the exact step. Record which; both outcomes are informative. |
| D7 | **Four unknowns.** Unbound recipient slot (`?`), refused binding (refusal row), unread count, and settled `0` produce four distinct projection values or rows. None is collapsed. |

**Risk retired:** R2 (compression soundness under composition) is *measured* on the first real case instead of argued.

### Stage 3: Probe generation, role signatures, expectation machines and REFINE (about 1.5 weeks)

**Deliverables:**
- `VesselProbeGen.cs`, with the fixture machines as library specimens.
- `VesselRoles.cs` (`VesselRoleSignature`, core-slot test).
- `VesselRefine.cs`.
- The `VesselPartialIndex` lift to multi-machine derivations (assembly recipes).
- `NextRound/layer2_expectations.md`, an expectation-machine library:
  - retention;
  - drainage course;
  - support bearing (body-relative atom mark);
  - natural cycle;
  - acceptance.

**Acceptance tests:**

| Test | Requirement |
|---|---|
| P1. Determinism and bound | Same assembly gives the same suite. The kept count is at most the budget formula. Report the counts. |
| P2. Separation without hand probes | For explosion spark / last straw / fuse, generated suites alone separate every pair, and the minimal separating probe is reported. Failure is recorded as a missing perturbation kind and is not hand-patched. |
| P3. Relevance filter | No kept probe leaves the projected phase run unchanged, unless it is the baseline. |
| E1. Bucket and colander | Identical bodies; expectation faces diverge (unmet with growing `r` versus met before the deadline). "What is it" via the partial index separates the designed leak from the edited leak. |
| E2. Sitting on a box | Support acceptance comes from the generated overload probe. Containment expectations are unchanged for the sturdy box. Flimsy is reported as a support refusal with a rupture witness. |
| E3. Leaves | On course, early-torn (deviation), evergreen (no deviation, a different derivation). |
| R1. Role signatures | `DELIVER` recipient = taker, goal-side, persists, affected, core. Carrier = conduit, not persisting-affected, non-core in the `bring` refinement. Observer slots are readers (the stitch taker check agrees). |
| R2. REFINE | A child that tightens a mark passes the parent certificate. A child that adds a leak to a retention frame **fails**, with the first violating step. |

**Risk retired:** R1 (probe bloat) and R3 (defaults without ontology). If P2 fails broadly, Stage 4's degeneracy experiment is re-scoped to hand-tagged named contrasts only, and that is reported honestly.

### Stage 4: A small certified frame library, then segmentation and degeneracy experiments (about 1.5–2 weeks)

**Deliverables:** `NextRound/layer2_frames.md`, with **eight certified frames**. Each has a body assembly, a projection, a generated suite, a certificate and role signatures:

| Frame | Built from |
|---|---|
| `MOVE-ALONG` | P024 |
| `HAND-OVER` | P178 / P188 |
| `CONTAIN` (+ retention expectation) | — |
| `SUPPORT` (stand-in) | — |
| `BREAK` | P088 family |
| `CAUSE / LET` | P099 / P100 |
| `PURSUE` | P166 / P109 / P171 |
| `TELL` | P184 / P186, reader-only certified |

`DELIVER` and `EXPLOSION` are *composites* of these, not basis members.

Also delivered: `VesselSegment.cs`, a read that takes a scene recording and returns **all covers** of its phase transitions by certified frames. These reuse the frame library and the existing `VesselPartialIndex`.

**Segmentation rules:**
- **Eclipse** a sub-frame when the parent's certificate conforms *and* no projected lane needs an interior distinction under the question's projection.
- **Expose** a sub-frame when a zoom trigger fires.

**Acceptance tests:**

| Test | Requirement |
|---|---|
| S1 | Five authored scenes, each a nesting of 3–6 frames, with known authored boundaries. The cover set **contains** the authored segmentation, and every cover is reported with what it leaves unexplained. |
| S2 | `PURSUE` without an obstacle is eclipsed into one segment; with a mid-horizon cut, the obstacle sub-episode is exposed. |
| G1 | **Degeneracy classification.** Each pair below is classified into the right class, with the separating probe or "degenerate under this projection" stated: <ul><li>send/receive: **VIEW**, same body, no probe needed;</li><li>spark / last straw / fuse: **mechanistic**, generated probe;</li><li>fused / seamed: **timing**, separates only with `timing: true`;</li><li>"door then lock" / "locked door then route": **build-order**, same signature, finished entries not split.</li></ul> |
| Blind B1 | Peers receive only name-stripped specimens and their phase certificates. They guess the frame from a list of 8, and separately guess which pairs are degenerate. Report accuracy. This is evidence about recognizability, not a pass/fail gate on the architecture. |

**Risk retired:** that Layer 2 is only renamed Layer 1. If the covers in S1 are not smaller than the primitive-level description, or eclipse never fires, the layer is not earning its keep, and the findings note must say so.

### Cross-cutting risks and how the order of stages contains them

| Risk | Where it is measured | Containment |
|---|---|---|
| **R1. Probe suites become the new bloat** | Stage 3 P1–P3 | linear budget; relevance filter; hand probes counted separately; the generator's failures are findings |
| **R2. Coarse phase lies under composition** (seam latency, contention, races) | Stage 1 A3; Stage 2 D5–D6 | re-certify every composite; zoom triggers; required-inequality tests |
| **R3. Defaults smuggle in an ontology** | Stage 3 E1–E3; Stage 1 A7 (name-stripping) | expectations are VESSEL machines; identity comes from derivation; no enum or classifier |
| **R4. Host code becomes the meaning** (Axiom 1, §9.6) | every stage's name-stripping test; code review against §13 | C# types are reads over assemblies; only the assembly and its witness are authoritative |
| **R5. Flat compilation breaks under edits** | Stage 1 A4 | refuse publication-changing edits on seamed lanes; escalate to the VESSEL-4 question with evidence |
| **R6. Overclaiming physics** (support, explosion, carry) | every findings note | a fixed "stand-in" statement for SUPPORT/BREAK; out-of-scope list (§3.4) restated in each note |

**Order rationale:**
- Stage 0 can delete planned work.
- Stage 1 decides the syntax question with evidence before anything depends on it.
- Stage 2 proves the layer on the one example every peer chose.
- Stage 3 removes the two biggest ways the layer could become symbolic bloat: probes and defaults.
- Only then does Stage 4 run the experiments the user actually wants: segmentation and degeneracy.

New grammar (VESSEL-4), Axiom-12 crystallization and promotion to `Gojo.Encoding/Core` are deliberately **after** this milestone, once there is evidence about which of these reads deserve to become structure.
