# Core `VESSEL-5` Experimentation & Blind-Test Arena — Findings Report

**Baseline:** Frozen Core `VESSEL-5` (`e35e6a26`, 0 lines modified in `Gojo.Encoding/`).  
**Final Verification:** **1,103 / 1,103 tests passing** (`402 / 402` Core + `701 / 701` `Gojo.EncodingC`, **+28 new experiment, fingerprint-lookup, and 12-puzzle blind-verification tests**, **0 failures**, **0 skipped**, **0 warnings** in Core & `Vessel/`).

---

## 1. Headline Result: 24 / 24 True Blind Evaluations Solved

Each of the three arena models (**Codex**, **Claude**, **Agy**) independently authored **4 fresh, anonymized Core `V 5` puzzles** (zero English hints, private keys held back) — **12 unseen puzzles total** covering single-step Start→Goal paths, multi-step / multi-path abduction, anonymized mechanism decoding, and physical impossibility traps.

We then stripped all keys and gave each model the **8 unseen puzzles authored by the other two peers** (**24 blind runs total**), solved live on frozen Core `V 5`:

| Blind Solver | Unseen Peer Puzzles Evaluated | Score | Notable Blind Hits |
|---|---|---|---|
| **Codex** | `CLAUDE-1..4` + `AGY-1..4` | **8 / 8 (100%)** | Found both 2-step eviction stories (`CLAUDE-2`), both shutter-vs-smoke occlusion stories (`AGY-2`), diagnosed both `CarrierErasureHeld` traps, and independently discovered `AGY-3`'s early-interlock counterfactual. |
| **Claude** | `CODEX-1..4` + `AGY-1..4` | **8 / 8 (100%)** | Found both detour stories (`CODEX-2`), both shutter-vs-smoke stories (`AGY-2`), diagnosed both traps, and **blind-decoded `AGY-3` verbatim as "developing photographic film in a darkroom"** (matching Agy's secret ground truth down to canister, darkroom, light switch, clean negative, and fogged film!). |
| **Agy** | `CODEX-1..4` + `CLAUDE-1..4` | **8 / 8 (100%)** | Solved all 6 planning/impossibility puzzles on the very first run (2–13 forks), **blind-decoded `CLAUDE-3` verbatim as "baking raw dough on a tray inside a closed oven before opening the door to check"**, and spotted how 128-bit ordered motifs cleanly distinguish `CODEX-3` from `CLAUDE-3` despite identical static flags. |
| **Total** | **24 true blind evaluations** | **24 / 24 (100%)** | **Zero fabricated paths, zero Core changes, 100% certified via `VesselCertify.Path`.** |

*(Remarkable independent convergence: without talking to each other, all three models chose Core `V 5`'s **`CarrierErasureHeld`** law — blocking a loaded container from entering an identity-erasing bulk bin — as their impossibility trap!)*

---

## 2. Start-State vs. Goal-State Diff → Plausible Event Paths

We synthesized a reusable Start→Goal exploration harness ([VesselStateDiffExplorer.cs](file:///home/robin/Work/Gojo/Gojo.EncodingC/Vessel/VesselStateDiffExplorer.cs) + [VesselM5ExperimentTests.cs](file:///home/robin/Work/Gojo/Gojo.EncodingC/Vessel/VesselM5ExperimentTests.cs) + [VesselM5BlindEvalTests.cs](file:///home/robin/Work/Gojo/Gojo.EncodingC/Vessel/VesselM5BlindEvalTests.cs)) that:
1. Compares a starting world's untouched run against any partial goal state (selected counts/kinds, container locations, observer visibility, or recipes — unselected parts are don't-care) to produce a structured **Start → Goal State Diff**.
2. Lowers the diff (including automatically adding a structural recipe subgoal whenever `KindTransformNeeded` shows a target needs more of a material kind than exists at start!) and runs our bounded non-fiat planner + sole-judge certifier.
3. Projects every winning run into a chronological **plausible event path**, groups tick-placement variants into **distinct plausible stories**, or returns an **honest physical barrier report** (`RoomShort`, `CarrierErasureHeld`, `HoldInMotion`, `ViewOccluded`, `InputShort`) captured from explored forks when no legal path exists.

### Concrete Verified Examples
- **Multi-path abduction (two genuinely different stories for the same Start & Goal):**
  - *Blinding a watchtower (`AGY-2`):* Discovers both **drawing a physical shutter** (`Action → Occluded`, tick 1) AND **pouring oil onto charcoal to make smoke** (`Action → Transformed → Occluded`, tick 2).
  - *Clearing a shelf before loading a crate (`CLAUDE-2`):* Proves the 1-step shortcut stalls (`BlockedByRoom`) and finds **both** 2-step stories (evict blocking box to bay A or bay B, then load crate).
  - *Two routes (`CODEX-2` / north bridge vs. south ferry):* Finds both carrier corridors with distinct intermediate crossings.
- **Five 20-phrase English breakthroughs running live:**
  - *Mix red and blue paint into purple (`#6`):* Diff detects missing purple (`KindTransformNeeded`), planner pours ingredients and fires the atomic recipe.
  - *Hide the spare key under the doormat so he won't see it (`#7`):* Key remains present while observer's view becomes `Occluded`.
  - *The pipe froze overnight and burst (`#8`):* Cold arrives → freezing hits `RoomShort` expansion pressure (`z0`) → burst leaks water → freezing completes.
  - *Recognized his voice in the pitch dark (`#17`):* Visual channel stays `Occluded`, audio channel delivers `+`.
  - *Walked around the puddle so his shoes stayed dry (`#19`):* Shoes ride on the walker; planner rejects the wet puddle shortcut and picks the dry detour.
- **Honest impossibility diagnoses:** Full jar with no drain (`RoomShort`), blindfold with no curtain actuator (`ViewOccluded`, never cheats with `ungate K`), mutual two-box self-containment (`HoldInMotion`), and pushing a loaded container into a bulk bin (`CarrierErasureHeld`).

---

## 3. Cross-Domain Structural Memory Lookup (`VesselSkeletonSignature`)

Tested strictly English-free, cell-renumbering-invariant fingerprint lookup across **14–17 diverse runnable Core `V 5` machines** ([VesselM5FingerprintTests.cs](file:///home/robin/Work/Gojo/Gojo.EncodingC/Vessel/VesselM5FingerprintTests.cs) & [VesselM5ExperimentTests.cs](file:///home/robin/Work/Gojo/Gojo.EncodingC/Vessel/VesselM5ExperimentTests.cs)):

- **100% cell-renumbering invariance** verified across every machine in the library.
- **Strong cross-domain analogue hits:**
  - *Paint mixer ↔ Dough mixer* (mutual top-1 analogue, 69% Jaccard in settle-then-act mode).
  - *Dam overflow ↔ Puddle detour ↔ Valve diverter* (3/3 recall, 3/3 precision on blocked-then-bypass).
  - *Frozen bursting pipe ↔ Cracking freezer jar* (top-1 analogue linking fixed pipe to carried jar).
  - *Curtained counter ↔ Hidden key ↔ Sally–Anne ↔ Voice in dark* (5/5 recall on screened views).
- **Key empirical discovery ("Settle-Then-Act" Probing):** Actuating at tick 0 compresses standing-state onsets and action results into tick 1, erasing ordered motifs. Letting a machine settle for 2 ticks before actuating lifts top-1 same-family accuracy from **8/17 → 10/17** (and 88% precision at τ=60; 100% precision at τ=70).
- **Four concrete refinements surfaced for future structural memory indexing:**
  1. Add a **"view re-opened" (`Revealed`)** event (today only `Occluded` is tracked).
  2. Extend **`CatalystGate`** static flag to recipe gates (today only pipe gates set it, so knife-recipe didn't meet door-key).
  3. Add coarse **recipe shape flags** (expanding vs. neutral vs. contracting; multi-input vs. unary) so `trade`, `wage`, `paint`, and `freezer` separate cleanly.
  4. Use fingerprints as a **100%-recall fast first-stage filter**, followed by a role-bound replay check (since two distinct stories or two recipes can share the same coarse skeleton).

---

## 4. Re-Scoring the Original 20 English Phrases on Core `VESSEL-5`

Compared directly against our M3b 3-model consensus (`2acc8241`, [m3b_coverage20_summary.md](file:///home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/m3b_coverage20_summary.md)):

| Snapshot | Expressible (`E`) | Partially Expressible (`P`) | Out of Scope (`O`) |
|---|---|---|---|
| **M3b 3-Model Consensus (`2acc8241`)** | **9** | **4** | **7** |
| **Core `VESSEL-5` — Codex** | 10 | 8 | 2 |
| **Core `VESSEL-5` — Claude** | 14 | 5 | 1 |
| **Core `VESSEL-5` — Agy** | 13 | 5 | 2 |
| **Core `VESSEL-5` 3-Model Consensus** | **13** *(+4)* | **5** *(+1)* | **2** *(-5)* |

**Biggest Core `V 5` jumps:**
- **`#6` Paint mixing** (*red + blue → purple*): `O → E` (3–0 unanimous)
- **`#7` Hidden key under doormat**: `O → E` (2–1, Codex `P` for 3D "under")
- **`#8` Pipe froze overnight and burst**: `O → E` (2–1, Codex `P` for authored rupture law)
- **`#19` Walked around puddle keeping shoes dry**: `P → E` (2–1, Codex `P` for 2D geometry)
- **`#17` Recognized voice in pitch dark**: `O → P` (2–1, Claude `E`, Codex/Agy `P` for acoustic recognition)
- **`#20` Felt relieved when train arrived**: `O → P` (3–0 unanimous: moving train + expectation native, emotion still outside)
- **`#5` Trade 3 apples for a loaf**: Strengthened inside `E` (same-tick atomic exchange now native!)

**Only 2 clauses remain unanimously Out of Scope:**
1. **`#11`** (*"promised to pay her back next Tuesday, though he had no intention of doing so"*): social commitments/obligations, intentional deception, and calendar time.
2. **`#15`** (*"the soup cooled down while we talked"*): continuous intensive equilibration toward ambient temperature + conversational activity.

---

## 5. Actionable Next-Step Friction Surfaced Under Blind Fire

Four crisp, small improvements discovered directly from blind testing (all above Core — zero Core changes needed):
1. **Back-chain `z<r>` / `x<r>` recipe-counter landmarks in `VesselBinder.GaugeCells`** so asking *only* for "the pipe burst" (without also asking for "water froze") automatically traces back to the upstream cold pipe.
2. **Emit non-parcel Bag transfers & `ViewRestored` events in `VesselEventPath.FromCertificate`** so stories involving smoke reagents or lowered curtains tell the complete causal story without needing raw snapshot inspection.
3. **Emit upstream producer anchors alongside `ViewOccluded`** when a screened socket needs BOTH un-occlusion AND an upstream signal turned on.
4. **Upgrade `VesselSkeletonSignature` with `Revealed`, recipe `CatalystGate`, and recipe-shape bits** to turn our high-recall fingerprint pre-filter into a sharp structural memory index.
