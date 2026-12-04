# M3b Blind-24 — Codex decoding

**B01 — VALID.** One unit crosses each tick from t1 to t5. Both source kinds map to kind 0, so the receiver has five units and no record of their original kinds in its stock.
Everyday concept: Two sorts of usable scraps feed a common recycling bin that no longer sorts them.

**B02 — SILENT-BUG.** IDs 11 and 12 enter the bag at t1 and t2 and are erased. Recruitment at t3 delivers anonymous units at t3 and t4, never parcel 11.
Everyday concept: A pickup desk promises to return a specific item after putting it into undifferentiated storage.

**B03 — VALID.** The first stack sends 30, 20, 10 at t1–3. Its empty mark triggers the spare at t4, and the middle stack sends 10, 20, 30 at t4–6.
Everyday concept: Restacking a pile of trays twice, finishing the first transfer before starting the second, restores its original top-to-bottom order.

**B04 — VALID.** The first supply delivers at t1–3; its empty mark recruits the reserve at t4. The reserve delivers three more by t6, leaving one in reserve and six in the receiver.
Everyday concept: A dispenser automatically switches to its reserve once the primary supply runs dry.

**B05 — VALID.** At t1 the two exits each take two units of their own kind; at t2 they take two kind-0 and one kind-1, respectively. Both then stop, with final bin totals four and three and no cross-contamination.
Everyday concept: A two-way sorter separates a mixed batch into two clean collection bins.

**B06 — REFUSAL-ERROR.** The same positive ID 3 appears in two initial slots. Validation reports DuplicateParcelId before any settlement.
Everyday concept: A queue manifest incorrectly assigns the same individual tracking number to two physical items.

**B07 — BOUNDARY.** At t1 anonymous kind 1 lands on top of parcel 50; at t2 supply is cut and the recruited kind-0 outlet is head-blocked through t3. There is one structural exit with room but no payable exit, so the two marks read After and At, respectively, after t2.
Everyday concept: An open chute cannot take the wanted item because an incompatible loose item sits on top of it.

**B08 — BOUNDARY.** The one-slot relay admits 4, 7, 2 at t1, t3, t5 and ejects 4 and 7 at t2 and t4; 2 remains in the relay. Start-of-tick room prevents simultaneous refill, so the relay's arrival order holds but the sink has not received all three by t5.
Everyday concept: A single-slot transfer lock alternates loading and unloading while preserving the line order.

**B09 — SILENT-BUG.** At t1 the old top 22 leaves and an anonymous token is pushed. At t2–4 each anonymous top leaves and is replaced by another, so the receiver sees 22, 0, 0, 0 and 21 stays buried.
Everyday concept: A continuously refilled top-loading dispenser serves fresh stock ahead of the older item it was supposed to release.

**B10 — VALID.** At t1 and t2 the first bin receives one kind-0 unit each tick and the intermediate bin receives one each of kinds 1 and 2. The intermediate bin sorts those pairs onward at t2 and t3; by t5 all three final bins hold two of the intended kind.
Everyday concept: A two-stage sorting line removes one grade first and splits the remaining two grades downstream.

**B11 — BOUNDARY.** Post-tick tank stock is 4,5,4,5,4,5; the exterior has two accepted exits but no finite stored count, so its Count query cannot establish them.
Everyday concept: A threshold overflow discharges intermittently to the outdoors, where discharge must be measured at the crossing rather than by inventory.

**B12 — REFUSAL-ERROR.** The 2:1 pipe is scalar, but stitching makes its destination an ordered owner through the proxy. Post-binding unit-cost validation refuses that combination as UnsupportedIdentityCost.
Everyday concept: A bulk conversion outlet is wired into a queue that only admits one-for-one parcel transfer.

**B13 — SILENT-BUG.** The @0 staging retarget is replaced at @1 before the first settlement; the original receipt gets 20 at t1 and 10 at t2. The desired parcel arrives, but the blocker exclusion fails and staging remains empty.
Everyday concept: A stack operator switches to the final delivery lane too early and sends the blocker to the customer.

**B14 — VALID.** At t1, 11 blocks the kind-0 outlet; the recruited route takes 11 at t2, the first route takes 12 at t3, and the recruited route takes 13 at t4. The receivers hold the correct IDs and the kind-1 receipt order is 11, 13.
Everyday concept: A queue-side sorting lane removes nonmatching items without allowing the wanted item to jump past them.

**B15 — VALID.** At t1 and t2 kind 0 crosses the swap seam and arrives as receiver-local kind 1. The other branch sends one kind-1 unit each tick t1–3 through directed coarsening, filling the scalar receiver to three.
Everyday concept: A sorting station sends one stream to a partner with different category numbers and another to an unsorted bulk bin.

**B16 — VALID.** At t1, parcel 5 blocks pipe 0; recruitment takes 5 to the side receipt at t2. The kind-0 pipe then delivers 6 and 8 in order at t3 and t4, with no more movement through t6.
Everyday concept: A side chute clears a mismatched parcel from the head of a conveyor so the remaining deliveries keep their order.
