# Milestone 6 — Four Above-Core Tightening Upgrades & True Blind Mystery Arena Findings

**Baseline:** Frozen Core `VESSEL-5` (`285d8f73`, **0 lines modified** in `Gojo.Encoding/`).  
**Final Verification:** **1,129 / 1,129 tests passing** (`402` Core + `727` `Gojo.EncodingC`, +26 new upgrade/mystery/blind tests, 0 failures, 0 skipped, 0 warnings in Core or `Vessel/`).

---

## 1. The Four Above-Core Tightening Upgrades (Verified Before Arena Launch)

All four gaps surfaced during M5 blind testing were closed strictly above frozen Core `VESSEL-5`:
1. **Recipe-counter landmark back-chaining (`VesselBinder.cs`):** `GaugeCells` and `ResolveRefToAnchors` now back-chain `x<r>` / `z<r>` landmarks, and Live gated pipes (`EmitCellInflow`, `EmitCellOutflow`, `EmitPipeEnable`) actuate their gate cells. Asking *only* for *"water leaked onto the floor"* in the bursting-pipe scenario (`Upgrade1_BurstOnlyGoal`) now automatically traces through `z0` back to the cold-trigger pipe `recruit 0` without ever mentioning ice.
2. **Richer certified event stories (`VesselCertify.cs`):** `VesselEventPath.FromCertificate` now emits **`Transferred`** (non-parcel bulk transfers across pipes) and **`ViewRestored`** (occluded → unoccluded transitions), making event traces self-contained narratives (`Upgrade2And4`).
3. **Dual-cause screened sockets (`VesselBinder.cs`):** `VesselSocketWordIn` now emits upstream producer anchors alongside `ViewOccluded`, solving curtain-closed + lamp-off dual-cause goals automatically (`Upgrade3_DualCauseScreenedSocket`).
4. **Sharper behavioral fingerprints (`VesselSkeletonSignature.cs`):** Added coarse recipe-shape bits (`RecipeExpanding`, `RecipeContracting`, `RecipeNeutral`, `RecipeMultiInput`, `RecipeCrossCell`, `RecruitableRecipe`), recipe `CatalystGate`, and 24-bit `RevealedMotifs` (with 100% cell-renumbering invariance).
   - **Immediate measured gain on the M5 17-machine library (`VesselM5FingerprintTests.F3`):** Precision at `τ = 60` jumped **`88% → 100%`** (`tp=8, fp=0`), `paint ↔ dough` Jaccard rose **`69% → 73%`**, `curtain` (view opening) cleanly separated from `doormat/sally/voice` (view closing, `78%` vs `100%`), and multi-input `PaintMixer` cleanly separated from unary `AtomicTrade`.

---

## 2. Headline Arena Result: 30 / 30 True Blind Mystery Evaluations

Three models (**Codex**, **Claude**, **Agy**) independently built multi-ending narrative explorers comparing anchor-guided smart planning (`VesselPlanner`) against bounded brute-force Live enumeration, benchmarked English-free structural lookup banks, and authored **5 diverse anonymized mysteries each** (**15 unseen mysteries total**, private keys withheld):
- **`M1`:** Many-endings world (4–12 distinct endings) → deduce the hidden branch from partial end clues.
- **`M2`:** Ambiguous mystery → enumerate all consistent minimal stories & compute the minimal discriminating clue.
- **`M3`:** 5-machine hidden-mechanism bank lookup + certified replay.
- **`M4`:** Deliberate **stress / expected-failure probe** designed to break smart planning and compare against brute force.
- **`M5`:** **Event-path-only blind story reconstruction (ZERO wiring shown!)**.

Private keys were held back and each model evaluated the **10 unseen mysteries authored by its two peers** (**30 blind runs total**) live on untouched Core `VESSEL-5`:

| Blind Solver | Unseen Peer Mysteries | Score | Standout Blind Achievements |
|---|---|---|---|
| **Codex** | `CLAUDE-M1..M5` + `AGY-M1..M5` | **10 / 10** | Found all 6 endings (`CLAUDE-M1`) & 12 endings (`AGY-M1`), spotted the time-origin subtlety on `CLAUDE-M2`, diagnosed both `M4` planner bugs, and **synthesized runnable Core `V 5` witness programs from zero wiring** matching `CLAUDE-M5` and `AGY-M5` event rows & signatures bit-for-bit! |
| **Claude** | `CODEX-M1..M5` + `AGY-M1..M5` | **10 / 10** | Found all 12 endings on `AGY-M1`, nailed both `M3` decoys, diagnosed both `M4` planner bugs, and **synthesized runnable Core `V 5` witness programs from zero wiring** reproducing every row and the exact 3-field hex signature of `CODEX-M5` and all 13 rows + flags + motifs of `AGY-M5`! |
| **Agy** | `CODEX-M1..M5` + `CLAUDE-M1..M5` | **10 / 10** | Reconstructed every `M1`/`M2`/`M3`/`M4` live (catching `Bank-B`'s extra `RecipeHeld@3` pressure event in `CLAUDE-M3`), mathematically proved `CLAUDE-M5`'s exact `1→2` expansion ratio (`3` feeds → `6` vents) from zero wiring, and blind-decoded Claude's secret "kettle fogging window" story verbatim! |
| **Total** | **30 true blind evaluations** | **30 / 30 (100%)** | **Zero Core edits, 100% live certified, 4 genuine smart-planner blind spots exposed.** |

---

## 3. What Broke & What's Missing: Four Crisp Smart-Planner Blind Spots

Comparing anchor-guided planning (`VesselPlanner`) directly against bounded brute-force Live enumeration did exactly what we hoped — **every single `M4` stress probe (plus Agy's Phase 1 `PartA6a`) broke smart planning for a genuinely different reason while brute-force solved all of them cleanly!**

| Blind Spot | Probe | Smart Planner | Bounded Brute-Force | Exact Root Cause (All Above Core!) |
|---|---|---|---|---|
| **1. Suppressing an active recipe** | `CODEX-M4` | **FAILED** (`NoLegalAction`, 1 fork) | **Solved** (`cut R0 @1`, 3–5 checks) | `VesselBinder` has `cut` anchors for pipes, **zero `cut R<r>` anchors** for active recipes; `PredicatesOf` also drops negation polarity on `VesselNot(RecipeFired)`. |
| **2. View goal → recipe → carrier region gate** | `CLAUDE-M4` | **FAILED** (`DepthExceeded`, 16 forks) | **Solved** (`recruit 0 + recruit 1`, 20–24 schedules) | After opening `M1.K0`, `CellInflow(M0, c2)` scans **only pipes**, never local recipes (`R 2#0 -> 2#1 ?L0:+`) — so it never back-chains `L in` to move the carrier! |
| **3. Spare recipe relieving `RoomShort`** | `AGY-M4` | **FAILED** (`NoLegalAction`, 5 forks) | **Solved** (`recruit 0 + recruit R1`, 4 checks) | `EmitRecipeBlocked(RoomShort)` scans **only pipes** (`ActuateTouching`), completely ignoring spare recipes (`R~ 2#1 -> 3#1`) that consume from the full cell! |
| **4. Finite pipe + amplifying recipe** | `AGY PartA6a` | **FAILED** (`BudgetExhausted`, 128 forks) | **Solved** (`recruit 0 + recruit 3`, 11 checks) | `HasPipeSupplyForKind` suppresses the recipe subgoal whenever *any* pipe into `(cell, kind)` exists, even if upstream stock can only supply 1 of 2 needed units. |
| **5. Spent-pipe / stale-occlusion fixation** | `CLAUDE-M4`, `AGY-M4` | Spins duplicate `recruit` until `DepthExceeded` | N/A | `AddReadingAnchors` emits `ViewOccluded` even after `K0` is already open, and `ActuatePipe` checks `@0` active state instead of live path edits, repeatedly re-recruiting already-recruited pipes. |

**Unifying Diagnosis:** Almost every smart-planner blind spot sits in one architectural seam — **causal chains that pass *through* recipes** (cutting a recipe, reaching a recipe from a cell/view goal, or relieving one recipe's pressure with another recipe). Fixing those in `VesselBinder` requires zero Core changes.

---

## 4. Three Tiers of Mystery Ambiguity & Narrative Reconstruction

1. **Tier 1 — End-State Discriminable (`AGY-M2`):** Two workshops both light up the same auditor gauge (`M1.K0 = +`), but leave different forensic leftovers (`M0.c0#0` is `0` vs `1` at `t = 3`). One unobserved end-state read resolves the mystery completely.
2. **Tier 2 — End-State Identical, Intermediate-Tick Discriminable (`CODEX-M2`, `CLAUDE-M2`, `AGY PartA3`):** Distinct transit routes converge to **bit-identical end states** at `t = T`. Our explorer certifies end-state equality and automatically pinpoints the minimal intermediate-tick sensor (`c1@t1` or `c3@t2`). *(Codex's deep catch: if the start tick itself is unknown across all valid schedules of `CLAUDE-M2`, no single fixed-tick read works — you must monitor `c1` across `t = 1..4` or align to the first action tick.)*
3. **Tier 3 — Total State-History Indistinguishable (Codex & Claude twin-pipe probes):** Two parallel identical pipes between the exact same endpoints yield bit-identical snapshots at **every tick `0..T`** — only the internal pipe index inside `Transferred` differs. That is genuine physical underdetermination, not a bug.
4. **Event-Path-Only Narrative Power (`CODEX-M5`, `CLAUDE-M5`, `AGY-M5`):** Upgrading `VesselEventPath` with `Transferred` and `ViewRestored` turned anonymized traces into remarkably legible stories — 4 of 6 blind `M5` decodes even synthesized runnable Core `V 5` witness programs matching every event row and signature bit-for-bit — while sharply bounding what remains **unknowable without wiring** (exact capacities beyond lower bounds, gate polarity / cause vs. coincidence on same-tick events, what the observer's `+` reading watches, exact material domain, and dormant unused levers).

---

## 5. Structural Memory Lookup: Real Gains & Honest Limits

| Benchmark | Bank Size | Lookup Narrowing / Speedup | Recall | Honest Collisions / Misses |
|---|---|---|---|---|
| **Claude 15-machine bank** | 15 | **54× fewer replays** (`107` vs `5,743` baseline; flags-only mean shortlist `1.4/15`) | Top-1 `14/15`, Top-3 `15/15` | Wide-tap #01 outranked by plain-tap #00 before replay; hiding static flags drops Top-1 to `9/15` & exposes a **motif-empty Jaccard-100 trap** on single-tick recipes. |
| **Agy 14-machine bank** | 14 | **89.3% fewer candidates** vs baseline (`84 → 9`; **71.9% further cut vs Pre-M6**) | Top-1 `2/6 → 6/6` (100%) | `PaintMixer` vs `DoughMixer` tie identically; partial-clue specificity ranks simpler `BurstingPipe` ahead of richer `FreezerJar` before replay. |
| **Codex 12-machine + M3 bank** | 12 + 5 | **72.4% fewer bodies** (`29 → 8`) | Top-3 `1/3 → 3/3` | `CODEX-M3` `Bank-A` (`1+1→1`) and `Bank-B` (`2+1→1`) tie identically on all coarse flags; replay separates them cleanly. |
| **Blind Mini-Banks (`M3` × 3)** | 5 each | `AGY-M3`: **5 → 1** (or 2 flags-only); `CODEX-M3`: **4 → 2**; `CLAUDE-M3`: **5 → 2** | **100%** after replay | Every remaining decoy (`CODEX Bank-A`, `CLAUDE Bank-B`, `AGY Bank-D`) was flag-identical — **certified replay always stayed the decisive sole judge**. |

Also noted on `CLAUDE-M5`: a 4-tick smoke drain (`t = 4 → t = 8`) falls outside `DefaultLag = 3`, dropping `Transformed ≺ Revealed` — suggesting an unbounded "ever-before-revealed" bit or multi-scale lag as a tiny future lookup refinement, plus guarding motif-empty signatures from scoring Jaccard 100.
