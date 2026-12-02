# Stage 0 Findings & Blind Challenge Report (2026-12-02)

## Build & Merge Summary (Commit `18e2c62a`)
- **Base selected (2–1 vote):** Claude (`VesselAssembly.cs`, `VesselProjection.cs`, `VesselCandidates.cs`, `VesselPhase.cs`, `VesselStage0Tests.cs`, `NextRound/stage0_delivery_fixtures.md`) — 0 edits to existing Layer-1 files.
- **Surgical cherry-picks folded in before merge:**
  1. Removed `Pad()` from untimed `VesselProject.Compare` & `VesselCandidates.Separate`; preserved per-step `HadJump` comparison while attributing untimed value splits to the actually changing lane rather than unchanged lane 0.
  2. Added Codex's `VesselPassageAddress`/`VesselPassageSample(Flow, Total)` directly inside `VesselProject.Record` (zero edits to `VesselRecorder`), keeping repeated nonzero-flow crossings on saturated odometers distinct during de-stuttering.
  3. Added Codex's structural odometer validation (`VesselPhaseCause.InvalidAnchor`) verifying `VesselMarkKind.Read` + `'t'` atom + matching pipe index + `delta(Total) == Flow`, while retaining Claude's general multi-unit & word/cell support.
  4. Structurally separated pipes touching unbound formal proxies (`OpenSlotNotes`) from hard `WorldRefusals` using `m.Proxy[c].Formal` (zero English string matching).
  5. Replaced refusal string-matching with `VesselTraceRefusalKind`, included projected lanes/passages in `VesselProject.Revision`, added `VesselAssemble.OpenSlots`, guarded `Reopen`, `Seams()` prior-endpoint offset, typed grouping keys (`cell:0` vs `word:0`, `open:C?` vs `open:K?`), nullable `VesselRoleProbe.Edits`, and `JsonSerializer.Serialize` byte-level G6 name-stripping.
- **Verification:** **451 / 451** `Gojo.EncodingC` tests passed, **0 warnings** in `Vessel/`, 0 floats, 0 `System.Math`.

## Stage 0 Blind Challenge Results (9 Novel Specimens, 18 Cold Diagnoses)
Each model authored 3 fresh, verified, strictly label-free specimens (`X1–X3` Codex, `Y1–Y3` Claude, `Z1–Z3` Agy) and cold-diagnosed its peers' 6 blind blocks with zero key access:
- **Codex (on `Y1–Y3`, `Z1–Z3`):** **6 / 6** exact cold hits (nailed doorstep prefill decoy `Y1`, cross-seam relay-triggered withdrawal `Y2`, aliased taker contest `Y3`, dynamic back-door self-fill under withheld grant `Z1`, 2-unit repeated crossings + transient `@1` trap `Z2`, non-adjacent alias `Z3`).
- **Antigravity (on `X1–X3`, `Y1–Y3`):** **6 / 6** exact cold hits (nailed simultaneous inflow/outflow hidden receipt `X1`, aliased 2-unit contest `X2`, delayed-grant preemption decoy `X3`, `Y1–Y3`).
- **Claude (on `X1–X3`, `Z1–Z3`):** **5 / 6** exact cold hits + **1** physically faithful boundary-shift reading on `X1` (reading `c2` rather than `c1` as recipient boundary on the 3-cell chain `c0→c1→c2` — empirically demonstrating that boundary selection lives in `VesselProjection`, not unprojected structure!).

**Total:** **17 / 18** exact hits, **18 / 18 (100%)** physically faithful readings, **0** Stage-0 architecture failures. **Gate Verdict: PASS → Proceed to Stage 1.**
