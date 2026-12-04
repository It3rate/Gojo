# M2 Conceptual Take (Claude): Nouns, Verbs, Affordances & Avoidances

## 1. Nouns vs. verbs: how far "quiescent vs. active" goes
- It goes further than it first seems, but "paused verb" is the wrong reading. A noun is not a verb with its pipes switched off. It is the **body that persists across many verbs**: cells, capacities and couplings that stay the same while different drives pass through.
- Multi-facet coupling needs **no new grammar**. In *holds liquid + supports weight + ruptures under load*, the facets share cells. Load on the support facet opens a gate on a rupture pipe that drains the holding facet. VESSEL-3 can already express that.
- Quiescence is not zero activity. A full bucket, a taut rope or a floating boat is a **steady state**: under its normal context the net change is zero. So a noun is better described as *an equilibrium plus its response to disturbance* than as a frozen snapshot.
- What a noun genuinely needs beyond VESSEL-3 lives in the walls we already mapped, not in nounhood itself:
  - identity of individual units (W-identity: *this* book, not *a* book);
  - being moved as a whole (W-mobile: a filled suitcase);
  - several kinds of stock (W-typed).
- M2 should ship without these and say plainly where each wall cuts.

## 2. Affordances and avoidances: one mechanism, two signs
- Ground both in the same record: **(context, response, verdict)**.
  - The context is a small coupling to the body's published ports plus a drive (fill it, load it, tip it).
  - The response is a goal template or an expectation contract we already have.
- An **affordance** is a context where the response is Reached, *and every other facet stays within its passive expectation*.
- An **avoidance** is the same probe with collateral damage, of three kinds:
  - a different facet deviates (cross-facet failure: loading the bucket makes it leak);
  - the invariant of the body itself breaks;
  - the change is **irreversible**: after the drive is removed, the body does not return to its baseline phase. A latch or hysteresis is the measurable form of "you can't undo this".
- So the verdict has four values: **Supports / Resists / Breaks / Untested**.
  - "Resists" (it just doesn't do that) and "Breaks" (it does something harmful) must stay separate.
  - "Untested" must never be folded into either.
- Contextual reuse (*sitting on a sturdy box*) comes for free if profiles are keyed by **response, not purpose**. The box's support facet matches the "bear load at height" response whatever it was built for. This answers the A-under/SYN lesson: we match causal shape, not English names.
- **How to avoid probe bloat:** never enumerate contexts up front.
  - Contexts come from the body's ports, and a body has few ports.
  - A probe runs only when a planner asks for that response, so profiles are filled lazily.
  - Results are cached under a relabel-invariant body fingerprint, so 1,000 identical buckets cost one probe.

## 3. Provenance vs. live behaviour (cracked bucket vs. colander)
- Live behaviour cannot tell them apart, and it shouldn't try. "Broken" is a **relation to an intended design**, not a behaviour.
- Provenance = a short **derivation**: which template it was built from, plus a list of edits.
  - A colander's template expects draining, so its leak conforms.
  - A cracked bucket's template expects holding, and its history contains a damage edit. Removing that edit restores the expectation, so the leak is a *deviation*.
- That is exactly M1 Target B turned around: **repair = replay the derivation without the damage**. M1's repair planner becomes the tool that explains damage, and nothing new is needed for it.
- Keeping it small:
  - Templates are shared, and an object stores only a template reference plus its edit diff.
  - An object with no known history has provenance **Unknown**, never "intact".
  - Live profiles and provenance are separate records joined only when a question needs both (e.g. "is this leak a fault?").

## 4. Hooking into M1's `IVesselBindingSource` under uncertainty
- **Propose:** each anchor M1 already extracts (inflow needed, outflow needed, gate to open) is a *required response*. The source offers bodies whose profile says Supports first, then Untested ones. Offering an Untested body is allowed: it costs forks, not soundness, because VesselCertify remains the only judge (Axiom 1).
- **Prune:**
  - Drop a candidate only on evidence: Resists on the exact response needed, or Breaks on a facet the goal itself protects.
  - Never drop on Untested.
  - Never invent "protect" clauses the user didn't write. Avoidances should *rank* and *explain* (they feed BestPartial and failure causes), not silently rewrite the goal.
- **Learn honestly:** each certification the planner runs is a free probe. It writes back Supports/Resists/Breaks for that body under that context, tagged with the horizon and world revision it was observed under. Evidence comes from runs that happened, never from what we assume.
- **Bounds:** at most k candidates per anchor, with Untested candidates rationed per search. When the ration runs out, the result says so ("minimality unproved; 3 untested bodies not tried") instead of pretending to be complete.
- **Prerequisite:** first land the open M1 audit fixes:
  - fork accounting (B1);
  - subgoal-on-prefix (M1);
  - merge order (M2);
  - dedup of edits that create things (M3);
  - propagation of truncation (T1/T2);
  - path keys that respect edit order (K1).
  M2 will multiply candidates, and every one of those bugs gets amplified.

## 5. The #1 trap
**An eager, closed-world affordance catalogue**: precomputing "everything this object can do" as a fixed list per object.
- It is an English tag dictionary in disguise: someone has to choose the list of verbs.
- It blows up combinatorially (objects × contexts × facets).
- It silently turns "not in the list" into "impossible".

The fix:
- profiles are **lazy, filled on demand, open-world and four-valued** (Supports / Resists / Breaks / Untested);
- they are keyed by structural response and a relabel-invariant fingerprint;
- they are filled only by certified runs.

A close second trap is reading damage off behaviour (calling every leaker "broken"). Keep provenance as a separate, optional relation to a template.
