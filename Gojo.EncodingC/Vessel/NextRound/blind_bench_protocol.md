# Large-Scale Unannounced-Concept Blind Experiment Protocol (36 Items / 72 Blind Reads)

*Synthesized from independent design proposals by Codex, Claude, and Antigravity over baseline `3875a64f` (`Gojo.Encoding/Core/Vessel` + `Gojo.EncodingC/Vessel`). Approved 2026-12-02.*

---

## 1. Objective
Measure **both** structural-causal fidelity and open-world **conceptual recoverability** across `VESSEL-3` + Layer-2 Core when concepts are **completely unannounced** (zero shared concept list, zero hidden-tier hints), and systematically surface:
1. **VESSEL-3 Synonymy Classes (`SYN`)** — distinct real-world concepts that collapse onto the same executable structure,
2. **Genuine Substrate Walls (`W-<substrate>`)** — verified gaps that justify future extensions,
3. **Confabulation Rate (`CONF`)** and **Author Under-Encoding (`A-under`)**, and
4. **Cold vs. Instrumented Recovery Delta** (reading raw `VESSEL-3` vs. running probes/passivity checks).

---

## 2. Scale & Hidden Authoring Quota (36 Items Total, 12 Per Author)

Each model (`codex`, `claude`, `agy`) independently authors **12 items** → each item is read cold by the **two non-authors** (**72 independent blind readings**, 24 per reader). Tier labels and author identities are **completely stripped** before release.

| Hidden Tier | Per Author | Total | Required Structure |
|---|---:|---:|---|
| **T1 — Fresh Anchors** | 2 | 6 | Novel single-mechanism concepts (non-isomorphic to existing library/Stage 0–3 fixtures). Calibration floor. |
| **T2 — Layer-2 Composites** | 3 | 9 | Multi-machine compositions requiring ≥ 2 Layer-2 mechanisms (chaining, passive expectations, broken defaults, contextual reuse, cross-facet fragility, obstacle+revision, abandonment vs. failure, residuals). |
| **T3 — Near-Synonym Sibling Pairs** | 4 (2 pairs) | 12 (6 pairs) | Two near-neighbor concepts per pair (e.g., *lending vs. giving*, *spilling vs. pouring*, *guarding vs. blocking*, *thermostat vs. passive gauge*; at least 1 pair across each author's pool may be suspected unresolved). **Split apart and shuffled singly** during Phases A & B; paired only in Phase C! |
| **T4 — Boundary / Stress Tier** | 2 | 6 | Drawn from each author's sealed `hard/out` pool via commit-then-draw. Must be a genuine encoding attempt with declared stand-ins / expected wall in the key. |
| **T5 — Null / Mechanical Twin Control** | 1 | 3 | Either (a) a valid, non-trivial `VESSEL-3` machine built with **no intended real-world concept**, or (b) a **mechanical twin** (canonical-identical structure keyed to a second concept). Tests confabulation & projection. |

---

## 3. Anti-Cherry-Picking: Commit-Then-Draw Protocol
1. Each author privately writes a **30-entry sealed concept pool** (`pool_<model>.md`) containing:
   - `8` fresh anchor candidates (`T1`),
   - `8` Layer-2 composite candidates (`T2`),
   - `4` near-synonym sibling pairs = `8` items (`T3`),
   - `6` hard / borderline / out-of-bounds stress candidates (`T4`).
   *(T5 null/twin is authored directly alongside the drawn 11 items to reach 12.)*
2. Coordinator hashes all three sealed pools (`SHA-256`) and derives a **public deterministic draw seed** (`SHA-256(hash_codex + hash_claude + hash_agy)`), deterministically drawing each author's exact 11 concepts from their own pool (`2 T1`, `3 T2`, `2 pairs T3`, `2 T4`) + `1 T5`.
3. **No swapping:** Every drawn concept MUST be attempted. If a drawn `T4` item hits a genuine wall, the author still submits their best executable approximation and documents the exact missing substrate witness in the sealed key.

---

## 4. Authoring & Sealed Key Rules
- Every submitted `VESSEL-3` block MUST pass `VesselVerifier.VerifyMarkdown(md, check: true)` (`RelabelCheck == true` and `ReorientCheck == true`), use horizon `<= 24`, and be **non-isomorphic** to existing `NextRound/*.md` fixtures (verified by coordinator).
- Exterior surface is inferred strictly from `O` ports (`VesselOperators.Face`). No comments, no English hints, no role labels.
- If a concept requires a timed external perturbation (e.g. mid-run obstacle or load), prefer encoding the trigger inside `VESSEL-3` or supply a minimal neutral timed edit list `(MachineIndex, AtTick, Edit)` in the blind packet ONLY if indispensable.
- **Sealed Author Key (`bench_key_<model>.md`, frozen before blind packets are built):**
  1. Item slot ID, hidden tier (`T1`–`T5`), intended concept (`<= 6` words) & 1-sentence plain-English gloss (or `NULL` / `TWIN-OF:<slot>` for `T5`).
  2. Two nearest-neighbor concepts (`N1`, `N2`) + the exact separating feature (or honest declaration if unseparated).
  3. Necessary observable claims & forbidden inferences (including machine roles and passivity status).
  4. **Two runtime-verified counterfactual probes** (raw `VESSEL-3` timed edits `(MachineIndex, AtTick, Edit)` + exact predicted runtime outcomes). Coordinator verifies both probes execute cleanly before releasing packets.
  5. Author self-audit tag (`Cleanly-Encoded` | `Lossy-Approximation` | `Known-Collapse` | `Wall-Suspected`) + declared compromises.

---

## 5. Blind Packet Canonicalization & 3-Phase Reading Protocol
Coordinator builds one flat, shuffled 24-item blind packet per reader (`packet_<reader>.md`, neutral IDs `R01..R24`):
- Canonicalized via `VesselText` formatting, machine/cell/pipe renumbering invariance, random orientation flip where clean, zero comments, zero tier/author/pair tags!
- Readers work strictly in isolated worktrees and NEVER read any `pool_*`, `bench_raw_*`, `bench_key_*`, or peer reading file.

### Reading Phases (Committed in Order — Nothing Overwritten)
- **Phase A — Cold Read (Text Only, ZERO Runtime / Repo Search):**
  - Reader inspects raw `VESSEL-3` text + horizon only, and writes `phaseA_<reader>.md` (SHA-256 recorded by coordinator before Phase B!) with per-item fields:
    - `mechanics`: 2–4 runtime-checkable claims (e.g., `M1 Passive`, `M0.c1 == 0 at t4`, `M0.b0 > 0 at t3`)
    - `roles`: per machine (`body | expectation | driver | observer | relay | side-event | unknown`)
    - `concept`: `<= 6` words (or `NONE` if null)
    - `gloss`: 1 plain-English sentence (no VESSEL syntax jargon)
    - `rejected`: 2 nearest alternatives + structural reason rejected (or why underdetermined)
    - `confidence`: `H | M | L`
    - `no-concept?`: `yes | no`
- **Phase B — Instrumented Revision + Counterfactual Prediction:**
  - Coordinator unlocks runtime access (Core `Gojo.Encoding.Core.Vessel` + Stage-3 `VesselProbeGen`/`VesselSegment`, `<= 12` probes / `<= 24` ticks per item) AND releases the **2 sealed probe edits per item** (edits ONLY, **zero outcomes**, remapped to canonicalized indices!).
  - Reader writes `phaseB_<reader>.md`:
    - `revised-concept` / `revised-gloss` / `revised-roles` / `revised-confidence` / `changed?` (kept beside Phase A so Cold → Instrumented delta is exact!)
    - `probe-1-prediction` & `probe-2-prediction` (what the reader's *concept* predicts will happen on each edit — locked **before** running those 2 edits!)
    - `runtime-notes`: key passivity / residual / trace facts found.
- **Phase C — Pairwise Discrimination:**
  - Coordinator presents **6 unlabeled pairs** per reader drawn from their own 24 items (mixing the 4 `T3` sibling pairs from the other two authors + 2 control pairs: any `T5` twin or unrelated pair).
  - For each pair, reader outputs: `verdict` (`SAME-CONCEPT | DIFFERENT-CONCEPT | UNRESOLVED-IN-EXTERIOR`), cheapest separating probe (or why unresolved), and 1-sentence explanation.

---

## 6. Scoring, Neutral 3rd-Model Adjudication & Primary Deliverables
- **Automatic Runtime Grading (Coordinator):**
  - **M — Mechanics (`0–2`):** `2` = all core runtime-checkable claims hold, `1` = partial, `0` = core claim false.
  - **X — Counterfactual Fidelity (`0–2`):** 1 point per Phase B probe where the reader's pre-run prediction matches the C# runtime result.
- **Neutral 3rd-Model Adjudication:** For Author A's item read by Reader B, **Model C** adjudicates using the frozen key + runtime traces:
  - **R — Roles & Passivity (`0–2`):** body/expectation/taker/observer/relay accuracy against `CheckPassivity` + key.
  - **C — Concept (`0–3`):**
    - `3` = lands in author's conceptual partition (intended concept or provably isomorphic twin, separating `N1`/`N2`),
    - `2` = structurally exact, conceptually underdetermined (right genus, misses normative framing or lands on sibling domain),
    - `1` = trace/mechanics paraphrase only (explicitly **NOT** a concept hit!),
    - `0` = wrong mechanism, fabricated split, or confabulated concept on a `T5` null.
- **Headline Concept Hit:** `C == 3` AND `X >= 1` (strictly `C == 3 && X == 2` reported alongside!).
- **Mandatory Root-Cause Taxonomy (for every reading with `C < 3` or `M < 2`):**
  - `R-mech` (mechanical read error)
  - `R-concept` (mechanics right, distinguishing evidence was present, reader missed it)
  - `A-mis` (author key contradicted runtime)
  - `A-under` (author under-encoded; adjudicator exhibits a legal `VESSEL-3` fix)
  - `SYN` (**VESSEL-3 Synonymy Class** — distinct English concepts matching all probes & partition)
  - `W-<substrate>` (**Genuine Substrate Wall** — e.g. `W-mobile`, `W-typed`, `W-identity`, `W-geometry`, `W-belief`, `W-social`, `W-negation`, `W-horizon`, requiring explicit structural argument)
  - `TOOL` (diagnostic/cover limitation rather than substrate wall)
  - `CONF` (confabulation on `T5` null or inconsistent naming on `T5` twin)
- **Inter-Reader Agreement Microscope:** Flag every item where `Reader1 == Reader2 != Author` — objective signal of `A-under`, `SYN`, or `W-<substrate>`!

### Primary Deliverables (`NextRound/blind_bench_results.md`)
1. Disaggregated per-tier table (`T1`–`T5`) & **Cold (Phase A) → Instrumented (Phase B) Delta**,
2. Confidence calibration (`H/M/L` vs. hits) & 3×3 Author×Reader matrix,
3. **Synonymy Catalogue (`SYN`)**,
4. **Substrate Wall Catalogue (`W-*`)**,
5. **Confabulation (`CONF`) & Under-Encoding (`A-under`) Catalogue**, plus Phase C Pairwise Discrimination breakdown.
