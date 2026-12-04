# Pre-Sanity Triage: 20 English Clauses — Rough Gojo Coverage Estimate (Agy)

**Baseline:** Commit `2acc8241` (Core VESSEL-3 + M1 Diff/Pressure/Planner + M2 Nouns/Slices + M3a `W-typed` + M3b `W-identity`).  
**Rough Totals:** **10 Expressible now** · **4 Partially expressible** · **6 Out of scope**

---

## Clause-by-Clause Triage

| # | Clause | Verdict | What Fits Now / What Is Missing |
|---|---|---|---|
| 1 | *"Pour the soup through a strainer to catch the bones."* | **Expressible now** | **Fits:** M3a `W-typed` shared-capacity strainer cell holding `#0` (broth) + `#1` (bones) with selective `#0` exit pipe; clogging triggers `RoomTakenByOtherKind`.<br>**Missing:** Nothing for the core separation physics (only continuous fluid viscosity/mesh geometry). |
| 2 | *"Hand me my coat, not someone else's."* | **Expressible now** | **Fits:** M3b `W-identity` exact positive `ParcelId` + `ParcelAt`/`ParcelDelivered` + `VesselIdHarness` `IdentitySwap` separating exact return from same-kind counterfeit.<br>**Missing:** Social/imperative speech-act framing (core custody/identity semantics are native). |
| 3 | *"Wait your turn in line; don't cut ahead."* | **Expressible now** | **Fits:** M3b `Fifo` cell + strict zero-overtaking exit law + `VesselIdOrderClause` directly enforce FIFO service order.<br>**Missing:** Deontic/social norm enforcement outside the physical queue law. |
| 4 | *"Pull the bottom box out without knocking over the stack."* | **Partially expressible** | **Fits:** M3b `Lifo` burial (`DepthFromHead > 0`) + planner unstacking blockers to staging without collateral loss.<br>**Missing:** 3D rigid-body gravity/stability/toppling physics and direct bottom-slide extraction past upper boxes. |
| 5 | *"Trade three apples for a loaf of bread."* | **Expressible now** | **Fits:** M3a-0 Dual Stitching + M3a `W-typed` two-leg exchange (width-3 `#0` leg + width-1 `#1` leg across bijection seam, socket-gated on peer stock landmarks).<br>**Missing:** Same-tick atomic escrow (socket gating has 1-tick latency) and ownership/legal title beyond physical custody. |
| 6 | *"Mix the red and blue paint until it turns purple."* | **Out of scope** | **Fits:** Placing `#0` and `#1` into one shared cell (or coarsening via `CollapseToBulk`) and detecting co-presence via a join `A`.<br>**Missing:** **Kind transformation / reaction (`#0 + #1 -> #2`)** (violates M3a per-kind conservation) and continuous color/concentration blending. |
| 7 | *"She hid the spare key under the doormat so he wouldn't see it."* | **Out of scope** | **Fits:** Storing a tracked positive `ParcelId` (`key`) in a designated cell.<br>**Missing:** **`W-belief`** (agent-private observability, visual occlusion, intentional concealment) and 3D spatial `under` containment. |
| 8 | *"The pipe froze overnight and burst."* | **Partially expressible** | **Fits:** Core `VESSEL-3` gated blockage (`GateClosed`), backpressure (`B > 0`), and dormant rupture spare `P~` triggering `Breaks(Rupture)` + `ExteriorLoss`.<br>**Missing:** Thermal phase-change physics (freezing expansion causing structural failure without an authored `P~` spare) and calendar/diurnal time. |
| 9 | *"Borrow my wrench and bring it back when you're done."* | **Expressible now** | **Fits:** M3b `W-identity` (Suite `K4`): tracked positive `ParcelId` crosses a seam to borrower, stays conserved during use, and returns to owner intact (`ParcelAt`/`ParcelDelivered`).<br>**Missing:** Physical mechanics of using the tool on a bolt and social obligation semantics. |
| 10 | *"Keep the cold air out by shutting the door."* | **Expressible now** | **Fits:** Core/M3a exterior `*` source of `#1` gated by a shuttable door pipe (`cut`/gate) + protected `MaxAccepted = 0` clause; planner shuts the door.<br>**Missing:** Continuous thermal conduction/temperature gradients (discrete air-ingress blocking is native). |
| 11 | *"He promised to pay her back next Tuesday, though he had no intention of doing so."* | **Out of scope** | **Fits:** A deferred payment pipe that fails to deliver (`Unmet` `FlowTerm`).<br>**Missing:** Speech acts/commitments (*promised*), **`W-belief`** (deception, private agent intention), and calendar dates (*next Tuesday*). |
| 12 | *"Fold the letter in half and slip it into the envelope."* | **Out of scope** | **Fits:** Moving tracked parcel `letter` into a finite `Fifo`/`Lifo` `envelope` cell.<br>**Missing:** Deformable geometry/shape-fitting (*fold in half* to fit an aperture) and **`W-mobile`** (the envelope itself moving as a container carrying the letter). |
| 13 | *"First come, first served — until the seats run out."* | **Expressible now** | **Fits:** M3b `Fifo` arrival queue feeding a finite-capacity room (`Cap = seats`, `room = Cap - n0`), enforcing exact `ArrivalOrder` until `BlockedByRoom`.<br>**Missing:** Nothing — exact native match. |
| 14 | *"That bridge investor kept the startup alive until the Series A closed."* | **Expressible now** | **Fits:** Core/M1/M2 counterfactual survival (`n0 > 0` runway cell draining each tick, bridge investor proxy sustaining it until a Series A socket/landmark opens larger funding; inert-bridge control fails).<br>**Missing:** Legal/equity contract semantics (causal cash-flow survival is fully native). |
| 15 | *"The soup cooled down while we talked."* | **Partially expressible** | **Fits:** Parallel machines on one clock: a discrete scalar heat tank draining passively to `*` across ticks alongside a concurrent process.<br>**Missing:** Continuous thermodynamics (ambient-differential cooling rates), coupling temperature as a property of the soup parcel, and conversational activity (*we talked*). |
| 16 | *"If the tank overflows, the overflow drain routes the extra water outside."* | **Expressible now** | **Fits:** Core `VESSEL-3` finite tank with threshold landmark `L n0 cap` gating/recruiting an overflow pipe to exterior `*`.<br>**Missing:** Nothing — classic native VESSEL-3 primitive. |
| 17 | *"She recognized his voice even though the room was pitch dark."* | **Out of scope** | **Fits:** None of the core meaning.<br>**Missing:** Multi-modal sensory perception (auditory vs. visual channels), lighting/occlusion physics, and **`W-belief`** (recognizing identity from sensory cues). |
| 18 | *"Pour both pitchers into the same bucket; now you can't tell which drop came from which."* | **Expressible now** | **Fits:** M3b `W-identity` Rule B: two ordered source pitchers with tracked positive IDs pouring into a `Bag` bucket irreversibly erase `Id -> 0` (`IdentityErased`), preventing origin recovery.<br>**Missing:** Nothing — exact native Rule B witness. |
| 19 | *"He walked around the puddle so his shoes wouldn't get wet."* | **Partially expressible** | **Fits:** Detour routing of a tracked agent/parcel along an alternate pipe avoiding a hazard cell that breaches a protected `Max = 0` wetness clause.<br>**Missing:** 2D spatial geometry (*walked around*), **`W-mobile`** (person carrying coupled shoes), and terrain-to-object contact wetting. |
| 20 | *"She felt relieved when the train finally pulled into the station."* | **Out of scope** | **Fits:** Tracked parcel `train` arriving at `station` cell after delay (`ParcelAt`, goal wait counter `R` resetting to `0`).<br>**Missing:** Affective/emotional states (*felt relieved*), **`W-belief`** (expectation/uncertainty appraisal), and **`W-mobile`** (train as a moving container). |

---

## Missing-Capabilities Tally (Top 5 Gaps Across the 20 Phrases)

1. **`W-belief` (Epistemic States, Visibility/Occlusion, Deception & Appraisal) — 4 phrases (#7, #11, #17, #20)**  
   Agents holding partial/private beliefs about hidden objects, hidden intentions, sensory recognition, or expectation/relief.
2. **`W-mobile` (Moving Containers & Coupled Sub-Parts) — 4 phrases (#12, #19, #20; secondary in #7)**  
   A container (envelope, train, person wearing shoes) moving as a parcel while carrying internal cells/items whose topology rewires with it.
3. **2D/3D Spatial, Rigid-Body & Deformable Geometry — 4 phrases (#4, #7, #12, #19)**  
   Gravity/stability/toppling (*knocking over the stack*), shape transformation (*fold in half*), spatial prepositions (*under*, *around*), and surface contact.
4. **Kind Transformation / Stoichiometry & Continuous / Phase Physics — 3 phrases (#6, #8, #15)**  
   Irreversible kind synthesis (`#0 + #1 -> #2` paint mixing), freezing/expansion phase changes, and continuous differential rates (cooling toward ambient).
5. **Social Speech Acts, Multi-Modal Perception & Affective States — 4 phrases (#11, #15, #17, #20)**  
   Promises/commitments, conversational activity, auditory/visual perception channels, and emotional states (*relieved*).
