# Core VESSEL-4 (`V 4`) Promotion & Cleanup Summary

**Date:** 4 December 2026  
**Scope:** Promote proven Milestone 3a (`W-typed`, multi-kind `K = 1..4`) and Milestone 3b (`W-identity`, per-unit FIFO/LIFO ordering & identity conservation/erasure) directly into Core (`Gojo.Encoding/Core/Vessel/`), unify `Plan/` and `Nouns/` onto the single Core `V 4` engine, retire all shadow `Typed/` and `Identity/` directories, pass a 3-model adversarial peer code audit, and lock the 21-file Core `V 4` SHA-256 manifest.

---

## 1. Architecture After Promotion

1. **Core `V 4` (`Gojo.Encoding/Core/Vessel/` — 21 files, SHA-256 locked, zero `Gojo.EncodingC` references):**
   - Added 3 Core files: `VesselV4Types.cs`, `VesselRuntimeV4.cs`, `VesselCollapse.cs`.
   - Extended 8 Core files cleanly (100% `V 3` backwards-compatible): `VesselModel.cs`, `VesselText.cs`, `VesselRuntime.cs`, `VesselStitch.cs`, `VesselAssembly.cs`, `VesselEdits.cs`, `VesselProjection.cs`, `VesselPressure.cs`.
   - 10 existing Core files remain untouched byte-for-byte from Core V3.
   - Pure `V 3` programs (`IsPlainV3 == true`) emit byte-identical `V 3` text and `WorldRevisionOf`, and run on the scalar fast-path with bit-for-bit parity against `forceGeneral: true`.
2. **Unified `Gojo.EncodingC/Vessel/Plan/`:**
   - Single certifier (`VesselCertify.Path`), binder (`VesselStaticBindingSource`), skeletons (`VesselSkeletons`), and planner (`VesselPlanner`) supporting `V 3` + `V 4` typed (`Kind`, `TypedRoomBlocked`/`TypedContamination`/`TypedDelivery`) and ordered/identity (`VesselRegime.Staged`, `VesselParcelAtClause`, `VesselParcelDeliveredClause`, `VesselOrderClause`, `HeadBlocked`, `BuriedParcel`) clauses directly on Core `V 4`.
3. **Unified `Gojo.EncodingC/Vessel/Nouns/`:**
   - Single harness (`VesselHarness` using `StitchWithRebase` + `MapStrict`), collateral classifier (`Contamination`, `IdentitySwap`), V4 canonical key (`VesselBodyKey` with `ComputeWithBindings`), dual checker (`VesselDualCheck`), and role inducer (`VesselRoleInduction` routing all dynamic probes strictly through `VesselCertify.Path`).
4. **Shadow Directories Retired:**
   - Completely deleted `Gojo.EncodingC/Vessel/Typed/` and `Gojo.EncodingC/Vessel/Identity/` (locked by `VesselM3aHygieneTests.H7b_ShadowTypedAndIdentityDirectories_AreCompletelyRetired`).
   - Ported all 11 M3a/M3b test files directly onto Core `V 4` + unified `Plan/`/`Nouns/`.

---

## 2. 3-Model Adversarial Peer Code Audit (`codex`, `claude`, `agy`)

All 3 arena models independently audited the full Core `V 4` + `Plan/` + `Nouns/` diff against `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/core_v4_audit_prompt.md`:
- `core_v4_audit_codex.md`
- `core_v4_audit_claude.md`
- `core_v4_audit_agy.md`

### Confirmed Fixes Applied & Locked by Regression Tests

| Layer | Fix | Sources |
|---|---|---|
| Core `VesselEdits` | Refuse `fill` on any ordered cell (`OrderedFillRefused`) before state mutation (`@0` and `@t > 0`); add `[k0,...]` kind-map support on `plug c<i> <m>.<lane> [map]` and `cell <m>.<lane> [map]`; check `CheckLiveTakerContention` across full `scope`; normalize redundant all-kind masks to `null`. | Agy C1, C3, M5 |
| Core `VesselModel`/`VesselRuntimeV4`/`VesselEdits` | Accumulate all vector sums in `long` to prevent 32-bit signed integer wraparound; reject stray `ProxyKindMaps`, invalid `ThresholdKind` on integer marks, and invalid observer proxy maps in `ValidateWorld`. | Codex C2, H3; Claude M1, L3; Agy H4 |
| Core `VesselText`/`VesselModel` | Return structured `VesselStructuralRefusalKind` directly from `TryParsePipe`/`TryParseLandmark` (zero refusal-string parsing in Core); reject duplicate `#mask` tokens; normalize redundant all-kind masks. | Claude L1; Agy L1, L2 |
| Core `VesselStitch`/`VesselAssembly` | Skip `CompilePipeDirection` on pipes touching still-formal proxies (enabling multi-stage partial stitching); forward `ProxyKindMaps` in `VesselAssemble.TryEdit`. | Agy C2, C3 |
| Core `VesselRuntimeV4` | Fix `d[k]` on `QuantumWorkCapped` infinite exterior `*` sources (`d[k] = 0`, no spurious `ShortAtSource`); tighten `IsPlainV3`. | Agy H2; Claude M1 |
| Core `VesselCollapse` | Validate world & bijection cycles, resolve exterior `*` through bound proxies, and reject `Cost != 1`, `Width > MaxQuantumWorkPerTick`, or invalid pipe directions on `K >= 2`. | Agy H1; Codex M3 |
| Core `VesselProjection`/`VesselPressure`/`VesselRuntime` | Harvest `StructuralRefusals` at `Init()` and after every tick; cap fast-path anonymous `UnitTransfers` expansion at `MaxQuantumWorkPerTick`; compare `Vec` and `Parcels` in `RelabelCheck` and `ReorientCheck`. | Codex H4, H6, L; Agy M4 |
| `Plan/VesselCertify` | Split on all whitespace (`\t`) in probe-cut guard; resolve `EvaluateFlow` proxies per tick via `Snapshots` and return `Unobserved` across `CollapseToBulk` when `ft.Kind != null`; skip intra-machine moves when `Cell == null` on multi-machine worlds; return `Unobserved` on same-tick multi-cell subsequence ties; defer `Exists` `Open`/`Unobserved` in `EvaluateParcelAt`; interleave `@t > 0` probe edits in `anyProbeAddsTopology` guard; accept `B`/`F`/`L` in `IsFiatAction`. | Codex C1, H1, H2, M4; Claude M3; Agy H6, M3, L3 |
| `Plan/VesselBinder` | Fix buried-parcel switch tick to `(stageTick == 0 ? 1 : stageTick) + depth` (fixing 1-tick overshoot in `Live` and `stageTick >= 1`); allow rewire emitters under `VesselRegime.Staged`; include prior `@t > 0` path `add`/`spare` in `newStageIdx`; cut competing active exits & detect reversed `Neg` extraction pipes. | Claude H1, M4; Codex M2; Agy H5 |
| `Nouns/VesselCollateralClassifier` | Exclude background control arrivals/crossings when witnessing `IdentitySwap`. | Claude M2; Agy M2 |
| `Nouns/VesselBodyKey` | Pin kind symmetry to identity on machines participating in internal multi-machine material seams; use deterministic `Interlocked` counter instead of `Guid.NewGuid()`. | Codex H5; Agy M1; Claude L4 |
| `Nouns/VesselRoleInduction` | Propagate `Unsupported = true` when `openTick + 2 > MaxGoalTicks` or probe stitching/certification fails; require co-residence in body at `openTick - 1` before emitting order atoms; support `K = 1..4` in `ExtractTypedAtoms`. | Codex M5; Claude M5; Agy H8 |
| `Nouns/VesselDualCheck` | Invert `kmap` via `InvertIfBijection` when `DriverPublishes == true` and reuse `CloneAndRebaseBodyMachine`; support `VesselParcelAtClause`, `VesselParcelDeliveredClause`, and `VesselOrderClause`. | Codex M1; Agy H7 |

---

## 3. Verification Results

- **Command:** `dotnet test /home/robin/Work/Gojo/Gojo.slnx --no-restore -v minimal`
- **`Gojo.Encoding.Core.Tests`:** **375 / 375 passed** (0 failed, 0 skipped, 0 warnings) — including `VesselV4CoreTests` (6/6) and 21-file Core `V 4` SHA-256 lock (`VesselDiffTests.CoreV4All21Files_AreSha256Locked_AndContainNoFloatsOrMath`).
- **`Gojo.EncodingC`:** **609 / 609 passed** (0 failed, 0 skipped, **0 warnings in `Vessel/`**) — including `VesselCoreV4AuditRegressionTests` (6/6), `VesselM2HygieneTests` (21-file SHA-256 lock + sole-judge gate), `VesselM3aHygieneTests` (static hygiene + retired shadow dirs), and all M1/M2/M3a/M3b suites.
- **Total:** **984 / 984 passing.**
