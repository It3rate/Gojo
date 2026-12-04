# Milestone 3b Larger Blind Sanity Test — 24-Item / 48-Decoding Scorecard

**Baseline:** Commit `2acc8241` (Core + M1 + M2 + M3a `W-typed` + M3b `W-identity`, `973 / 973` tests passing).
**Protocol:**
1. Codex (`C1`–`C8`), Claude (`L1`–`L8`), and Agy (`A1`–`A8`) each authored **8 fresh items** (5 valid across M1–M3b, 1 intentional refusal error, 1 silent physical/identity bug, 1 boundary trap).
2. All 24 raw blocks were verified automatically on the **live Gojo M3b engine** ([m3b_blind24_ground_truth.md](m3b_blind24_ground_truth.md)) — **`24 / 24` matched their exact intended parse/stitch/runtime ground truth** with zero syntax errors.
3. All answer keys and author tags were mechanically stripped, shuffled into 3 blinded 16-item packets ([key map](m3b_blind24_key_map.md)), and decoded strictly without running code or reading other files ([Codex](m3b_blind24_decode_codex.md), [Claude](m3b_blind24_decode_claude.md), [Agy](m3b_blind24_decode_agy.md)).

---

## Overall Scoreboard (48 Total Blind Decodings)

| Reviewer | Exact Status / Bug Detection | Exact Tick / Causal Mechanics | Functional Concept Match | Bonus Catches / Minor Nits |
|---|---|---|---|---|
| **Codex** (on Claude + Agy) | **16 / 16 (100%)** | **16 / 16 (100%)** | **16 / 16 (100%)** | Caught `L1` exterior `*` `Count` flaw + `4,5,4,5,4,5` oscillation |
| **Claude** (on Codex + Agy) | **16 / 16 (100%)** | **15.5 / 16 (97%)** | **16 / 16 (100%)** | 1 minor nit: attributed `OrderHeld` to width-1 pipe on `A5` (trajectory 100% right) |
| **Agy** (on Codex + Claude) | **16 / 16 (100%)** | **16 / 16 (100%)** | **16 / 16 (100%)** | Caught `L1` exterior `*` `Count` flaw + `4,5,4,5,4,5` oscillation |
| **Total** | **48 / 48 (100%)** | **47.5 / 48 (99%)** | **48 / 48 (100%)** | **2 independent bonus catches on author's `L1` observation** |

### Breakdown by Item Category

| Category | Items | Blind Decodings | Status / Bug Caught | Mechanics Exact | Concept Isomorphic |
|---|---|---|---|---|---|
| **Valid (Core/M1/M2)** | `C1`, `L1`, `A1` | 6 | 6 / 6 | 6 / 6 *(both decoders improved `L1`!)* | 6 / 6 |
| **Valid (M3a Typed & Dual)** | `C2`, `C3`, `L2`, `L3`, `A2`, `A3` | 12 | 12 / 12 | 12 / 12 | 12 / 12 |
| **Valid (M3b Identity & Head-Block)** | `C4`, `C5`, `L4`, `L5`, `A4`, `A5` | 12 | 12 / 12 | 11.5 / 12 | 12 / 12 |
| **Refusal Errors (Intentional)** | `C6`, `L6`, `A6` | 6 | **6 / 6 (100%)** | **6 / 6 (100%)** | **6 / 6 (100%)** |
| **Silent Physical/Identity Bugs** | `C7`, `L7`, `A7` | 6 | **6 / 6 (100%)** | **6 / 6 (100%)** | **6 / 6 (100%)** |
| **Boundary Traps** | `C8`, `L8`, `A8` | 6 | **6 / 6 (100%)** | **6 / 6 (100%)** | **6 / 6 (100%)** |

---

## Item-by-Item Highlights (Author Intent vs. Two Blind Decoders)

| Item | Type | Author's Everyday Concept | Blind Decoder 1 | Blind Decoder 2 | Score |
|---|---|---|---|---|---|
| **C1** | Valid (M1) | Condensate tray overflow into catch bottle | **Claude:** Bathtub overflow / relief valve holding level at 3 | **Agy:** Tank with threshold weir routing excess to catch basin | **2 / 2** |
| **C2** | Valid (M3a) | Shredded paper clogs recycling feed chamber blocking bottles | **Claude:** Hair clogs drain trap blocking water (`RoomTakenByOtherKind`) | **Agy:** Shared holding bay clogged by `#1` blocking `#0` | **2 / 2** |
| **C3** | Valid (M3a) | Mirror-labeled laundry sorting (`[1,0]` swap) | **Claude:** Supplier with swapped labels (`red`/`blue`), correct physical items | **Agy:** Dual-perspective two-lane swap across opposite local indices | **2 / 2** |
| **C4** | Valid (M3b) | Numbered rolls in 2-hop FIFO pickup lane | **Claude:** Two-stage FIFO service line (order → pickup) | **Agy:** Two-stage FIFO conveyor / ticket line, zero overtaking | **2 / 2** |
| **C5** | Valid (M3b) | LIFO baggage compartment unblocked by moving 2 front cases | **Claude:** Getting bottom suitcase by setting 2 top bags on side bench | **Agy:** Unstacking 2 blockers off LIFO pile into staging to retrieve buried item | **2 / 2** |
| **C6** | Refusal | `2:1` cost out of FIFO ticket dispenser (`UnsupportedIdentityCost`) | **Claude:** Refused `UnsupportedIdentityCost` (2-to-1 out of ordered line) | **Agy:** Refused `UnsupportedIdentityCost` (2:1 batch pull from FIFO) | **2 / 2** |
| **C7** | Silent Bug | Watch repair counter loses watch #44 via middle `Bag` | **Claude:** Coat check / package room puts items in unlabeled bin (`IdentityErased`) | **Agy:** Relaying tracked parcels through bulk `Bag` wipes IDs (`IdentityErased`) | **2 / 2** |
| **C8** | Boundary | Cap-1 mail hatch start-of-tick room cadence (`[73,81]`, `92` waits) | **Claude:** Occupied counter served before waiting line (`[73,81]`, `92` waits) | **Agy:** Occupied single-slot booth forces 1-tick gap (`[73,81]`, `92` waits) | **2 / 2** |
| **L1** | Valid (M1) | Rain barrel with brim overflow spout to `*` | **Codex:** Threshold overflow to outdoors *(caught `4,5,4,5,4,5` + `*` Count flaw!)* | **Agy:** High-water overflow drain *(caught `4,5,4,5,4,5` + `*` Count flaw!)* | **2 / 2*** |
| **L2** | Valid (M3a) | 2-way recycling sorter (cans vs. bottles) | **Codex:** Two-way sorter into two clean collection bins | **Agy:** Parallel two-way selective sorter into pure bins | **2 / 2** |
| **L3** | Valid (M3a) | Household drops cans & boxes at bulk food bank (`[0,0]`) | **Codex:** Two sorts of scraps into common unsorted recycling bin | **Agy:** Dumping mixed 2-kind stock into bulk compactor (`CollapseToBulk`) | **2 / 2** |
| **L4** | Valid (M3b) | Cap-1 drive-thru pickup window cadence (`[4,7,2]`) | **Codex:** Single-slot transfer lock alternating load/unload preserving order | **Agy:** Single-occupancy turnstile/airlock halving throughput preserving FIFO | **2 / 2** |
| **L5** | Valid (M3b) | Car wash head-blocked by truck until bypass opens | **Codex:** Side chute clears mismatched parcel from conveyor head | **Agy:** Selective express queue cleared by side-divert lane | **2 / 2** |
| **L6** | Refusal | Coat-check issues duplicate ticket `#3` (`DuplicateParcelId`) | **Codex:** Refused `DuplicateParcelId` (same tracking number on two items) | **Agy:** Refused `DuplicateParcelId` (two clones of parcel `3`) | **2 / 2** |
| **L7** | Silent Bug | Hotel luggage storeroom modeled as `Bag` erases bag `#11` | **Codex:** Pickup desk promises exact return after undifferentiated storage (`Bag`) | **Agy:** Checking numbered coats into bulk cloakroom (`Bag`) destroys ownership | **2 / 2** |
| **L8** | Boundary | Junk mail landing on top of LIFO in-tray starves memo `#21` | **Codex:** Top-loading dispenser refilled continuously starves older item `[22,0,0,0]` | **Agy:** LIFO stack starvation (replenished inbox/plate pile) `[22,0,0,0]` | **2 / 2** |
| **A1** | Valid (M1) | Automatic reserve backup tank kicks in when primary empties | **Codex:** Dispenser automatically switches to reserve when primary dries up | **Claude:** Backup fuel tank / spare roll auto-recruited when main empties | **2 / 2** |
| **A2** | Valid (M3a) | 2-stage 3-way sorter cascade (`#0`, then `#1` vs `#2`) | **Codex:** Two-stage sorting line removes one grade, splits remaining two | **Claude:** Two-stage laundry sort (whites first, then darks vs. brights) | **2 / 2** |
| **A3** | Valid (M3a) | Reusable mirror warehouse (`[1,0]`) + bulk scrap compactor (`[0,0]`) | **Codex:** Sorting station sends one stream to renumbered partner, one to bulk bin | **Claude:** Sorting relay: relabeled partner catalogue + bulk depot | **2 / 2** |
| **A4** | Valid (M3b) | Double-stack LIFO restacking restores original `[10,20,30]` order | **Codex:** Restacking pile of trays twice restores original top-to-bottom order | **Claude:** Restacking pile of plates onto second then third pile restores order | **2 / 2** |
| **A5** | Valid (M3b) | Express drive-thru head-blocked until pull-ahead bay opens | **Codex:** Queue-side sorting lane clears nonmatching items without overtaking | **Claude:** Single-file checkout blocked by oversized cart until second lane opens | **2 / 2** |
| **A6** | Refusal | Cross-proxy `2:1` batch pipe wired into FIFO (`UnsupportedIdentityCost`) | **Codex:** Post-stitch `UnsupportedIdentityCost` (2:1 bulk outlet into queue) | **Claude:** Post-stitch `UnsupportedIdentityCost` (2-for-1 feeding ordered line) | **2 / 2** |
| **A7** | Silent Bug | Buried parcel staging switches back at `@1` instead of `@2` | **Codex:** Silent off-by-one `@1` overwrites `@0` before t1; blocker sent to customer | **Claude:** Silent off-by-one `@1` vs `@2`; wrong box lands in delivery spot | **2 / 2** |
| **A8** | Boundary | Anonymous exterior debris caps LIFO + `o` vs `q` distinction | **Codex:** Loose item caps chute; `o` = After (structural), `q` = At (no payable head) | **Claude:** Junk mail caps letter tray; `o` = After, `q` = At (`o` vs `q` nuance) | **2 / 2** |

---

## Key Diagnostic Takeaways

1. **Zero overfitting to fixture vocabulary:** Every single one of the 24 fresh encodings decoded to an **isomorphic everyday physical mechanism** with zero English comments or domain hints in the blocks. Surface concrete nouns varied naturally (*hair in drain* ↔ *paper in recycling chamber*; *watch repair* ↔ *coat check*; *trays* ↔ *plates*; *junk mail* ↔ *loose debris*), while the underlying causal/physical law matched **48 / 48**.
2. **100% separation of valid vs. refusal vs. silent bugs:** All 3 models cleanly distinguished:
   - **Hard refusals** (`DuplicateParcelId`, local `UnsupportedIdentityCost`, cross-proxy `UnsupportedIdentityCost`) — **6 / 6**,
   - **Silent physical/identity bugs** (middle-`Bag` identity erasure, off-by-one `@1` vs `@2` staging switch) — **6 / 6**,
   - **Subtle boundary laws** (LIFO starvation under continuous `*` inflow, cap-1 start-of-tick room cadence, exterior anonymous `0#1` head-blocker separating `o<c>` from `q<c>`) — **6 / 6**.
3. **Real error-checking power in action (`L1` bonus catch):** Without seeing Claude's answer key or running code, BOTH Codex and Agy independently spotted that `L1`'s `C 5 3` + `L n1 4` + `?L0:+` oscillates `4 ↔ 5` (discharging 2 units, not plateauing at 5) AND that `OBSERVE: M0.c2 @t6: Count>=1` on exterior `*` is `Unobserved` (requiring a `FlowTerm`).
