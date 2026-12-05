# Milestone 4 Systematic Brainstorm Synthesis — Little Words, Structural Skeletons & Real Core Gaps

**Baseline:** Commit `98342eb5` (Core `VESSEL-4` locked, 984/984 tests passing).  
**Brainstorm Docs:** [Codex](m4_brainstorm_r1_codex.md) · [Claude](m4_brainstorm_r1_claude.md) · [Agy](m4_brainstorm_r1_agy.md)

---

## 1. The Big Finding (3-0 Unanimous)

Stepping back from individual examples to survey all **7 closed-class families of "little words"** paid off immediately:
- It confirmed that **ride-along mobility** and **selective occlusion** really are fundamental walls—not artifacts of earlier examples.
- It exposed a **third equally fundamental wall** that Rounds 1 and 2 missed completely: **atomic local change of kind / recipes** (*become*, *turn into*, *flour + water → dough*, *split into pieces*, *water expands when freezing*).
- It revealed that **Force Dynamics** (*make*, *let*, *prevent*, *try*, *fail*, *despite*, *against*, *because*), **Instruments/Catalysts** (*with a knife/key* without consuming the tool), **Time/Aspect** (including incomplete ongoing actions like *"she was crossing the street"*), **Degree/Thresholds**, **Reference (`a`/`the`/`same`/`another`)**, **Detours (`around`/`between`)**, and **Irreversible Fracture** ALREADY work cleanly on frozen Core `V 4`!

---

## 2. The Small Set of Cross-Domain Structural Skeletons

All three models distilled the 7 families into essentially the same **8–9 tiny, wide-ranging skeletons** (which also double naturally as the coarse top-level lookup signature of any runnable machine):

1. **Boundary & Enclosure:** an inside, an outside, and a boundary (*in a box*, *in an hour*, *in trouble*, *just in time*, *until*, *open/close*).
2. **Path & Crossing:** a start, middle, endpoint, and bypasses (*from/to*, *through*, *across*, *around* = bypass avoiding a blocked middle, *give/take*, *come/go*).
3. **Push & Barrier (Force Dynamics):** an active tendency meeting a counter-tendency (*make*, *let*, *prevent*, *keep from*, *try*, *fail*, *despite*, *against*, *because*, *without*).
4. **Threshold & Scale:** amounts compared against marks or limits (*more/less*, *enough*, *too much*, *almost*, *barely*, *half*, *grow/shrink*, *one more*).
5. **Individual vs. Stuff:** tracked named units versus anonymous bulk (*a* vs. *the*, *same* vs. *another*, *some/none/all/both/each*).
6. **Ride-Along Link (Co-Movement):** moving one thing moves what rides *in* or *on* it (*in* a moving box, *on* a moving tray, *attached/apart*, accompaniment *with*, part-whole *of*).
7. **Access, Catalyst & Sightline:** actor (*by*), non-consumed enabler (instrumental *with*), and selective visibility (*show/hide*, *behind*, *between* as screen, *here/there*).
8. **Change of Kind / Recipe:** atomic consumption of inputs and production of outputs with honest accounting (*become*, *turn into*, *combine/mix into*, *split/break into*, *melt/freeze/wear out*).
9. **Episode & Timeline:** start, ongoing, stop/finish, persistence, and repeats (*was/is/will be*, *still*, *already*, *not yet*, *just*, *while*, *since*, *again*).

---

## 3. Exactly 3 Irreducible Core Gaps (3-0 Unanimous)

Everything else lives cleanly in the reading layer or as reusable library machines on Core `V 4`. Only **three** walls across all 7 families genuinely cannot be faked without violating conservation, locality, identity, or honesty:

1. **Ride-Along Carriers (Co-Movement):** moving a container or tray moves its contents/load in one step with zero fake transfers, unlocking moving *in*, moving *on*, *attached/apart*, accompaniment *with*, part-whole *of*, and live *"every box in the room"*.
2. **Per-Observer View Gate (Selective Occlusion):** turning one observer's live read into genuinely *unseen / unavailable* (distinct from *zero* and from *source uncertainty*) while another observer still sees cleanly.
3. **Atomic Local Change of Kind / Recipe:** all-or-nothing local conversion (`A [+ B] → C [+ D]`) with explicit identity rules (keep identity on 1→1 like *ice cube → puddle* or *sharp → dull*, link parent→children on split, or erase to bulk), preventing half-completed recipes and conservation leaks.

---

## 4. Concrete First Build Step (On Frozen Core `V 4` First!)

Before modifying a single line of Core `V 4`, build a clean **Little-Words Compositional Reading Layer + Skeleton-Signature Extractor + Empirical Test Suite** directly above frozen `V 4`:

- **4 Native Pass Suites (verified against an independent reference evaluator, keeping `Met / Unmet / Unknown` and `zero / unseen / unplugged / budget-unknown` strictly separate):**
  1. **Dam & Bypass (*prevent / let / make / try / against / despite / because*):** including the dry-bed control (no water ≠ prevented flow) and two-pushers overdetermination (honest `Unknown` for *"because of A"*).
  2. **Train Door / Bucket Deadline (*not yet / almost / barely / enough / too much / just in time / until / still / again*):** shifting timing by 1 tick in both directions and requiring the stopping event for *"until"*.
  3. **Reusable Key / Knife (*instrumental `with` / `without` + wear-out*):** enables transfer without being consumed; removing it stops the action.
  4. **Crossing the Street & Detour (*was crossing [incomplete] / around / between*):** tracked person mid-crossing (true even if never finished) and bypassing a blocked middle.
- **3 Documented Empirical Wall Probes (reproducible failing witnesses on `V 4` before designing any Core extension):**
  5. **Moving Tray with Nested Cups** (co-movement + live *"every cup in the room"*),
  6. **Two Readers, One Screen** (selective per-observer occlusion: *unseen ≠ zero*),
  7. **Dough Mixer / Freezing Water Expands** (atomic multi-input recipe & 1→2 expansion without leaking conservation).
