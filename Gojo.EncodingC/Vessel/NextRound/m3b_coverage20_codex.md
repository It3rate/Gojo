# Rough Gojo coverage at M3b

“Expressible now” means the core relation has a native physical witness, given an authored setup. It does not imply English parsing, arbitrary planning, or a complete real-world simulation. A scripted outcome alone does not count as a causal model.

| # | Phrase | Verdict and coverage |
|---|---|---|
| 1 | Strain soup to catch bones | **Expressible now.** A selective outlet passes soup and retains a distinct bone kind. No need to model mesh geometry for this reading. |
| 2 | Hand me my coat, not another | **Expressible now.** Track the exact seeded coat to my receipt. A same-kind substitute or erasure in a bag fails exact return. |
| 3 | Wait your turn; don't cut | **Expressible now.** FIFO admits service from the head only, preserving entry order even among identical kinds. This is enforced queue discipline, not a model of someone choosing to obey. |
| 4 | Pull the bottom box without toppling the stack | **Partially expressible.** LIFO models burial, staging blockers and retrieving the exact box. Pulling the bottom box directly while the rest stay stable needs support geometry and load mechanics. |
| 5 | Trade three apples for a loaf | **Expressible now.** Two directed, quantity-constrained deliveries with distinct goods and owners model a completed exchange. This does not guarantee atomic rollback if one leg fails. |
| 6 | Mix red and blue until purple | **Partially expressible.** Shared storage can hold both kinds and expose their amounts. It cannot derive purple as a new material state or infer a color threshold from the mixture. |
| 7 | Hide the key under a doormat so he won't see it | **Partially expressible.** Track the exact key into designated storage. Under/opaque and the other person's line of sight or knowledge are not native consequences of storing it there. |
| 8 | Pipe froze overnight and burst | **Out of scope.** A schedule can close the pipe and open a leak. It does not derive freezing, expansion and rupture from temperature, confinement and elapsed time. |
| 9 | Borrow my wrench and return it when done | **Partially expressible.** Track the exact wrench across the outward and return legs, and gate return on a modeled task-complete signal. Permission, temporary possession versus title, and obligation are not native. |
| 10 | Shut the door to keep cold air out | **Expressible now.** Closing a passage can prevent a designated air kind from entering. This models exclusion of ingress, not heat transfer through a closed door. |
| 11 | Promise repayment with no intention to repay | **Out of scope.** A deadline and missing payment are observable. A commitment made while privately intending not to honor it is the point, and neither state follows from the ledger. |
| 12 | Fold a letter and slip it into an envelope | **Partially expressible.** Exact-item insertion into a receiver is representable. Folding changes shape and therefore fit, which a scripted gate would only assume. |
| 13 | First come, first served until seats run out | **Expressible now.** FIFO service into finite available room preserves order and stops at capacity; later arrivals remain waiting. |
| 14 | Bridge investor kept startup alive until Series A | **Partially expressible.** A temporary inflow can cover scheduled burn until a second inflow takes over. Financing close, contingent participation and ownership terms are not inferred from the runway model. |
| 15 | Soup cooled while we talked | **Out of scope.** Simultaneous events and a timed decline can be stipulated. Passive heat exchange tied to a separate concurrent activity is not a native process. |
| 16 | Overflow drain routes extra water outside | **Expressible now.** A threshold-gated outlet or staged spill routes excess to an exterior sink. Use tick-delayed activation or explicit spill room, not an over-capacity state or instantaneous same-tick relief. |
| 17 | Recognize his voice in pitch darkness | **Out of scope.** Separate authored audio and visual signals can coexist, but the system does not infer a person's identity from a voice without visual evidence. |
| 18 | Mix pitchers and lose drop provenance | **Expressible now.** Same-kind tracked inputs entering one bag lose their individual IDs while preserving the count. That models loss of retrievable identity, not what every observer knows. |
| 19 | Walk around the puddle and keep shoes dry | **Partially expressible.** A graph can offer a bypass and protect the traveler from a declared wet route. Moving a person with shoes through space and deriving contact wetness from the route are missing. |
| 20 | Feel relieved when the train finally arrives | **Out of scope.** An arrival after a wait is observable. Relief grounded in anticipation and uncertainty is not a native consequence of arrival. |

**Tally:** 8 expressible now, 7 partial, 5 out of scope.

**Missing-capabilities tally** (overlapping, roughly in order of impact)

- **Geometry and moving bodies** (4, 7, 12, 19) — shape, clearance, occlusion, support and contact, including objects moving together.
- **Material and thermal dynamics** (6, 8, 15) — kind transformation, heat exchange, phase change and mechanical failure.
- **Observer-relative perception and belief** (7, 11, 17) — visibility, recognition across modalities, private intent and deception.
- **Social and institutional relations** (9, 11, 14) — authorization, obligations, deadlines and contingent commitments.
- **Affect and expectation** (20) — the difference between an event occurring and an agent feeling relief because it occurred.
