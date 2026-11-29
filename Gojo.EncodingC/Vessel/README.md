# `Gojo.EncodingC/Vessel` (`VESSEL-3`)

A compact, label-free physical encoding format and standalone Python reference verifier for representing degenerate conceptual machines in Gojo.

> **Status:** Early standalone reference substrate (zero coupling to the C# `Gojo.EncodingC` runtime yet). This directory gives `VESSEL-3` room to grow its specification, specimen library, and conformance tests before designing C# lowering/transport integration.

## Core Design
- **One physical law:** Conserved integer units in bounded cells (`C`) move along oriented, width-limited pipes (`P`) with start-of-tick room and fair Propp rotor arbitration.
- **One qualitative read:** Gojo's 4-state ODV landmark side word (`-`, `-0`, `+0`, `+`, matching `Laws/Sides.cs` and `Measure/Odv.cs`) with 4-bit possibility supports (`?` unread, `!` contradiction). Gates (`:` certain vs. `~` possible), triggers, pipe traversal (`@L`, `@G`, `@!`), two-faced goal errors (`G`), option points (`o`, `q`), and reoriented cross-machine sockets (`K`) all speak this single 2-bit currency.
- **Native Gojo mechanisms:** Banded landmarks (`L`), path order landmarks (`L @cell`, returning `?` on off-order occupancy), pinned face joins (`J`), local arc-consistency `Sides.Agree` narrowing (`A`), conserved one-taker cross-module material ports (`O c#` / `C m.lane`), orthogonal spare outlets (`P~`), and an executable $T+1$ edit algebra (`--edit`).

## Layout
- [`format_spec.md`](format_spec.md) — Complete, self-contained `VESSEL-3` mechanical grammar and semantics.
- [`vessel_verify.py`](vessel_verify.py) — Standalone integer-only parser, lockstep simulator, `Sides.Agree` narrower, `--edit` perturbation runner, and `--check` invariance suite (renumbering, reorientation, accounting, and agreement).
- [`test_vessel.py`](test_vessel.py) — Regression & conformance suite (28 tests covering codec parity with `EncodingC`, mechanics, all examples, and strict label-free blindness).
- [`examples/`](examples/) — **20 verified, strictly label-free specimens** paired with separate answer keys:
  - [`examples/core_blind.md`](examples/core_blind.md) & [`examples/core_key.md`](examples/core_key.md) — 4 core ODV/orientation specimens (Cylinder vs. Möbius Strip, Reversible Hourglass, Canal Lock, 9-line Hysteresis Siphon).
  - [`examples/novel_claude_blind.md`](examples/novel_claude_blind.md) & [`examples/novel_claude_key.md`](examples/novel_claude_key.md) — 10 out-of-distribution specimens (Dutch auction, 3-party atomic escrow, fair mutex, SIR epidemic, decimal odometer, coin turnstile, balance with deadband, transitive inference, bank run, tug-of-war).
  - [`examples/novel_additional_blind.md`](examples/novel_additional_blind.md) & [`examples/novel_additional_key.md`](examples/novel_additional_key.md) — 6 additional compatible OOD specimens verified byte-for-byte under `vessel_verify.py --check` (catalytic enzyme cycle, single-machine 2-party escrow, ratchet-and-pawl winch, Lotka-Volterra predator-prey, bistable genetic toggle switch, leaky integrate-and-fire neuron).

## Quickstart

```bash
# Run the full 28-test conformance & regression suite
python3 -m unittest discover -s Gojo.EncodingC/Vessel -v

# Mechanically verify all examples (renumbering, reorientation, accounting, Sides.Agree)
python3 Gojo.EncodingC/Vessel/vessel_verify.py Gojo.EncodingC/Vessel/examples/core_blind.md --check
python3 Gojo.EncodingC/Vessel/vessel_verify.py Gojo.EncodingC/Vessel/examples/novel_claude_blind.md --check
python3 Gojo.EncodingC/Vessel/vessel_verify.py Gojo.EncodingC/Vessel/examples/novel_additional_blind.md --check

# Run a single T+1 counterfactual edit (e.g., break the siphon band or flip auction bidder)
python3 Gojo.EncodingC/Vessel/vessel_verify.py Gojo.EncodingC/Vessel/examples/novel_claude_blind.md --edit "1:2:mark 0 7"
```
