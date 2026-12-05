# M4 Round 1 — Make relations retrievable before making the world larger

My vote is a coupled slice: one new physical relation, mobile containment, and one retrieval pipeline that must discover when to use it. “Water expands on freezing” is learned knowledge, but it does not follow that V4 already has the state and transitions needed to test the claim. Conversely, needing a state transition does not mean Core needs a water, gravity, or origami primitive. The test is whether a law can remain a replaceable mechanism, with evidence for when it applies.

## Q1 — Sort readings, not words

A word can straddle all three buckets. “In the box,” “in trouble,” and “in an hour” should not share a Core operator just because they share a spelling.

| Family | Native today | Small substrate gap | Learned model or convention |
|---|---|---|---|
| Number | Cell totals and kind vectors support within-domain quantity. Ordered positive IDs support distinct named units. Plan Count/ParcelAt tests a specified count or individual. Some/none/all over a fixed, completely observed finite domain can be lowered to bounds or a conjunction. | A live quantifier needs a bound domain, stable member references and evidence that enumeration is complete. Zero flow is not proof of no members. | Mass/count construal and units. “Two coffees” can count servings, not a new physical kind. |
| Place and passage | Accepted transfers witness into/out of a fixed storage cell. Two crossings with a retained ID and order can witness through. Assembly nesting is wiring provenance, not physical possession. | Mobile parent/region membership. Contact or occlusion requires an explicit interaction or observation relation. A formal slot being unread is not evidence that an object is hidden. | What counts as near, on, attached, or broken in a particular setting. A torn seal and a cracked beam need different laws. |
| Time and aspect | Timed edits, windows, VesselPhase and pressure histories distinguish observed before/after, repeat occurrences and overlapping intervals. Sustained stock or flow can be checked across ticks. | An explicit reference event/window and a boundary for completion. Persistence between observations, or beyond the horizon, is not implied by two equal samples. These bindings can initially live above Core. | Tense relative to a speaker, “just” tolerances, and whether an activity counts as finished. |
| Negation and modality | Scoped negative counts or flow bounds are valid where reads are complete. A gate is an executable local conditional. A certified path witnesses “can” under one regime. | “Cannot,” “must,” and “never” need a defined alternative set and horizon, plus coverage or proof. Failure to find a plan is not impossibility. | Obligations, permission and exceptions. A physically admissible route can still be forbidden by a contract. |
| Perspective and agreement | Transfer source, destination and pipe owner support distinct roles. Projections and dual checks can compare perspectives on a common crossing. Kind bijection and qualitative word agreement are actual structural constraints. | Bind argument roles to occurrences across views without identifying an instrument with its operator. No new kernel feature is required merely to express active/passive voice. | Lexical argument conventions and grammatical gender/class. Morphological agreement may enforce a learned constraint without making its classes physical kinds. |

## Q2 — A stable carrier and one changing parent edge

Give a mobile carrier a stable reference and an owned interior, plus at most one live *located-in* edge to a parent region/carrier. An accepted move changes the carrier's parent atomically. Descendants do not transfer individually, acquire new IDs, or change their immediate owners. “Where is the wrench?” can follow the parent chain; “who can take it?” must still resolve access to the actual owner. Keep parcel tokens and carriers distinct at first. In particular a bag may erase a token's identity, but it must not swallow a live carrier’s reference while leaving its interior dangling.

Start with finite places, depth two and authored admissible links. An arrival may change which predeclared seam is available **on the next tick**. No automatic transitive openings: a case in a room and an item inside that case do not let the room's taker take the item. Check acyclicity, one parent and one taker before simultaneous commit. A contested move remains inspectable and changes neither the edge nor the contents.

Near can be a relation projected from a small authored place graph. Contact can be a separately authorized interaction edge, not inferred from sharing a region. Fracture can be a library law that disables one connection and witnesses a transition. Occlusion can be a library law that interrupts a **particular observer's** read path; test both observers rather than equating loss of signal with absence. I would not promote any of these latter laws until two domains force the same invariant. The biggest trap is materializing descendants as new proxy cells when a parent moves. That can duplicate ownership, reorder rotor incidence, and let a relabeling change the winner.

## Q3 — Index contracts that can replay

Store an executable body or facet recipe, its formal material and signal interfaces, and a certified contract with probe, horizon and observed counterexamples. Keep the bound scope and open requirements with it. The recipe reconstructs the mechanism with fresh local references; its certificate is provenance for a particular trial, not proof about a new scene.

1. Extract local anchor tuples from typed pressure, directed diff, role atoms and phase evidence. Include relation direction, arity, exposed order and observation status. Index rare observed anchors in posting lists keyed by the structural tuple. Use VesselShapeBucket as a cheap compatibility filter and VesselBodyKey as an exact reuse/dedup aid, not as an analogy key.
2. Intersect the smallest compatible posting lists first; unify shared endpoints and kind/ID scopes incrementally. Unknown observations do not exclude a candidate, but cannot satisfy its requirements. Use VesselPartialIndex as the local partial-match step, not as a promise that it already indexes all of memory. Cap posting visits, bindings and replays separately; report truncation if no selective anchor is available.
3. Compose the surviving recipes only through legal interfaces. Replay their positive cases and a discriminating countercase via VesselCertify.Path under one meter. Return the binding, scope, witness and unresolved requirements. The index proposes; it never certifies. Measure candidates touched as the distractor library grows rather than claiming universal sublinear retrieval.

Cross-domain transfer needs the same relational pattern, not the same category. If observed social relations show a usable access edge, a witnessed split and loss of one observer's access, a contact/separation mechanism is a candidate abstraction. It does not prove literal distance, a breakup, or what anyone believes. If the social anchors are not supplied or independently recoverable, abstain.

## Q4 — M4 acceptance

Build a depth-bounded containment experiment and connect it to retrieval over both V4 and mobile recipes. Leave Core V4 locked during incubation. Four falsifiable gates:

- **Nested move:** relocate an outer carrier holding an inner carrier and two named parcels. Verify unchanged immediate owners, order and IDs, changed resolved location, and no duplicate taking path. Repeat after renumbering. Reject a cycle and a contested move atomically.
- **Access, not mere proximity:** two observers share a region with the moved carrier. Only the observer with the authorized seam can read the item. Close that seam during a move and verify the declared tick latency and an explicit unread result, not absence.
- **Retrieval under distractors:** blind held-out carry and fixed-relay scenes, plus near-miss recipes with wrong direction or ownership. Recover a certified binding with a fixed replay budget as unrelated library entries increase. Include a weak-anchor scene where the correct result is unresolved.
- **Relational transfer:** use the same access-link interruption recipe on two differently wired domains. Reject a third where contact disappears but an independent access route remains.

Leave out natural-language parsing, unrestricted moving topology, geometry, general proof of impossibility, minds and social ontology. We need one honest bridge from structural observation to executable memory, not a new category for every little word.
