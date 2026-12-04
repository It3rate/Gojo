# Milestone 1 Fixture Provenance Manifest

This manifest records the exact provenance of every specimen in [m1_fixtures.md](m1_fixtures.md) and the archived 36-item blind-benchmark corpus.

## 1. Verbatim Sealed Blind-Benchmark Sources

All 36 verbatim sealed blind-benchmark specimens (`A01–A12`, `B01–B12`, `C01–C12`) and their 72 sealed counterfactual probes were recovered verbatim from the prior blind-benchmark archive:

| Archive File | Slots | SHA-256 |
|---|---|---|
| `/home/robin/.gemini/antigravity-cli/brain/ba89b3dd-5f44-4fbe-9b65-5aff035b23bb/scratch/bench_raw_codex.md` | `A01–A12` | `bad5b81a6f4a21b7cb65ec894837a9905dc91e47babb73948f0de926c7c37375` |
| `/home/robin/.gemini/antigravity-cli/brain/ba89b3dd-5f44-4fbe-9b65-5aff035b23bb/scratch/bench_raw_claude.md` | `B01–B12` | `803df3c506615144290d27c36bfbb5893d4928b100afb54f9f07d105474abcf6` |
| `/home/robin/.gemini/antigravity-cli/brain/ba89b3dd-5f44-4fbe-9b65-5aff035b23bb/scratch/bench_raw_agy.md` | `C01–C12` | `544d1cdfc2bec2ac2244389c37bcd20d81030d77048d67821d564020277ee813` |

## 2. Specimens Frozen in `m1_fixtures.md`

| Fixture ID | Origin | Role in Milestone 1 |
|---|---|---|
| `B06` | **verbatim** (`bench_raw_claude.md`) | Target A sibling (`Lending`, paired with `B07`) |
| `B07` | **verbatim** (`bench_raw_claude.md`) | Target A sibling (`Giving`) & Target B `A-under` repair (passive pull vs. active giver) |
| `C03` | **verbatim** (`bench_raw_agy.md`) | Target B `A-under` repair (escrow shipment into internal `M1.c3` with passive auditor `M2`) |
| `C06` | **verbatim** (`bench_raw_agy.md`) | Target A sibling (`Lending` with return drop-box, paired with `C07`) |
| `C07` | **verbatim** (`bench_raw_agy.md`) | Target A sibling (`Giving`, natural clockless permanent handoff) |
| `C08` | **verbatim** (`bench_raw_agy.md`) | Target B `A-under` repair (self-timed guard alert vs. intruder-triggered deterrence) |
| `C09` | **verbatim** (`bench_raw_agy.md`) | Target B negative control (`Walling Off`, static impassable barrier) |
| `m1-c-spare` | **M1 authored** | Target C blocked destination with dormant finite-sink drain spare (`Clear -> Deliver`, no relapse) |
| `m1-c-exterior` | **M1 authored** | Target C blocked destination with dormant exterior drain spare (`Clear -> Deliver -> Cut` relapse) |
| `m1-c-build` | **M1 authored** | Target C blocked destination with no drain pipe (`NoLegalAction` in Live; `add` in Repair) |
| `m1-c-gate` | **M1 authored** | Target C 3-hop `GateClosed` chain through socket to peer inbox landmark |
| `m1-c-contested` | **M1 authored** | Target C contested taker (`SkippedContested` -> honest `OutsideActorScope`) |
| `m1-c-cycle` | **M1 authored** | Target D mutual-blocker deadlock cycle (two full cells, zero free room) |
| `m1-d-room-contested` | **M1 authored** | Target D `RoomContested` (`B > 0` with `StartRoom > 0`) vs. `BlockedByRoom` (`StartRoom == 0`) |
| `m1-d-roundtrip` | **M1 authored** | Target D equal-stock round-trip passage (`Unchanged` cell vs. `Changed` passage with `Crossings == 2`) |
| `m1-d-dangling-open` | **M1 authored** | Target D dangling proxy + formal open proxy/socket honesty fixture |
