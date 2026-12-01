# VESSEL-3 Next Round: Composition, Nouns, Idea Segmentation & Degenerate Phrases

This directory preserves working notes, multi-model inquiries, and upcoming experiments building on the verified 196-primitive / 210-block library (`../primitives_library.md`).

## Planned Exploration Themes
1. **Higher-level composition & slot-filling** — how core workhorse primitives combine into complex devices, processes, and everyday nouns.
2. **Idea segmentation** — how larger physical/conceptual structures decompose cleanly into intuitive chunks (and when emergent wholes erase sub-primitives, like `L → U → rectangle`).
3. **Degenerate phrases** — multi-primitive expressions that realize the same higher-level meaning through distinct wirings, and how probes separate them.

---

## Initial Inquiry: Workhorse Core, Slot-Filling, Flow vs. Object, and Nouns (2026-12-01)

Independent architectural takes collected from all three models (not an arena):
- **Codex:** [`inquiry_composition_and_nouns_codex.md`](inquiry_composition_and_nouns_codex.md)
- **Claude:** [`inquiry_composition_and_nouns_claude.md`](inquiry_composition_and_nouns_claude.md) *(includes `VesselVerifier`-checked `VESSEL-3` sketches for bucket, swimming pool, room, and canal lock)*
- **Antigravity:** [`inquiry_composition_and_nouns_agy.md`](inquiry_composition_and_nouns_agy.md)

### 1. Workhorse Core vs. Complete 196-Primitive Breakdown
All three independently converged on the same three-tier shape: **~30–36 workhorse primitives carry ~80–85% of real construction**, ~120 are reusable domain idioms built from 2–4 workhorses, and ~35–45 are long-tail edge cases, epistemic subtleties, and refusal/degeneracy witnesses.

- **Unanimous core workhorses:**
  - *Stock & place:* `P001` Discrete Object, `P002` Bounded Container, `P003` Outside, `P004` Inlet, `P005` Sink, `P008` Two-Faced Site (`J`)
  - *Movement & topology:* `P023` Conduit, `P024` Ordered Path, `P033` Fork, `P034` Merge, `P036` Loop, `P047` Lever *(+ `P028` Corner, `P029` Junction)*
  - *Control & memory:* `P072` Valve, `P094` Set-Latch *(+ `P073` Permissive Probe, `P059` Switch, `P096` Memory Bit)*
  - *Sensing & feedback:* `P126` Gauge, `P127` Margin, `P129` Pressure Witness *(+ `P128` Comparator, `P130` Starvation, `P165` Servo, `P148` Exact Agreement, `P195` Flow Sensor)*
  - *Seams:* `P178` One-Taker Handoff, `P184` Word Socket *(+ `P174` Port Publication, `P177` Read-Only Observer)*

### 2. Composition & Slot-and-Slot-Filling
Unanimous dividing line: **control & observation genuinely snap together like typed slots; material composition is plumbing, not LEGO.**
- **Tight mechanical fits:** Word sockets (`O L/G` → `K ?`, `?Lx:S`, `@Lx`, `^Lx`), 1-to-1 material handoffs (`O c` → `C ?`), read-only observers (`P177`), and pinned facet bundles (`J`). Polarity flips (`:+` vs `:-`, `@` vs `@!`, `M -`) are single-token adapters.
- **Deliberate engineering / emergent structure:** The One-Taker Law (`P179`) forbids naive two-consumer snapping and forces real arbiters or fused local rotors (`T = corner ⊕ corner ⊕ arbiter`). Shared capacity creates automatic contention; marks require reachable calibration; seam hops add 1-tick latency; and manual positional renumbering is currently the biggest clerical friction when fusing blocks.

### 3. Information Flow vs. Collected Object
Unanimous verdict: **both modes coexist in one unified grammar.**
- **Active travel (process):** Across ticks (`P103` Delay Line, `P165` Servo) and across seams (`P186` Relay, `P187` Echo, `P188` Request–Grant), material and qualitative words propagate with measurable latency and optional coarsening (`P189`).
- **Collected object (quiescent gestalt):** Inside a single judgement—pins (`J`), timeless agreement joins (`A`), or a machine read strictly through its published port (`O`)—parts coexist as one unified object.
- **Unification:** A collected object is *frozen potential flow*: a quiescent machine with exposed affordance ports waiting to wake up into active flow when the world interacts with it.

### 4. Emergent Nouns by Stacking Distinguishing Hints (`Container` → `Bucket` / `Room` / `Swimming Pool`)
All three agreed that stacking 3–5 functional hints onto a coarse root reliably sparks the intended noun at a chosen resolution—and that raw capacity numbers alone do *not* separate *bucket*, *room*, and *swimming pool*; what separates them is **whether the boundary moves, what crosses it, and what participants can do inside**:
- **Bucket:** Finite container + single open/reversible mouth (batch fill/pour via `P047`/`P082`/`P090`) + rim spillway (`P086`) + no passive bottom drain + carried/portable as a unit (`P007`).
- **Room:** Fixed bounded interior on a corridor/junction (`P024`/`P029`) + narrow reversible doorway (`P041`) gated by stateful door/lock (`P096` + `P072`) + self-routing occupants who dwell (`P101`) and leave via open decision (`P070`), producing refusal pressure (`P013`/`P129`) when shut or full.
- **Swimming Pool:** Large fixed basin with maintained/circulating water (`P006` + `P163` + `P086` + `P036`) co-located via pin (`J` / `P008`) with a separate discrete swimmer space admitted only while water is deep enough (`P072`/`P160`).
- **Other emergent nouns sketched:** *Canal Lock* (verified live in Claude's response), *Airlock*, *Drawbridge*, *Thermostat / Air Conditioner*, *Bank Account / Credit Line / Escrow*, *Elevator*, *Traffic Intersection*.

### 5. Five Shared Missing Ingredients for Everyday Physical Nouns
1. **Mobile / nested containment** — containers that can themselves move as stock while carrying their contents (*bucket, cup, box, cart*).
2. **Typed / multi-kind stock sharing one capacity** — heterogeneous contents without hand-pinning parallel cells for every kind (*drawer, room with people + furniture*).
3. **Relative scale calibration** — anchoring capacities/rates against a reference body (e.g., *"person-sized"*) rather than bare integers.
4. **Spatial geometry & material qualia** — open-top vs. walls, over/under crossings, tilt/gravity, and substance distinctions.
5. **Reusable / hierarchical sub-machine instantiation & symbolic local naming** — calling composed templates (*Door*, *Room*) without manual flattening and renumbering.
