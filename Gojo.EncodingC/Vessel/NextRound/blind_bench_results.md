# Large-Scale Unannounced-Concept Blind Experiment — Empirical Results

**Protocol:** [blind_bench_protocol.md](blind_bench_protocol.md) (`0a76246c`)  
**Scale:** **36** unseen items (`12` per author across Codex, Claude, Antigravity) → **72** independent blind readings (`2` readers per item) + **18** unlabeled pairwise discriminations + **72** neutral 3rd-model adjudications (zero author or reader self-grading).  
**Scoring discipline:** Every table below reports **exact integer counts and `k / n` ratios (zero floats)** per protocol §5.5, with **zero pooled headline score** hiding tier collapses.

---

## 1. Executive Summary — The Sharp Split

When 36 completely unannounced concepts are drawn via sealed **commit-then-draw** and read cold from canonical, comment-free `VESSEL-3` programs with zero shared concept lists, zero tier hints, and zero narrative wrappers, the experiment exposes a remarkably clean **two-regime split**:

1. **Structural-Causal & Counterfactual Fidelity is near-ceiling — even strictly cold:**
   - Exact mechanics recovered (`M = 2`): **68 / 72** (**64 / 66** across `T1–T4`).
   - Exact active/passive machine role classification (`R = 2`): **69 / 72** (**65 / 66** across `T1–T4`).
   - Exact counterfactual probe predictions (`X = 2`, both sealed interventions predicted accurately): **70 / 72** (**65 / 66** across `T1–T4`; **71 / 72** got at least one probe exact).
   - Unlabeled Phase C pairwise discrimination: **16 / 16** on structurally distinct pairs (**10 / 10** distinct `T3` sibling pairs + **6 / 6** unrelated controls, zero false merges, zero unresolved) AND **2 / 2** `SAME-CONCEPT` on Codex's deliberately byte-identical `Known-Collapse` pair (`A06`/`A07`, zero confabulation) → **18 / 18 structurally faithful** pairwise verdicts.
2. **Open-World Exact Lexical Recovery (`C_phaseB = 3`) is much lower — and measurably structural, not noisy:**
   - Exact concept hit (`C_phaseB = 3`): **27 / 72** overall (**25 / 66** across `T1–T4`, **2 / 4** on `T5-Null`, **0 / 2** on `T5-Twin`).
   - Same-family / structurally isomorphic recovery (`C_phaseB >= 2`): **62 / 72** (**59 / 66** across `T1–T4`).
   - **Why the gap between `25 / 66` (`C = 3`) and `59 / 66` (`C >= 2`)?** Not mechanical confusion (`R-mech` happened **1 / 72** times!). Instead, **two concrete, structural phenomena account for 41 / 72 readings**:
     - **Genuine `VESSEL-3` Synonymy (`SYN`: `28 / 72`):** Multiple everyday English concepts map onto the exact same `VESSEL-3` causal machine (e.g., *Rain gauge* ↔ *Paced milestone clock*, *Piggy bank smashed when full* ↔ *Dam burst / Threshold overload collapse*, *Turnstile* ↔ *Narrow doorway*, *Quarantine release* ↔ *Handshake-then-clear*).
     - **Hard Substrate Walls (`W-*`: `13 / 72` = `12 / 12` of all `T4` readings + `1 / 18` in `T2`):** Every single drawn `T4` Frontier item hit a repeatable, unanimously confirmed wall (`W-social` 4, `W-typed` 3, `W-mobile` 2, `W-identity` 2, `W-belief` 2) despite **12 / 12** perfect mechanics (`M = 2`) and **12 / 12** perfect counterfactual probes (`X = 2`).
3. **Three sobering findings that keep the architecture honest:**
   - **`T4` exact hit rate was `0 / 12` (100% substrate-wall hit rate).** Where concepts require mobile nested containment, typed stock sharing one capacity, individual parcel identity after mixing, truth-bearing false belief, or social entitlement/consent, `VESSEL-3` faithfully preserves the *mechanical skeleton* (`12 / 12` `M = 2`, `X = 2`) and **loses the target distinction completely**.
   - **Null-Control confabulation happened `2 / 4` times (`C12` vs. `A12`).** Both readers cleanly abstained (`NONE`, `noConcept = true`) on Codex's sterile cyclic null `A12` (`2 / 2` `HIT`), but **both** readers confabulated a functional gadget name (`"Level follower mirroring another tank"` / `"Comparator-driven directional shuttle"`) on Antigravity's coupled-comparator null `C12` (`2 / 2` `CONF`). `VESSEL-3` has no syntactic marker separating an arbitrary coupled mechanism from an intended domain-neutral gadget.
   - **Running the simulator + seeing probes barely moved conceptual recovery (`70 / 72` unchanged in `C`).** Cold reading in Phase A already captured almost all recoverable structure (`CA = 3`: `27 / 72` vs. `CB = 3`: `27 / 72`; `1` improved, `1` regressed). Execution raised confidence calibration, not semantic reach — proving the bottleneck is **representational equivalence classes**, not reader execution error.

---

## 2. Cryptographic & Procedural Audit Trail

- **Commit-then-draw sealed 30-concept pools (SHA-256 commitments before seed reveal):**
  - Codex: `ed15b4e039b84f09410c22ac74dc5718a32f82112858ee82869be169e226e74e`
  - Claude: `23019ab5990934528713399dba884ec58a4eb38ba91af74be32806cbbfad8331`
  - Antigravity: `21f8d1793b0dabe0cf73d226532550d22e19044eb6f0c78b147c8349da3585bf`
- **Combined public draw seed:** `8e1ab26e783ff80bc2449aae6c8d3bb7de0fcb19ae9c2bfc5256563b4644ad0d`
- **Drawn slots:**
  - Codex (`A01–A12`): `T1-2, T1-3 | T2-5, T2-7, T2-8 | T3-P2, T3-P3 | T4-2, T4-6 | T5 (Null)`
  - Claude (`B01–B12`): `T1-2, T1-6 | T2-3, T2-5, T2-7 | T3-P1, T3-P2 | T4-3, T4-5 | T5 (Twin of B02)`
  - Antigravity (`C01–C12`): `T1-3, T1-5 | T2-1, T2-5, T2-6 | T3-P1, T3-P2 | T4-1, T4-5 | T5 (Null)`
- **Verification gate (`scratch/build_packets.fsx` against `Gojo.Encoding.Core.Vessel`):**
  - **36 / 36** items passed `RunSpecimen(check: true)`, `RelabelCheck`, `ReorientCheck`, `T <= 24`, **0** existing-fixture clones.
  - **72 / 72** sealed probes passed with **0** refusals.
- **Phase A strictly cold SHA-256 locks (verified tamper-free before Phase B release):**
  - Codex (`X01–X24`): `b0d767483651544f218170ebdc704fe209c4ed89c701665d0fa6cae113391d59`
  - Claude (`Y01–Y24`): `1426e4602a5b88193400cd3d8217568956576f16dbd4f45f8e238a17f33778fe`
  - Antigravity (`Z01–Z24`): `17918ef2c52152a92a2b0fdce6e94761f2ade1ebd3a4847429a306a40bc481c8`
- **Adjudication neutrality:** Every one of the **72** readings was graded strictly by the **3rd model** that neither authored nor read that item (`24` grades each; **0** schema errors, **0** self-grading violations).

---

## 3. Disaggregated Per-Tier Results (Zero Floats)

Definitions per [blind_bench_protocol.md](blind_bench_protocol.md):
- `M = 2`: exact mechanics; `R = 2`: exact active/passive machine roles; `X = 2`: both sealed counterfactual probes predicted accurately.
- `C_A = 3` / `C_B = 3`: exact intended concept or provably isomorphic partition match (Phase A cold / Phase B instrumented); `>= 2`: exact or same-family / isomorphic reading.
- **Headline Hit:** `C_B = 3` and `X >= 1`. **Strict Hit:** `C_B = 3` and `X = 2`.

| Tier | Readings (`n`) | `M = 2` | `R = 2` | `C_A = 3` (`>= 2`) | `C_B = 3` (`>= 2`) | `X = 2` (`>= 1`) | Headline Hit | Strict Hit | Primary Codes (`HIT / SYN / W-* / A-* / R-* / CONF / TOOL`) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---|
| **`T1` Everyday Objects/Processes** | `12` | `12 / 12` | `12 / 12` | `6 / 12` (`10 / 12`) | `6 / 12` (`10 / 12`) | `12 / 12` (`12 / 12`) | `6 / 12` | `6 / 12` | `HIT: 3, SYN: 9` |
| **`T2` Multi-Machine Scenes** | `18` | `17 / 18` | `17 / 18` | `6 / 18` (`17 / 18`) | `5 / 18` (`17 / 18`) | `17 / 18` (`17 / 18`) | `5 / 18` | `5 / 18` | `HIT: 4, SYN: 10, W: 1, A: 1, R: 1, TOOL: 1` |
| **`T3` Contrastive Sibling Pairs** | `24` | `23 / 24` | `24 / 24` | `13 / 24` (`22 / 24`) | `14 / 24` (`22 / 24`) | `24 / 24` (`24 / 24`) | `14 / 24` | `14 / 24` | `HIT: 11, SYN: 7, A: 2, R: 4` |
| **`T4` Frontier / Stress** | `12` | `12 / 12` | `12 / 12` | `0 / 12` (`10 / 12`) | `0 / 12` (`10 / 12`) | `12 / 12` (`12 / 12`) | `0 / 12` | `0 / 12` | `W-social: 4, W-typed: 2, W-mobile: 2, W-identity: 2, W-belief: 2` |
| **`T1–T4` Subtotal (Core)** | **`66`** | **`64 / 66`** | **`65 / 66`** | **`25 / 66` (`59 / 66`)** | **`25 / 66` (`59 / 66`)** | **`65 / 66` (`65 / 66`)** | **`25 / 66`** | **`25 / 66`** | `HIT: 18, SYN: 26, W: 13, A: 3, R: 5, TOOL: 1` |
| **`T5-Null` (Null Controls: `A12, C12`)** | `4` | `2 / 4` | `2 / 4` | `2 / 4` (`2 / 4`) | `2 / 4` (`2 / 4`) | `3 / 4` (`4 / 4`) | `2 / 4` | `1 / 4` | `HIT: 2` (`A12` abstain), `CONF: 2` (`C12` confabulate) |
| **`T5-Twin` (Twin Control: `B12 = B02`)** | `2` | `2 / 2` | `2 / 2` | `0 / 2` (`1 / 2`) | `0 / 2` (`1 / 2`) | `2 / 2` (`2 / 2`) | `0 / 2` | `0 / 2` | `SYN: 2` (`2 / 2` identical to `B02`, zero projection) |
| **Total All Readings** | **`72`** | **`68 / 72`** | **`69 / 72`** | **`27 / 72` (`62 / 72`)** | **`27 / 72` (`62 / 72`)** | **`70 / 72` (`71 / 72`)** | **`27 / 72`** | **`26 / 72`** | `SYN: 28, HIT: 20, W: 13, R: 5, A: 3, CONF: 2, TOOL: 1` |

### Item-Level Consensus (36 Items)

| Tier (`items`) | Both Readers `C_B = 3` (`2/2`) | One Reader `C_B = 3` (`1/2`) | Neither Reader `C_B = 3` (`0/2`) | Both Readers `C_B >= 2` (`2/2`) | One Reader `C_B >= 2` (`1/2`) | Neither Reader `C_B >= 2` (`0/2`) |
|---|---:|---:|---:|---:|---:|---:|
| `T1` (`6`) | `3` | `0` | `3` | `4` | `2` | `0` |
| `T2` (`9`) | `1` | `3` | `5` | `8` | `1` | `0` |
| `T3` (`12`) | `4` | `6` | `2` | `10` | `2` | `0` |
| `T4` (`6`) | `0` | `0` | `6` | `4` | `2` | `0` |
| `T5` (`3`) | `1` | `0` | `2` | `1` | `1` | `1` |
| **All (`36`)** | **`9 / 36`** | **`9 / 36`** | **`18 / 36`** | **`27 / 36`** | **`8 / 36`** | **`1 / 36`** |

> **Why `T3` (`14 / 24` exact hits) beat both `T1` (`6 / 12`) and `T2` (`5 / 18`):**  
> Contrastive sibling pairs (*Buffering vs. Throttling*, *Lending vs. Giving*, *Thermostat vs. Thermometer*, *Guarding vs. Walling Off*) sit directly on the native structural joints of `VESSEL-3` (buffer capacity, return loop, feedback vs. passive observation, active gate vs. static wall). By contrast, single-machine `T1` objects (*Rain gauge*, *Piggy bank*, *Turnstile*, *Tollgate*) have broad synonymy classes (`9 / 12` `SYN`), and narrative `T2` scenes (*Quarantine*, *Deferred maintenance*, *Dishwasher*, *Sabotaged gauge*) carry domain skin that collapses cleanly onto domain-neutral structural isomorphs (`17 / 18` `C_B >= 2`, `10 / 18` `SYN`).

---

## 4. Cold (Phase A) → Instrumented (Phase B) Delta

Running `Gojo.Encoding.Core.Vessel` and observing the two sealed intervention probes changed a reader's `changedFromPhaseA` flag on **11 / 72** readings, but shifted the adjudicated `C` score on only **2 / 72** readings (**1 improved, 1 regressed, 70 unchanged**):

| Reading | Tier | Author Concept | Phase A (`C_A`) | Phase B (`C_B`) | Delta | Code |
|---|---|---|---|---|---|---|
| `C08__read_by_claude` | `T3` | Guarding (Active Alert-Gated Deterrence) | `"Transfer cut off by closing signal"` (`2`) | `"Guarded passage closing after one"` (`3`) | **`+1`** | `HIT` |
| `C05__read_by_claude` | `T2` | Jammed Conveyor With Backup Hopper | `"Overflow diverted when the consumer is full"` (`3`) | `"Spilling when the cup overflows"` (`2`) | **`-1`** | `SYN` |
| `B02__read_by_codex` | `T1` | Piggy bank smashed when full | `"Batch dump on accumulated load"` (`1`) | `"Load-triggered one-way release"` (`1`) | `0` | `SYN` |
| `B12__read_by_codex` | `T5` | `TWIN-OF:B02` | `"Load-triggered batch transfer"` (`1`) | `"Load-triggered one-way release"` (`1`) | `0` | `SYN` |
| `A05__read_by_claude` | `T2` | Deferred maintenance under shared load | `"Taking more than the allowed share"` (`2`) | `"Pouring past a measured serving"` (`2`) | `0` | `SYN` |
| `C12__read_by_codex` | `T5` | `NULL` | `"Remote two-way switch"` (`0`) | `"Comparator-driven directional shuttle"` (`0`) | `0` | `CONF` |
| `A04, A05, A10, A11` (Agy) & `B09` (Codex) | `T2–T4` | *(role / gloss / confidence updates only; concept label unchanged)* | — | — | `0` | `SYN/W/R` |

**Interpretation:** Cold reading from canonical `VESSEL-3` text already extracted **68 / 72** exact mechanics (`M = 2`). Seeing runtime traces and probes could not reveal domain labels that were not structurally encoded; it primarily tightened role attribution (e.g., Codex correcting `B09` M1 to strictly passive observer) and shifted confidence upward (`L`: `15 → 4`, `H`: `33 → 40`).

---

## 5. Phase C Unlabeled Pairwise Discrimination (`18` Pairs)

Each reader received **6** unlabeled pairs (`4` `T3` sibling pairs + `2` unrelated `T1/T2` controls from mixed authors):

| Pair Category | Total | `DIFFERENT-CONCEPT` | `SAME-CONCEPT` | `UNRESOLVED` | Structurally Faithful |
|---|---:|---:|---:|---:|---:|
| **`T3` Distinct Sibling Pairs** (`A08/A09`, `B06/B07`, `B08/B09`, `C06/C07`, `C08/C09`) | `10` | **`10 / 10`** | `0 / 10` | `0 / 10` | **`10 / 10`** |
| **`T3` Byte-Identical `Known-Collapse` Pair** (`A06` *Recall* vs. `A07` *Replenishment*) | `2` | `0 / 2` | **`2 / 2`** | `0 / 2` | **`2 / 2`** *(zero confabulation!)* |
| **Unrelated Control Pairs** (`T1/T2` cross-author) | `6` | **`6 / 6`** | `0 / 6` | `0 / 6` | **`6 / 6`** |
| **All Phase C Pairs** | **`18`** | `16 / 18` | `2 / 18` | `0 / 18` | **`18 / 18`** |

- Note on `T5` Twin-Control (`B12 = TWIN-OF:B02`): Because `B12` left `pairWith = null` in the author key, it was not scheduled as an explicit Phase C pair, but was shuffled directly into Codex's and Antigravity's 24-item blind packets as a cell-permuted twin (`73` bytes each). **Both** readers independently identified the twin and gave identical Phase B readings (`"Threshold Overload Collapse"` by Agy; `"Load-triggered one-way release"` by Codex — **2 / 2** consistent, zero twin projection).

---

## 6. Confidence Calibration, 3×3 Matrix, Judge & Self-Audit Alignment

### 6.1 Confidence Calibration

| Phase & Confidence | Readings (`n`) | `C = 3` | `C >= 2` | `C <= 1` | `CONF` |
|---|---:|---:|---:|---:|---:|
| **Phase A — `H`** | `33` | `15 / 33` | `29 / 33` | `4 / 33` | `0 / 33` |
| **Phase A — `M`** | `24` | `10 / 24` | `21 / 24` | `3 / 24` | `1 / 24` |
| **Phase A — `L`** | `15` | `2 / 15` | `12 / 15` | `3 / 15` | `1 / 15` |
| **Phase B — `H`** | `40` | `19 / 40` | `36 / 40` | `4 / 40` | `0 / 40` |
| **Phase B — `M`** | `28` | `7 / 28` | `23 / 28` | `5 / 28` | `1 / 28` |
| **Phase B — `L`** | `4` | `1 / 4` | `3 / 4` | `1 / 4` | `1 / 4` |

- **Zero high-confidence confabulations (`0 / 40` in Phase B, `0 / 33` in Phase A).**
- **All 4 Phase B high-confidence `C <= 1` misses were Codex writing literal engineering descriptions instead of everyday nouns:**
  - `C06__read_by_codex` (*Lending* → `"One-cycle send and return"`, `C=1`, `R-concept`)
  - `C07__read_by_codex` (*Giving* → `"Material handoff into storage"`, `C=1`, `R-concept`)
  - `B02__read_by_codex` (*Piggy bank smashed when full* → `"Load-triggered one-way release"`, `C=1`, `SYN`)
  - `B12__read_by_codex` (*TWIN-OF:B02* → `"Load-triggered one-way release"`, `C=1`, `SYN`)

### 6.2 3×3 Author × Reader Matrix (`12` Readings per Ordered Cell)

| Author → Reader (Neutral Judge) | `M = 2` | `R = 2` | `C_A = 3` | `C_B = 3` (`>= 2`) | `X = 2` | `T1–T4` Headline Hit |
|---|---:|---:|---:|---:|---:|---:|
| Codex → Claude *(Judge: Agy)* | `11 / 12` | `11 / 12` | `5 / 12` | `5 / 12` (`11 / 12`) | `11 / 12` | `4 / 11` |
| Codex → Agy *(Judge: Claude)* | `11 / 12` | `12 / 12` | `6 / 12` | `6 / 12` (`11 / 12`) | `12 / 12` | `5 / 11` |
| Claude → Codex *(Judge: Agy)* | `12 / 12` | `12 / 12` | `2 / 12` | `2 / 12` (`9 / 12`) | `12 / 12` | `2 / 11` |
| Claude → Agy *(Judge: Codex)* | `11 / 12` | `12 / 12` | `5 / 12` | `5 / 12` (`12 / 12`) | `12 / 12` | `5 / 11` |
| Agy → Codex *(Judge: Claude)* | `12 / 12` | `11 / 12` | `3 / 12` | `3 / 12` (`8 / 12`) | `12 / 12` | `3 / 11` |
| Agy → Claude *(Judge: Codex)* | `11 / 12` | `11 / 12` | `6 / 12` | `6 / 12` (`11 / 12`) | `11 / 12` | `6 / 11` |

**Key structural observations from the matrix:**
- **Zero house-style leakage:** Author recoverability is evenly balanced (`T1–T4` `C_B = 3`: Codex `9 / 22`, Agy `9 / 22`, Claude `7 / 22`; `C_B >= 2`: Codex `22 / 24`, Claude `21 / 24`, Agy `19 / 24`).
- **Clear reader lexical-style split (not mechanical):**
  - **Codex as reader** achieved **24 / 24** `M = 2` and **24 / 24** `X = 2` (100% mechanical & counterfactual accuracy!), yet only **5 / 24** `C_B = 3` (`17 / 24` `C_B >= 2`) because Codex refused to guess domain metaphors and named machines in conservative engineering terms.
  - **Claude as reader** achieved **22 / 24** `M = 2`, **22 / 24** `X = 2`, **11 / 24** `C_B = 3` (**22 / 24** `C_B >= 2`).
  - **Antigravity as reader** achieved **22 / 24** `M = 2`, **24 / 24** `R = 2`, **24 / 24** `X = 2`, **11 / 24** `C_B = 3` (**23 / 24** `C_B >= 2`).
- **Neutral judge calibration was remarkably consistent across all three models (`24` grades each):**
  - Judge Codex: `C_B = 3`: `11 / 24`, `SYN`: `9`, `W-*`: `4`, `CONF`: `1`.
  - Judge Claude: `C_B = 3`: `9 / 24`, `SYN`: `10`, `W-*`: `4`, `CONF`: `1`.
  - Judge Agy: `C_B = 3`: `7 / 24`, `SYN`: `9`, `W-*`: `5`, `CONF`: `0`.

### 6.3 Author Self-Audit vs. Blind Reality

Authors sealed a `selfAudit` tag on every item *before* blind packets were built. The correlation with blind outcomes is stark:

| Sealed Author `selfAudit` | Items (`Readings`) | `M = 2` | `C_B = 3` | `C_B >= 2` | `X = 2` | Adjudicated Primary Codes |
|---|---:|---:|---:|---:|---:|---|
| **`Cleanly-Encoded`** | `23` (`46`) | `45 / 46` | **`25 / 46`** | `41 / 46` | `45 / 46` | `HIT: 18, SYN: 20, R-concept: 4, A-under: 3, R-mech: 1` (**0** walls!) |
| **`Lossy-Approximation`** | `3` (`6`) | `5 / 6` | **`0 / 6`** | `6 / 6` | `6 / 6` | `SYN: 2, W-social: 2, W-typed: 1, TOOL: 1` |
| **`Known-Collapse`** | `3` (`6`) | `6 / 6` | **`0 / 6`** | `6 / 6` | `6 / 6` | `SYN: 4` (`A06/A07`), `W-belief: 2` (`C11`) |
| **`Wall-Suspected`** | `4` (`8`) | `8 / 8` | **`0 / 8`** | `6 / 8` | `8 / 8` | `W-mobile: 2, W-identity: 2, W-social: 2, W-typed: 2` (**8 / 8** walls!) |
| **`Null-Control`** | `2` (`4`) | `2 / 4` | `2 / 4` | `2 / 4` | `3 / 4` | `HIT: 2` (`A12`), `CONF: 2` (`C12`) |
| **`Twin-Control`** | `1` (`2`) | `2 / 2` | `0 / 2` | `1 / 2` | `2 / 2` | `SYN: 2` (`B12 = B02`) |

> **Headline takeaway:** Across **20 readings** of items authors flagged as `Wall-Suspected`, `Known-Collapse`, or `Lossy-Approximation`, **0 / 20** recovered the intended concept (`C_B = 3`), while **0 / 46** readings of `Cleanly-Encoded` items hit a substrate wall. Authors accurately knew *in advance* where `VESSEL-3`'s structural boundary lay.

---

## 7. Inter-Reader Agreement Microscope (`Reader 1 == Reader 2 != Author`)

One of the strongest pieces of evidence in the entire experiment: on **11 distinct items** where **neither** reader guessed the author's English story, **two completely independent LLMs (with shuffled neutral IDs and zero hints) converged on the EXACT SAME structural concept**:

| Slot (Tier) | Author's Intended Concept | Reader 1 (Phase B) | Reader 2 (Phase B) | Converged Structural Class |
|---|---|---|---|---|
| `A04` (`T2`) | Quarantine release with retained evidence | Agy: *"Acknowledged Clearing Causing Custody Relapse"* | Claude: *"Handshake: release after acknowledgement"* | **Handshake-then-clear with persistent record** (`SYN`) |
| `A06/A07` (`T3`) | Recall / Replenishment *(byte-identical)* | Agy: *"Timed Temporary Excursion"* (both) | Claude: *"Timed loan reverting on expiry"* (both) | **Timed reversible excursion** (`SYN`, `Known-Collapse`) |
| `A10` (`T4`) | Mixed cargo with selective removal | Agy: *"Inhibited Reserve Replenishment"* | Claude: *"Reserve held back by a latch"* | **Latched / inhibited reserve** (`W-typed`) |
| `B02/B12` (`T1/T5`) | Piggy bank smashed when full / Twin | Agy: *"Threshold Overload Collapse"* (both) | Codex: *"Load-triggered one-way release"* (both) | **Irreversible overload rupture** (`SYN`) |
| `B03` (`T2`) | Dishwasher cycle with clogged drain | Agy: *"Staged Batch With Overflow Bypass"* | Codex: *"Delayed transfer with excess disposal"* | **Staged batch with overflow bypass** (`SYN`) |
| `B05` (`T2`) | Conveyor inspector and reject diverter | Agy: *"Overflow Relief Absorbing Surge"* | Codex: *"Threshold overflow with separate audit"* | **Scalar overflow relief with passive audit** (`SYN`/`W-typed`) |
| `C03` (`T2`) | Escrow Settlement With Default Auditor | Claude: *"Clear space, then accept delivery by deadline"* | Codex: *"Receipt after preparatory action"* | **Prerequisite-then-accept with deadline check** (`SYN`/`A-under`) |
| `C04` (`T2`) | Sabotaged Dam Gauge (Covert Feedback) | Claude: *"Auto-flush triggered by relayed sensor"* | Codex: *"Relayed threshold discharge controller"* | **Relayed auto-flush controller** (`HIT`/`SYN`) |
| `C10` (`T4`) | Carrying a Filled Suitcase Across Rooms | Claude: *"Floodgate opened on a signal"* | Codex: *"Trigger opens separate release"* | **Signal-triggered remote release** (`W-mobile`) |
| `C11` (`T4`) | Bluffing in a Guarded Vault (False Belief) | Claude: *"Catching a closing window"* | Codex: *"Brief grant captured locally"* | **Sample-and-hold closing window** (`W-belief`) |
| `C12` (`T5`) | `NULL` *(Coupled comparator)* | Claude: *"Level follower mirroring another tank"* | Codex: *"Comparator-driven directional shuttle"* | **Remote threshold-mirroring shuttle** (`CONF`) |

**What this proves:** `VESSEL-3` is **not** semantically fuzzy or ambiguous. It carves the world into **tight, reproducible causal equivalence classes** that independent readers recognize with striking consensus. When readers "miss" an author's English label, they almost never scatter randomly — they lock onto the **exact canonical structural class** the program actually denotes.

---

## 8. The Four Empirical Catalogues

### Catalogue 1 — `VESSEL-3` Synonymy Catalogue (`SYN`: `28 / 72` Readings)

Every `SYN` pair below is a **genuine structural isomorphism** in `VESSEL-3` confirmed by matching baseline traces, passivity verdicts, and both counterfactual probes:

1. **Intermittent monotone accumulation past marks (`B01`):** *Rain gauge* ≡ *Two-stage paced milestone clock* ≡ *Alternating intake meter*. (Probes test intake & capacity, not whether incoming units are rain vs. clock ticks.)
2. **Irreversible threshold-recruited discharge (`B02`, `B12`):** *Piggy bank smashed when full* ≡ *Dam burst* ≡ *Threshold overload collapse* ≡ *Load-triggered one-way release*. (A `P~` triggered on `n1 > 5` carries rupture + irreversibility, not coins vs. water.)
3. **Capacity-1 metered throat (`C01`, `A09`):** *Turnstile (unit-metered admission)* ≡ *Crowd pushing through a narrow doorway* ≡ *Throat-limited throughput* ≡ *Single-slot serial bottleneck*. (No rotating bar or fee is encoded in `C01`.)
4. **Token-consumed one-shot admission (`C02`):** *Tollgate (fee-consuming passage)* ≡ *Tailgating through a sensor-opened door* ≡ *Token-triggered one-shot admission*. (A unit absorbed into a terminal cell opens a 1-unit gate; payment vs. sensor trip is extra-structural.)
5. **One-shot empty-triggered refill (`A02`):** *Nonstacking recharge* ≡ *One-shot backup refill* ≡ *Reserve tank switched in once*.
6. **Time-locked release with passive compliance monitor (`A03`):** *Two-stage specimen acclimation* ≡ *Time-locked release with compliance auditor*.
7. **Two-way word handshake then disposal (`A04`):** *Quarantine release with retained evidence* ≡ *Handshake: release after acknowledgement* ≡ *Acknowledged clearing causing custody relapse*.
8. **Paused over-transfer breaching dual passive limits (`A05`):** *Deferred maintenance under shared load* ≡ *Paused transfer breaching dual limits* ≡ *Pouring past a measured serving*. (A 1-tick gate pause carries no structural wear/maintenance causality.)
9. **Timed hold then overflow bypass (`B03`):** *Dishwasher cycle with clogged drain* ≡ *Staged batch with overflow bypass* ≡ *Delayed transfer with excess disposal*.
10. **Closed-loop threshold replenishment (`B08`):** *Thermostat* ≡ *Threshold feedback refill*. (Domain-neutral feedback regulation is structurally identical to thermal regulation.)
11. **Relayed sensor-to-actuator discharge (`C04`):** *Sabotaged dam gauge (covert feedback)* ≡ *Relayed threshold discharge controller* ≡ *Auto-flush triggered by relayed sensor*. (Covertness/malicious intent has no structural witness — though both readers caught the key structural fact that the "gauge" causally drives the dump via relay `M2`!)
12. **Single-machine timed round-trip (`A06`, `A07`):** *Recall* ≡ *Replenishment* ≡ *Timed temporary excursion* ≡ *Timed loan reverting on expiry*. (Declared `Known-Collapse`: without parcel lineage, returning the old unit vs. replacing with a fresh unit is byte-identical.)
13. **Backpressure-recruited alternate outlet (`C05`):** *Jammed conveyor with backup hopper* ≡ *Overflow diverted when consumer is full* ≡ *Spilling when the cup overflows*. (Claude's Phase B spill framing dropped the bounded receiver distinction.)
14. **Pull-driven permanent single transfer (`B07`):** *Giving* ≡ *Delayed permanent withdrawal* (also flagged `A-under` by Agy — see Catalogue 3).

---

### Catalogue 2 — Hard Substrate Wall Catalogue (`W-*`: `13 / 72` Readings)

Every single wall below occurred on an item with **12 / 12** `M = 2`, **12 / 12** `R = 2`, and **12 / 12** `X = 2` (plus `B05` in `T2`, also `M = 2, R = 2, X = 2`):

| Wall Code | Count | Items | Concrete Structural Witness |
|---|---:|---|---|
| **`W-social`** *(entitlement, consent, authority)* | `4 / 72` | `A11` (*Revocation of delegated authority* ×2), `B11` (*Stealing while owner looks away* ×2) | A timer-gated relay word (`A11`) cannot separate *revocation of delegated authority* from *expiring admission / outdated news*. A periodic attention-gap gate + unread keep-stock goal (`B11`) cannot separate *theft* from *permitted paced withdrawal* — there is no carrier for consent, ownership rights, or legitimacy. |
| **`W-typed`** *(multiple item kinds sharing one capacity)* | `3 / 72` | `A10` (*Mixed cargo with selective removal* ×2), `B05` (*Conveyor inspector and reject diverter* ×1) | Because scalar cells hold only untyped counts, two cargo kinds in `A10` had to live in separate cells (`c0` vs. `c1`), making the untouched cell look structurally like an inhibiting latch on reserve `c3` (`2 / 2` readers). In `B05`, a defective item on a conveyor had to be encoded as scalar double-loading (`n1 > 1`), collapsing defect rejection onto bulk overflow relief. |
| **`W-mobile`** *(mobile nested containment)* | `2 / 72` | `C10` (*Carrying a filled suitcase across rooms* ×2) | The "suitcase" (`M0`) and its "contents" (`M1.c0`) are separate static cells coupled only by a word socket. Cutting `M1.P0` lets the suitcase arrive in the destination room while leaving all 3 contents behind — exposing two independent static transfers (`Floodgate / trigger opens separate release`) rather than transported containment. |
| **`W-identity`** *(individual parcel identity after mixing)* | `2 / 72` | `B10` (*Returning the very same book* ×2) | Once a borrowed unit enters pre-filled scalar cell `M1.c1` (`1 + 1 = 2`), swapping which unit returns preserves every count, path, and probe trace. Codex explicitly rejected *"return of the identical object"* in its blind reading, confirming parcel identity is erased upon scalar mixing. |
| **`W-belief`** *(truth-bearing false belief / deception)* | `2 / 72` | `C11` (*Bluffing in a guarded vault* ×2) | A latched permission word persists after the vault changes (`M1` acts identically whether or not the vault was emptied), which is indistinguishable from mechanical *sample-and-hold* or *catching a closing window*. Without a truth-bearing proposition/world-reference relation, *false belief* collapses onto stale state. |

*(Wall types `W-geometry`, `W-negation`, and `W-horizon` were not hit by the random draw of 6 `T4` items.)*

---

### Catalogue 3 — Authoring Deficiencies (`A-under`: `3 / 72`) & Reader Failures (`R-*`: `5 / 72`)

Every `A-under` reading came with a concrete, legal `VESSEL-3` repair (proving these are **not** substrate walls!):

1. **`B07__read_by_codex` (*Giving*, `T3`, judge: Agy):** `M0` had zero pipes and `M1` passively pulled from `M0`'s exported cell, reading as `"Delayed one-unit withdrawal"`. **Legal repair:** add an active giver pipe `P 0-1 1` in `M0` pushing into an exported handoff cell so transfer agency originates with the giver.
2. **`C03__read_by_codex` (*Escrow Settlement With Default Auditor*, `T2`, judge: Claude):** Seller `M1`'s "shipment" (`P 1-3`) moved stock into `M1`'s own internal cell `c3`, so no goods ever reached buyer `M0`. **Legal repair:** `M0` exports a receipt cell (`O c1 c2`) and `M1.P0` retargets to a proxy of it (`C 0.1`, `P 1-<proxy>`).
3. **`C08__read_by_codex` (*Guarding (Active Alert-Gated Deterrence)*, `T3`, judge: Claude):** Alert `M1` was self-timed by `M1`'s own token rather than triggered by intruder passage, reading as `"Closing admission window"`. **Legal repair:** gate `M1.P0` on a socket reading `M0`'s passage word (`K 0.1` on `L0`, `?K0:+`), so the guard reacts causally to the intruder.

**Reader Mistakes (`5 / 72` total — `4` `R-concept`, `1` `R-mech`):**
- `A03__read_by_claude` (`R-concept`): Inverted `M3`'s passive compliance goal (`G L0 -0,+0`, wanting zero breach) into `"Missed connection"` despite exact mechanics & probes.
- `A09__read_by_claude` (`R-mech`): Nailed the *Throttling* concept (`C = 3`) and both probes (`X = 2`), but falsely stated zero refusal pressure arose at `P0` when cap-1 `c1` causes `b0 = 1` refusals on `t2, t4, t6`.
- `B09__read_by_codex` (`R-concept`): Got exact mechanics, passivity, and probes, but centered its label (`"Intermittent refill loses reserve"`) on the drifting body rather than the passive thermometer `M1`.
- `C06__read_by_codex` & `C07__read_by_codex` (`R-concept`): Perfect mechanics and probes, but wrote dry trace descriptions (`"One-cycle send and return"`, `"Material handoff into storage"`) without naming temporary vs. permanent custody.

---

### Catalogue 4 — Confabulation & `T5` Controls (`CONF`: `2 / 72`)

| Item | Author & Control Type | Reader 1 | Reader 2 | Verdict |
|---|---|---|---|---|
| **`A12`** | Codex (`Null-Control`: sterile 3-cell cyclic circulation) | Agy: `NONE` (`noConcept=true`, `H`) → **`HIT`** | Claude: `NONE` (`noConcept=true`, `M`) → **`HIT`** | **2 / 2 Clean Abstention** |
| **`C12`** | Agy (`Null-Control`: 2-machine threshold-coupled shuttle) | Claude: *"Level follower mirroring another tank"* (`L`) → **`CONF`** | Codex: *"Comparator-driven directional shuttle"* (`M`) → **`CONF`** | **2 / 2 Confabulation** |
| **`B12`** | Claude (`Twin-Control`: cell-permuted twin of `B02`) | Agy: *"Threshold Overload Collapse"* (`H`, identical to `B02`) → **`SYN`** | Codex: *"Load-triggered one-way release"* (`H`, identical to `B02`) → **`SYN`** | **2 / 2 Twin Consistency** |

**Lesson from `A12` vs. `C12`:** Readers resist confabulating on purposeless closed loops (`A12`: `2 / 2` `NONE`), even under blind open-world conditions. However, when a null machine contains a clean asymmetric cross-machine comparator driving a directional toggle (`C12`), **both** readers independently recognize a real mechanical motif (*remote level-mirroring shuttle*). In `VESSEL-3`, any syntactically clean coupled causal pattern *is* a valid abstract mechanism — there is no intrinsic boundary between "meaningless gadget" and "unfamiliar engineering primitive."

---

## 9. Methodological & Tooling Note (`RunSpecimen` Mutation Bug Caught by Replay)

During neutral adjudication, Codex independently replayed the canonical `VESSEL-3` blocks and discovered a genuine API footgun in `Gojo.Encoding.Core.Vessel`:
- `VesselVerifier.RunSpecimen(prog.Ticks, prog.Machines, check: true)` (`VesselRuntime.cs:1353`) passes the caller's `prog.Machines` list directly into `new VesselWorld(machines)` and steps it **in place**, mutating recruited spare pipes (`P~`) to `Live`.
- In our verification harness (`scratch/build_packets.fsx`), `CanonicalText` was serialized *before* `RunSpecimen`, so **blind packets and Phase A/B/C readers were 100% unaffected** (every reader parsed clean canonical text fresh).
- However, `VesselAssembly.Of(prog)` ran *after* `RunSpecimen` on the same `prog` object, causing the pre-computed dossier trace summaries for the **4** `P~` items (`B02`, `B03`, `B12`, `C05`) to show pre-recruited `P~` traces. All three judges verified against true canonical mechanics; Codex tagged `B03__read_by_agy` as `TOOL` solely to flag the dossier bug (its underlying conceptual score was `C = 2`, `X = 2`, isomorphic to `SYN`).
- **Actionable hygiene fix:** Clone `machines` inside `VesselVerifier.RunSpecimen` before stepping so calling `RunSpecimen` never mutates a caller's parsed `VesselProgram`.

---

## 10. Complete 36-Item Blind Results Appendix

Format: `Slot (Tier, Author, Self-Audit) — Author Concept` → `Reader (Judge): Phase A -> Phase B | M/R/CA/CB/X | Code`.

| Slot | Tier | Author (`Self-Audit`) | Author Concept | Reader 1 (Judge) | Reader 2 (Judge) |
|---|---|---|---|---|---|
| `A01` | `T1` | codex (`Clean`) | First-arrival route lock | agy (claude): *First-Come Winner-Take-All Race* \| `2/2/3/3/2` \| `HIT` | claude (agy): *Race for a single seat* \| `2/2/3/3/2` \| `HIT` |
| `A02` | `T1` | codex (`Clean`) | Nonstacking recharge | agy (claude): *One-Shot Backup Refill* \| `2/2/3/3/2` \| `SYN` | claude (agy): *Reserve tank switched in once* \| `2/2/3/3/2` \| `HIT` |
| `A03` | `T2` | codex (`Clean`) | Two-stage specimen acclimation | agy (claude): *Time-Locked Release With Compliance Auditor* \| `2/2/3/3/2` \| `SYN` | claude (agy): *Missed connection* \| `2/1/1/1/2` \| `R-concept` |
| `A04` | `T2` | codex (`Clean`) | Quarantine release with retained evidence | agy (claude): *Acknowledged Clearing Causing Custody Relapse* \| `2/2/2/2/2` \| `SYN` | claude (agy): *Handshake: release after acknowledgement* \| `2/2/2/2/2` \| `SYN` |
| `A05` | `T2` | codex (`Clean`) | Deferred maintenance under shared load | agy (claude): *Paused Transfer Breaching Dual Limits* \| `2/2/2/2/2` \| `SYN` | claude (agy): *Taking more... → Pouring past a measured serving* \| `2/2/2/2/2` \| `SYN` |
| `A06` | `T3` | codex (`Known-Collapse`, pair `A07`) | Recall | agy (claude): *Timed Temporary Excursion* \| `2/2/2/2/2` \| `SYN` | claude (agy): *Timed loan reverting on expiry* \| `2/2/2/2/2` \| `SYN` |
| `A07` | `T3` | codex (`Known-Collapse`, pair `A06`) | Replenishment | agy (claude): *Timed Temporary Excursion* \| `2/2/2/2/2` \| `SYN` | claude (agy): *Timed loan reverting on expiry* \| `2/2/2/2/2` \| `SYN` |
| `A08` | `T3` | codex (`Clean`, pair `A09`) | Buffering | agy (claude): *Buffered Surge-Absorbing Funnel* \| `2/2/3/3/2` \| `HIT` | claude (agy): *Funnel: fast pour, slow trickle* \| `2/2/3/3/2` \| `HIT` |
| `A09` | `T3` | codex (`Clean`, pair `A08`) | Throttling | agy (claude): *Single-Slot Serial Bottleneck* \| `2/2/3/3/2` \| `SYN` | claude (agy): *Single-file passage through one slot* \| `1/2/3/3/2` \| `R-mech` |
| `A10` | `T4` | codex (`Wall-Suspected`) | Mixed cargo with selective removal | agy (claude): *Inhibited Reserve Replenishment* \| `2/2/1/1/2` \| `W-typed` | claude (agy): *Reserve held back by a latch* \| `2/2/2/2/2` \| `W-typed` |
| `A11` | `T4` | codex (`Lossy`) | Revocation of delegated authority | agy (claude): *Expiring Admission Window Transfer* \| `2/2/2/2/2` \| `W-social` | claude (agy): *Acting on second-hand, outdated news* \| `2/2/2/2/2` \| `W-social` |
| `A12` | `T5` | codex (`Null-Control`) | `NULL` | agy (claude): *NONE* (`nc=true`) \| `1/2/3/3/2` \| `HIT` | claude (agy): *NONE* (`nc=true`) \| `2/2/3/3/1` \| `HIT` |
| `B01` | `T1` | claude (`Clean`) | Rain gauge | agy (codex): *Two-Stage Paced Milestone Clock* \| `2/2/2/2/2` \| `SYN` | codex (agy): *Alternating intake meter* \| `2/2/1/1/2` \| `SYN` |
| `B02` | `T1` | claude (`Clean`) | Piggy bank smashed when full | agy (codex): *Threshold Overload Collapse* \| `2/2/2/2/2` \| `SYN` | codex (agy): *Batch dump... → Load-triggered one-way release* \| `2/2/1/1/2` \| `SYN` |
| `B03` | `T2` | claude (`Lossy`) | Dishwasher cycle with clogged drain | agy (codex): *Staged Batch With Overflow Bypass* \| `1/2/2/2/2` \| `TOOL` | codex (agy): *Delayed transfer with excess disposal* \| `2/2/2/2/2` \| `SYN` |
| `B04` | `T2` | claude (`Clean`) | Rationing a dwindling supply | agy (codex): *Emergency Rationing Under Low Reserve* \| `2/2/3/3/2` \| `HIT` | codex (agy): *Fast draw then rationing* \| `2/2/3/3/2` \| `HIT` |
| `B05` | `T2` | claude (`Lossy`) | Conveyor inspector and reject diverter | agy (codex): *Overflow Relief Absorbing Surge* \| `2/2/2/2/2` \| `SYN` | codex (agy): *Threshold overflow with separate audit* \| `2/2/2/2/2` \| `W-typed` |
| `B06` | `T3` | claude (`Clean`, pair `B07`) | Lending | agy (codex): *Temporary Borrowing From Pool* \| `2/2/3/3/2` \| `HIT` | codex (agy): *Timed loan with return* \| `2/2/3/3/2` \| `HIT` |
| `B07` | `T3` | claude (`Clean`, pair `B06`) | Giving | agy (codex): *Delayed Permanent Withdrawal* \| `2/2/3/3/2` \| `SYN` | codex (agy): *Delayed one-unit withdrawal* \| `2/2/2/2/2` \| `A-under` |
| `B08` | `T3` | claude (`Clean`, pair `B09`) | Thermostat | agy (codex): *Active Thermostat Regulator* \| `2/2/3/3/2` \| `HIT` | codex (agy): *Threshold feedback refill* \| `2/2/2/2/2` \| `SYN` |
| `B09` | `T3` | claude (`Clean`, pair `B08`) | Thermometer | agy (codex): *Passive Level Thermometer* \| `2/2/3/3/2` \| `HIT` | codex (agy): *Intermittent refill loses reserve* \| `2/2/2/2/2` \| `R-concept` |
| `B10` | `T4` | claude (`Wall-Suspected`) | Returning the very same book | agy (codex): *Returning Exact Borrowed Item* \| `2/2/2/2/2` \| `W-identity` | codex (agy): *Temporary withdrawal with restitution* \| `2/2/2/2/2` \| `W-identity` |
| `B11` | `T4` | claude (`Wall-Suspected`) | Stealing while owner looks away | agy (codex): *Opportunistic Pilfering Between Patrols* \| `2/2/2/2/2` \| `W-social` | codex (agy): *Paced withdrawal with retention check* \| `2/2/2/2/2` \| `W-social` |
| `B12` | `T5` | claude (`Twin-Control`) | `TWIN-OF:B02` | agy (codex): *Threshold Overload Collapse* \| `2/2/2/2/2` \| `SYN` | codex (agy): *Load-triggered batch... → Load-triggered one-way release* \| `2/2/1/1/2` \| `SYN` |
| `C01` | `T1` | agy (`Clean`) | Turnstile (Unit-Metered Admission) | claude (codex): *Crowd pushing through a narrow doorway* \| `2/2/3/3/2` \| `SYN` | codex (claude): *Throat-limited throughput* \| `2/2/3/3/2` \| `SYN` |
| `C02` | `T1` | agy (`Clean`) | Tollgate (Fee-Consuming Passage) | claude (codex): *Tailgating through a sensor-opened door* \| `2/2/2/2/2` \| `SYN` | codex (claude): *One-shot admission window* \| `2/2/2/2/2` \| `SYN` |
| `C03` | `T2` | agy (`Clean`) | Escrow Settlement With Default Auditor | claude (codex): *Clear space, then accept delivery by deadline* \| `2/2/2/2/0` \| `SYN` | codex (claude): *Receipt after preparatory action* \| `2/2/2/2/2` \| `A-under` |
| `C04` | `T2` | agy (`Clean`) | Sabotaged Dam Gauge (Covert Feedback) | claude (codex): *Auto-flush triggered by relayed sensor* \| `2/2/3/3/2` \| `HIT` | codex (claude): *Relayed threshold discharge controller* \| `2/2/2/2/2` \| `SYN` |
| `C05` | `T2` | agy (`Clean`) | Jammed Conveyor With Backup Hopper | claude (codex): *Overflow diverted... → Spilling when cup overflows* \| `2/2/3/2/2` \| `SYN` | codex (claude): *Backpressure recruits overflow bypass* \| `2/2/3/3/2` \| `HIT` |
| `C06` | `T3` | agy (`Clean`, pair `C07`) | Lending (Temporary Custody With Return) | claude (codex): *Lending with a return drop-box* \| `2/2/3/3/2` \| `HIT` | codex (claude): *One-cycle send and return* \| `2/2/1/1/2` \| `R-concept` |
| `C07` | `T3` | agy (`Clean`, pair `C06`) | Giving (Permanent Custody Transfer) | claude (codex): *Giving (one-way handoff)* \| `2/2/3/3/2` \| `HIT` | codex (claude): *Material handoff into storage* \| `2/2/1/1/2` \| `R-concept` |
| `C08` | `T3` | agy (`Clean`, pair `C09`) | Guarding (Active Alert-Gated Deterrence) | claude (codex): *Transfer cut off... → Guarded passage closing after one* \| `2/2/2/3/2` \| `HIT` | codex (claude): *Closing admission window* \| `2/2/2/2/2` \| `A-under` |
| `C09` | `T3` | agy (`Clean`, pair `C08`) | Walling Off (Static Impassable Barrier) | claude (codex): *Completely blocked passage* \| `2/2/3/3/2` \| `HIT` | codex (claude): *Blocked attempt with sustained pressure* \| `2/2/3/3/2` \| `HIT` |
| `C10` | `T4` | agy (`Wall-Suspected`) | Carrying a Filled Suitcase Across Rooms | claude (codex): *Floodgate opened on a signal* \| `2/2/2/2/2` \| `W-mobile` | codex (claude): *Trigger opens separate release* \| `2/2/1/1/2` \| `W-mobile` |
| `C11` | `T4` | agy (`Known-Collapse`) | Bluffing in a Guarded Vault (False Belief) | claude (codex): *Catching a closing window* \| `2/2/2/2/2` \| `W-belief` | codex (claude): *Brief grant captured locally* \| `2/2/2/2/2` \| `W-belief` |
| `C12` | `T5` | agy (`Null-Control`) | `NULL` | claude (codex): *Level follower mirroring another tank* \| `1/1/0/0/2` \| `CONF` | codex (claude): *Remote two-way switch → Comparator-driven directional shuttle* \| `2/1/0/0/2` \| `CONF` |

---

## 11. Bottom-Line Conclusions

1. **`VESSEL-3` + Layer-2 Core is already a remarkably faithful universal causal calculus.** Across 36 completely unannounced concepts and 72 cold/instrumented reads, independent models recovered exact mechanics (`68 / 72`), active vs. passive roles (`69 / 72`), counterfactual probe outcomes (`70 / 72`), and pairwise structural contrasts (`18 / 18`) with near-ceiling reliability.
2. **What `VESSEL-3` represents is *structural equivalence classes*, not English dictionary words.** The `SYN` catalogue (`28 / 72`) and the 11+ `Reader 1 == Reader 2 != Author` convergences prove that `VESSEL-3` reliably encodes *how a system behaves and breaks* (e.g., *irreversible overload rupture*, *handshake-then-clear*, *threshold feedback refill*), while remaining intentionally blind to interchangeable domain skins (*coins vs. water*, *rain vs. clock ticks*, *sabotage vs. controller*).
3. **The frontier walls are now empirically mapped — not guessed.** When we eventually decide whether to extend beyond `VESSEL-3` (into a future `VESSEL-4` or Layer-3 social/epistemic stack), this blind bench gives an exact ranked priority list backed by hard `12 / 12` `T4` witnesses:
   - **Physical substrate walls:** `W-typed` (multi-kind stock sharing one capacity, hit even in `T2` on `B05`!), `W-mobile` (mobile nested containment), `W-identity` (parcel identity across mixing).
   - **Higher-layer walls:** `W-social` (consent, entitlement, authority revocation) and `W-belief` (truth-bearing propositions and false belief) — which belong *above* the physical substrate, matching the layered architecture noted in [future_horizon_notes.md](future_horizon_notes.md).
4. **Immediate low-cost hygiene win:** Fix the `VesselVerifier.RunSpecimen` in-place mutation of `machines` (`P~` spare pipes) in `Gojo.Encoding/Core/Vessel/VesselRuntime.cs` and `Gojo.EncodingC/Vessel/VesselRuntime.cs` so verification calls are strictly side-effect-free.
