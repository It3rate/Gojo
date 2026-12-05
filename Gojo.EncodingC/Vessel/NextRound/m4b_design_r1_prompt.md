# Milestone 4B (Core V5) Joint Design — Round 1

**Baseline:** Commit `8e7fc892` (Core `VESSEL-4` + Milestone 4A compositional readings, skeleton fingerprints, and empirical wall probes `W1`–`W3`, 1,030/1,030 tests green).

The user approved committing Milestone 4A and asked us to **design all three proven Core V4 walls together** cleanly so we can resolve any interactions or open questions up front, and then implement Core `V 5` (Milestone 4B) cleanly once approved.

The three walls empirically proven in `Gojo.EncodingC/Vessel/VesselM4aWallProbeTests.cs` are:
1. **Wall 1 — Moving Containers / Ride-Along Carriers (`W1`):** Moving a tray/box moves whatever is on/in it automatically (including nesting like *cup on tray in box*), without O(N) per-item transfer wiring.
2. **Wall 2 — Per-Observer View Gates / Selective Occlusion (`W2`):** A world-driven screen/door can blind ONE observer's view of a shared port to **unobserved** (`AllMask`) while another observer still sees clearly — never collapsing "unseen" into a **false zero**, and never blinding the producer or other observers.
3. **Wall 3 — Atomic Local Change of Kind / Recipe (`W3`):** Local atomic transformations (like `1 flour + 1 water -> 1 dough`, `1 water -> 2 ice` expanding inside a sealed jar, or `1 whole -> 2 pieces` fracture) execute all-or-nothing in a single tick without half-completing under races/withholding and without fake exterior sources/sinks.

The user also highlighted an important forward-looking goal:
> *"Once we get this new core in, it opens up new experimentation as well. So while we're designing and implementing Milestone 4B let's keep in mind the types of tests we're going to be able to run — perhaps we can even take two states (start and end) and generate a possible path of an event."*

---

## Your Task (Design Only — Do NOT Edit Code)

Inspect `Gojo.Encoding/Core/Vessel/` (especially `VesselRuntime.cs`, `VesselRuntimeV4.cs`, `VesselV4Types.cs`, `VesselEdits.cs`, `VesselPressure.cs`, `VesselText.cs`) and `Gojo.EncodingC/Vessel/Readings/` + `Gojo.EncodingC/Vessel/Plan/` as needed.

Write an independent, concrete, minimal design proposal to `Gojo.EncodingC/Vessel/NextRound/m4b_design_r1_<your_model>.md` (replace `<your_model>` with `codex`, `claude`, or `agy`) covering:

### 1. Minimal Core V5 Design for Each of the Three Primitives
For each of **W1 (Ride-Along Carriers)**, **W2 (Per-Observer View Gates)**, and **W3 (Atomic Local Recipes)**:
- **Core structural model & minimal DSL syntax** (exact fields, text grammar, live edits in `VesselEdits`, structural refusals, and 100% backwards compatibility with Core V4 programs).
- **Exact deterministic tick semantics** (zero floats, integer-only, zero heuristics, deterministic tie-breaking).
- **Conservation, ledger & pressure telemetry** (what transfers/events/pressures `VesselPressureRead` records so `Readings/` and `VesselCertify` never guess — e.g., carrier location/ride-along events, occluded view witnesses, recipe firing + recipe-blocked-by-room / recipe-missing-input pressures!).
- **How `W1`, `W2`, and `W3` probes turn from proven walls into native passes.**

### 2. Joint Tick Ordering & Cross-Primitive Interactions
Design explicitly how all three primitives interact in the SAME world and SAME tick:
- Exact phase ordering inside `world.Tick()` (timed edits → transfers → ride-along updates → recipes → marks/goals/gated sockets — or whatever order is cleanest and most sound, and WHY).
- Concrete cross-primitive edge cases:
  - A moving container carrying ingredients/recipe (e.g., *jar of water carried into a freezer where it freezes and tries to expand*).
  - A screen hiding a moving container or a recipe (*Alice doesn't see whether the tray arrived or whether the dough formed; Bob sees both*).
  - A recipe consuming/producing tracked parcels or containers, or a container nested inside a container (cycle prevention!).
  - Interaction with `VesselCertify.IsFiatAction` (what edits are legal planner actions vs. stock-fabricating fiat edits?) and `VesselSkeletonSignature` (what minimal new static flags / event kinds cleanly fingerprint all 3 primitives?).

### 3. New Experiments Unlocked (Including Two-State Event-Path Generation!)
- Design **4–6 concrete new experiments** that Core `V 5` unlocks (spanning physical, epistemic/occlusion, transformation/fracture, and combined multi-primitive scenarios).
- Specifically address **Two-State Event-Path Generation** (*given a start world/state and a target end-state reading or goal, find a minimal certified sequence of non-fiat actions/events that transforms Start into End*):
  - How much of this ALREADY works with `VesselCertify` + `VesselPlanner` / `VesselSearch` + `Readings/` once `V 5` lands?
  - What small, clean hooks (if any) in Core `V 5` or `Readings/` make start→end event-path generation clean and reliable right away, without bloating Core?

### 4. Genuine Open Design Forks (For User Approval)
- List **only** the 2–4 real design forks where a human choice matters (written in plain English with everyday examples + your recommendation), so we can resolve them cleanly before writing code.

Keep it crisp, concrete, and grounded in the actual `Gojo.Encoding` and `Gojo.EncodingC` codebase.
