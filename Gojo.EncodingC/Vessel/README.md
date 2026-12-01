# `Gojo.EncodingC/Vessel` (`VESSEL-3`)

A compact, label-free physical encoding format and standalone C# reference runtime (with Python parity script) for representing degenerate conceptual machines in Gojo.

> **Status:** Standalone reference substrate inside `Gojo.EncodingC.Vessel` (zero invasive coupling to `Gojo.EncodingC`'s `Engine`/`Store` internals yet; codec tests verify 100% parity with `Sides` and `Odv`). This layout gives `VESSEL-3` room to grow its specification, specimen library, and C# tests before designing native `EncodingC` lowering.

## Core Design
- **One physical law:** Conserved integer units in bounded cells (`C`) move along oriented, width-limited pipes (`P`) with start-of-tick room and fair Propp rotor arbitration.
- **One qualitative read:** Gojo's 4-state ODV landmark side word (`-`, `-0`, `+0`, `+`, matching `Laws/Sides.cs` and `Measure/Odv.cs`) with 4-bit possibility supports (`?` unread, `!` contradiction). Gates (`:` certain vs. `~` possible), triggers, pipe traversal (`@L`, `@G`, `@!`), two-faced goal errors (`G`), option points (`o`, `q`), and reoriented cross-machine sockets (`K`) all speak this single 2-bit currency.
- **Native Gojo mechanisms:** Banded landmarks (`L`), path order landmarks (`L @cell`, returning `?` on off-order occupancy), pinned face joins (`J`), local arc-consistency `Sides.Agree` narrowing (`A`), conserved one-taker cross-module material ports (`O c#` / `C m.lane`), orthogonal spare outlets (`P~`), and an executable $T+1$ edit algebra (`VesselEdits`).

## Layout
- [`format_spec.md`](format_spec.md) — Complete, self-contained `VESSEL-3` mechanical grammar and semantics.
- [`composition_guide.md`](composition_guide.md) — Synthesized development guide on generating fundamental primitive libraries, port-based composition & multi-port stitching, decomposition, and code-grounded `EncodingC` / `VESSEL-3` audit (all 15 embedded `VESSEL-3` blocks verified by `VesselTests`).
- [`primitives_catalog.md`](primitives_catalog.md) — Canonical, encoding-free master catalog of **193 atomic structural primitives** across 13 families, deduplicated from 345 verified primitives generated independently by Claude (101), Codex (104), and Antigravity (140).
- [`primitives_library.md`](primitives_library.md) & [`primitives_library_blind.md`](primitives_library_blind.md) — Curated, bug-free **Master Verified Primitive Library** (**210** verified `VESSEL-3` specimens covering all **196** primitives `P001`–`P196` plus **12 promoted multi-variant degenerate sibling families**) paired with its strictly blind, randomly shuffled twin (`S001`–`S210`).
- [`NextRound/`](NextRound/) — Working area for higher-level composition, nouns/affordances, idea segmentation, and degenerate phrases, starting with the 3-model conceptual inquiry ([`NextRound/README.md`](NextRound/README.md)).
- [`summarize_composition_guide_assessment.md`](summarize_composition_guide_assessment.md) — Master 3-agent cross-reviewed assessment of `summarize-composition-guide.md` (summary, pros/cons, Adopt/Defer/Reject verdicts, and fit with our existing layered architecture).
- [`perspective_and_synthesis.md`](perspective_and_synthesis.md) — Distilled design principles (focus cursor, Swap Test, trolley split, carrier-optional encoding, fragment retrieval) and 4-stage roadmap for upcoming `Vessel` / `EncodingC` synthesis.
- **C# Reference Runtime & xUnit Suite (`Gojo.EncodingC.Vessel`):**
  - [`VesselWords.cs`](VesselWords.cs) — 4-state ODV side words, 4-bit supports, and `OdvAddMask`/`Agree` matching `Sides.cs` & `Odv.cs`.
  - [`VesselModel.cs`](VesselModel.cs) — Strongly-typed AST/model and `VesselParser` (including Markdown ```` ```vessel ```` block extraction).
  - [`VesselRuntime.cs`](VesselRuntime.cs) — `VesselMachine`, lockstep `VesselWorld` (one-taker proxy cells, formal unbound `C ?`/`K ?` slots, reoriented sockets, Propp rotors), and `VesselVerifier` (renumbering, signed-flow & path reorientation, accounting, and agreement checks).
  - [`VesselText.cs`](VesselText.cs) & [`VesselEdits.cs`](VesselEdits.cs) — Shared non-throwing parser/round-trip writer and atomic incremental `VesselEdits.TryApply` (step-by-step construction & live state sync with refusal-as-data).
  - [`VesselCompare.cs`](VesselCompare.cs) & [`VesselOutcomeTable.cs`](VesselOutcomeTable.cs) — Non-publishing `VesselWatch` recorder, 4-verdict pairwise comparison (`Identical`/`Refines`/`Diverges`/`Incomparable`), and isolated multi-branch speculation table with grouped earliest-separation witnesses.
  - [`VesselStitch.cs`](VesselStitch.cs) & [`VesselPartialIndex.cs`](VesselPartialIndex.cs) — Atomic all-or-none multi-port composition with `VesselStitchWitness` / `Reopen` drift checks, and bounded recorded-derivation prefix & owed-role partial index.
  - [`VesselTests.cs`](VesselTests.cs), [`VesselUpgradeTests.cs`](VesselUpgradeTests.cs) & [`VesselLibraryTests.cs`](VesselLibraryTests.cs) — xUnit conformance, upgrade, and library suites covering `Sides.Agree` 64-triple parity, all 20 blind examples, T+1 edits, signed-flow reorientation, stitching, speculation, partial completion lookup, all 210 master primitives (`key` + `blind`), duplicate guards, and behavioral witnesses.
- **Python CLI Reference:** [`vessel_verify.py`](vessel_verify.py) & [`test_vessel.py`](test_vessel.py) — Standalone CLI runner (`--check`, `--edit`) matching the C# runtime.
- [`examples/`](examples/) — **20 verified, strictly label-free specimens** paired with separate answer keys:
  - [`examples/core_blind.md`](examples/core_blind.md) & [`examples/core_key.md`](examples/core_key.md) — 4 core ODV/orientation specimens (Cylinder vs. Möbius Strip, Reversible Hourglass, Canal Lock, 9-line Hysteresis Siphon).
  - [`examples/novel_claude_blind.md`](examples/novel_claude_blind.md) & [`examples/novel_claude_key.md`](examples/novel_claude_key.md) — 10 out-of-distribution specimens (Dutch auction, 3-party atomic escrow, fair mutex, SIR epidemic, decimal odometer, coin turnstile, balance with deadband, transitive inference, bank run, tug-of-war).
  - [`examples/novel_additional_blind.md`](examples/novel_additional_blind.md) & [`examples/novel_additional_key.md`](examples/novel_additional_key.md) — 6 additional compatible OOD specimens (catalytic enzyme cycle, single-machine 2-party escrow, ratchet-and-pawl winch, Lotka-Volterra predator-prey, bistable genetic toggle switch, leaky integrate-and-fire neuron).

## Quickstart

```bash
# Run all C# Vessel xUnit tests (zero warnings)
dotnet test Gojo.EncodingC/Gojo.EncodingC.csproj --filter "FullyQualifiedName~VesselTests"

# Run the entire Gojo.EncodingC test suite
dotnet test Gojo.EncodingC/Gojo.EncodingC.csproj
```
