# 20-Phrase English Coverage Triage — 3-Model Synthesis (at M3b `2acc8241`)

All three arena models ([Codex](m3b_coverage20_codex.md), [Claude](m3b_coverage20_claude.md), [Agy](m3b_coverage20_agy.md)) independently gave rough, honest coverage estimates for 20 widely varied everyday English clauses without chasing full encodings.

## Aggregate Totals

| Model | Expressible Now | Partially Expressible | Out of Scope |
|---|---|---|---|
| **Codex** | 8 | 7 | 5 |
| **Claude** | 7 | 8 | 5 |
| **Agy** | 10 | 4 | 6 |
| **3-Model Consensus** | **9** (6 unanimous + 3 majority) | **4** | **7** |

---

## Clause-by-Clause Comparison (`E` = Expressible now, `P` = Partially expressible, `O` = Out of scope)

| # | English Clause | Codex | Claude | Agy | Consensus | Core Fit vs. Main Gap |
|---|---|---|---|---|---|---|
| 1 | *"Pour the soup through a strainer to catch the bones."* | **E** | **E** | **E** | **Expressible** | Native M3a selective pipe + clogging (`RoomTakenByOtherKind`). |
| 2 | *"Hand me my coat, not someone else's."* | **E** | **E** | **E** | **Expressible** | Native M3b positive `ParcelId` + `Breaks(IdentitySwap)`. |
| 3 | *"Wait your turn in line; don't cut ahead."* | **E** | **E** | **E** | **Expressible** | Native M3b `Fifo` zero-overtaking exit law + `OrderClause`. |
| 13 | *"First come, first served — until the seats run out."* | **E** | **E** | **E** | **Expressible** | Native M3b `Fifo` into finite-cap room + `BlockedByRoom`. |
| 16 | *"If the tank overflows, the overflow drain routes the extra water outside."* | **E** | **E** | **E** | **Expressible** | Native VESSEL-3 threshold landmark gating overflow to `*`. |
| 18 | *"Pour both pitchers into the same bucket; now you can't tell which drop came from which."* | **E** | **E** | **E** | **Expressible** | Native M3b Rule B irreversible `Bag` erasure (`IdentityErased`). |
| 5 | *"Trade three apples for a loaf of bread."* | **E** | **P** | **E** | **Expressible (2–1)** | Dual two-leg exchange fits M3a; lacks same-tick atomic escrow/rollback. |
| 9 | *"Borrow my wrench and bring it back when you're done."* | **P** | **E** | **E** | **Expressible (2–1)** | Physical borrow-and-return loop fits M3b (`K4`); lacks social obligation/title. |
| 10 | *"Keep the cold air out by shutting the door."* | **E** | **P** | **E** | **Expressible (2–1)** | Discrete ingress gating fits Core/M3a; lacks continuous thermal conduction. |
| 4 | *"Pull the bottom box out without knocking over the stack."* | **P** | **P** | **P** | **Partial** | LIFO burial & unstacking planner fit M3b; lacks rigid-body gravity/stability. |
| 14 | *"That bridge investor kept the startup alive until the Series A closed."* | **P** | **P** | **E** | **Partial (2–1)** | Counterfactual runway survival fits Core/M1/M2; lacks equity/legal semantics. |
| 19 | *"He walked around the puddle so his shoes wouldn't get wet."* | **P** | **P** | **P** | **Partial** | Detour routing + protected dryness fit; lacks 2D geometry & mobile coupled shoes (`W-mobile`). |
| 12 | *"Fold the letter in half and slip it into the envelope."* | **P** | **P** | **O** | **Partial (2–1)** | Insertion into cap-1 cell fits; lacks shape folding & moving container (`W-mobile`). |
| 6 | *"Mix the red and blue paint until it turns purple."* | **P** | **O** | **O** | **Out of scope** | Can hold both kinds in one cell, but **cannot transform `#0 + #1 -> #2`** (stoichiometry/reactions). |
| 7 | *"She hid the spare key under the doormat so he wouldn't see it."* | **P** | **O** | **O** | **Out of scope** | Lacks **`W-belief`** (agent visibility/occlusion/concealment) and 3D `under` geometry. |
| 8 | *"The pipe froze overnight and burst."* | **O** | **O** | **P** | **Out of scope** | Lacks thermal phase-change expansion causing physical rupture without an authored spare. |
| 15 | *"The soup cooled down while we talked."* | **O** | **P** | **P** | **Out of scope / Thin** | Lacks intensive continuous thermodynamics (cooling toward ambient) & conversational activity. |
| 11 | *"He promised to pay her back next Tuesday, though he had no intention of doing so."* | **O** | **O** | **O** | **Out of scope** | Lacks **`W-belief`** (private intent/deception), social commitments/promises, and calendar time. |
| 17 | *"She recognized his voice even though the room was pitch dark."* | **O** | **O** | **O** | **Out of scope** | Lacks multi-modal sensory perception (audio vs. darkness) and epistemic identity recognition. |
| 20 | *"She felt relieved when the train finally pulled into the station."* | **O** | **P** | **O** | **Out of scope** | Arrival landmark fits thinly, but lacks affective/emotional state, expectation appraisal, and `W-mobile`. |

---

## Top Missing-Capabilities Tally (3-Model Convergence)

1. **`W-belief` — Minds, Observability, Deception & Perception** *(Phrases #7, #11, #17, #20)*: Who can see/hear what, hidden intentions, promises made in bad faith, recognizing someone by voice in the dark, expectation/relief.
2. **`W-mobile` & Spatial / Rigid-Body / Deformable Geometry** *(Phrases #4, #7, #12, #19, #20)*: Containers that move carrying their contents (envelope, train, person wearing shoes), stacking stability/gravity, folding shapes to fit apertures, 2D/3D spatial relations (`under`, `around`).
3. **Kind Transformation & Continuous / Phase Physics** *(Phrases #6, #8, #10, #15)*: Chemical/color synthesis (`#0 + #1 -> #2`), intensive temperature/cooling rates, freezing expansion causing unauthored structural rupture.
4. **Social Norms, Atomic Escrow & Affective States** *(Phrases #5, #9, #11, #14, #20)*: Same-tick atomic "both legs or neither" exchange, legal ownership vs. custody, promises/obligations, and emotions.

**Bottom line:** After M3b, Gojo cleanly covers the **discrete material-logistics & identity core** of everyday English (~45% expressible now, ~20% partial structural slice, ~35% out of scope). The next major walls are cleanly **minds (`W-belief`)**, **moving bodies/geometry (`W-mobile`)**, and **reactions/continuous physics**.
