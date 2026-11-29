# Answer Key — Additional Compatible `VESSEL-3` Specimens (`Additional 1–6`)

These six out-of-distribution specimens originated in the independent `VESSEL-3` adoption run and execute byte-for-byte unmodified under [`../vessel_verify.py`](../vessel_verify.py) (`--check` passes renumbering invariance, reorientation invariance, accounting, and `Sides.Agree`).

## Additional 1 — Catalytic Enzyme Cycle (2:1 Stoichiometry)
- **What it is:** A conserved catalyst token cycles through three conformations (`Free E [2] -> ES [3] -> EP [4] -> Free E [2]`), catalyzing a `2:1` conversion of substrate (`0`, start `8`) into product (`1`, cap `4`) without being consumed.
- **Equivalents:** Industrial catalyst cycle, reusable ferry/press driving batch conversion.
- **T+1 perturbations:** `cut 3` (poison regeneration -> single turnover only); `fill 2 0` (remove catalyst -> zero conversion).

## Additional 2 — Single-Machine Two-Party Symmetric Atomic Escrow
- **What it is:** Two symmetric parties (`0 -> 1 -> 5` and `3 -> 4 -> 2`, 3 units each) deposit into escrow cells while a 4-tick deadline timer (`6 -> 7`) drains. Mutual fullness triggers simultaneous cross-settlement (`1->5`, `4->2`); expiration triggers mutual refunds (`1->0`, `4->3`). *(Pairs nicely with `novel_claude_blind.md` Novel 2, which separates buyer, seller, and escrow agent into 3 coupled machines via one-taker ports.)*
- **Equivalents:** Hashed timelock contract (HTLC) atomic swap, DvP clearing.
- **T+1 perturbation:** `fill 3 2` (party B short-funds -> settlement never fires, deadline refunds both parties cleanly).

## Additional 3 — Ratchet & Pawl Spring Winch with Full-Tension Snap Release
- **What it is:** A 4-tick reciprocating crank (`2`, cap `2`, driven purely by ODV approach edges `-0` rising / `+0` falling around landmark `1`) winds slack (`0`, start `6`) onto a drum (`1`, cap `6`) during forward strokes while a pawl (`4`) prevents unwinding on backstrokes. At full tension (`6`), a spare latch (`P~ 3-4`) recruits, lifting the pawl so the drum snap-unwinds (`6 -> 4 -> 2 -> 0`).
- **Equivalents:** Crossbow/catapult cocking-and-release mechanism, hand-winch with overload trip.
- **T+1 perturbation:** `ungate 3` (remove pawl -> drum collapses immediately against every stroke).

## Additional 4 — Lotka-Volterra Predator-Prey Boom-Bust Oscillation
- **What it is:** Prey (`1`, start `4`, cap `12`) reproduces `+2/tick` from environment (`0`) while alive. Above banded landmark `L n1 5 1` (`+` and descending `+0`), predators (`2`, start `1`, cap `8`) hunt via `2:1` trophic conversion; below the band (`-,-0`), excess predators starve back to `0` while keeping a seed predator (`1`). Produces a stable period-6 phase-lagged boom-bust cycle.
- **Equivalents:** Host-parasite cycle, lynx-hare oscillation, boom-bust speculative cycle.
- **T+1 perturbations:** `fill 2 0` (extirpate predators -> prey hits carrying capacity `12`); `cut 0` (remove prey food -> extinction crash).

## Additional 5 — Bistable Mutual-Repression Toggle Switch (Genetic Toggle / SR Latch)
- **What it is:** Two symmetric stocks (`1` starting at `4`, `2` starting at `0`) each decay `-1/tick` and self-synthesize `+2/tick` only while their opponent is below/entering threshold `2`. A finite transient kick (`3`, start `8`) flips the latch from `A-high / B-low` to `A-low / B-high`, where it remains permanently locked after the kick vanishes.
- **Equivalents:** Gardner genetic toggle switch (`lacI`/`tetR`), CMOS SR flip-flop, tipping-point regime shift.
- **T+1 perturbation:** `fill 3 2` (subthreshold noise pulse -> fails to flip; `A` snaps back to `5`).

## Additional 6 — Leaky Integrate-and-Fire Spiking Neuron with Absolute Refractory Period
- **What it is:** Membrane potential (`1`, cap `6`) integrates net excitatory drive (`+2` vs passive leak `-1`) while excitable (`3 == 0`) until reaching firing threshold `4`. Crossing threshold triggers an all-or-none spike dump (`4 -> 0`) into axon output (`2`) while simultaneously charging absolute refractory lockout (`3 = 3`), which decays `3 -> 2 -> 1 -> 0` before integration resumes (period 7).
- **Equivalents:** Cardiac pacemaker with refractory period, relaxation oscillator flash/neon trigger, Geiger-Müller tube dead-time.
- **T+1 perturbation:** `width 0 1` (weak subthreshold drive -> balances leak at `n1 = 1` forever, never fires).
