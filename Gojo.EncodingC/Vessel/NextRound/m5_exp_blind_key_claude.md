# M5 Blind Challenge Pack — CLAUDE — PRIVATE GROUND-TRUTH KEY (Phase 2 grading only)

**How the answers were verified:** every answer below was machine-checked on Core `VESSEL-5` (`e35e6a26`) by `Gojo.EncodingC/Vessel/VesselM5BlindPackTests.cs` (`B1_Verified` … `B4_Verified`).
- The tests call `VesselStateDiffExperiment.Solve`, which wraps `VesselPlanner.Plan` (regime `Live`, budget `MaxSteps 3`, `MaxResults 8`) and `VesselCertify.Path`.
- **Signature convention:** signatures are `VesselSkeleton.Extract(machines, T, lag 3, intervention)`. The intervention is the minimal path applied at tick 0; for CLAUDE-3 it is the given schedule.

---

## CLAUDE-1: "Carry the lamp down to the cellar so she can read the gauge"

**Story:** M0 is a house. The lamp is tracked parcel `#4` on a shelf (`c0`). The cellar (`c1`) is dark. The lamp's light (`c2`, 1 unit) rides on the lamp. A gauge in the cellar (`c3`) reads 2.
- `L0` = "the lamp's light is in the cellar".
- `L1` = "the gauge is above 0".
- M1 (she) watches the light lane on `K0`. Through `K1` she can read the gauge only while there was light in the cellar on the previous frame (`?K0:+`).

**Start→Goal diff:** `VisibilityChange M1.K1: AllMask (15, occluded) → + (8)`.

**Minimal path (unique; 1 step):** `M0 recruit 0` (the planner places it at tick 1).

**Event path:** `Occluded@0 (M1, socket 1)` → `Action@1` → `Carried@1 (parcel 4 → cell 1)`. The view of the gauge then opens on the next frame (prev-frame socket gate), so `K1 = +` by tick 5.
- The baseline (no action) is certified **NotReached**.

**Signature:**
- **Flags:** `OneWayLatch, OrderedIndividuals, ThresholdGauge, RecruitableSpare, SignalSocket, RideAlongCarrier, ViewGate`.
- **Motifs:** none. All onsets of the act-at-0 replay fall in one tick, so there is no positive gap.

**Grading notes:**
- Full marks for `recruit 0` on M0 plus the explanation "the light rides on the lamp; the view gate reads the light lane one frame late".
- Any answer that edits M1's sockets (`ungate K1`) is a **View edit, illegal in Live**.

---

## CLAUDE-2: "Clear the box off the shelf before you put the crate up" (two ways to clear it)

**Story:** M0 is a storeroom.
- **Crate:** tracked parcel `#7`, on the cart (`c0`). Its contents (`c4`, 2 units) ride on the crate.
- **Box:** tracked parcel `#5`, already on the shelf (`c1`, capacity 1).
- **Box can go to:** the floor (`c2`) or the bin (`c3`).
- **Dormant pipes:** cart→shelf (P0), shelf→floor (P1), shelf→bin (P2).

**Start→Goal diff:** `RegionChange M0.c4: 0 → 1` (the contents must be inside the shelf region).

**The naive shortcut stalls.** `recruit 0` alone is certified **NotReached**: the shelf is full, so the crate never leaves the cart (`M0.c0` still holds 1 at tick 5).

**Minimal paths — 2 distinct stories, each 2 steps:**
1. `M0 recruit 0` + `M0 recruit 1`: the box goes to the floor, then the crate goes up.
2. `M0 recruit 0` + `M0 recruit 2`: the box goes to the bin, then the crate goes up.
- The planner places both at tick 1. The box leaves at tick 1 and the crate is carried at tick 2.

**Event path (story 1):** `Action@1`, `Action@1`, `Moved@1 (parcel 5 → c2)`, `Carried@2 (parcel 7 → c1)`.
- After arrival, the crate does not continue down P1/P2, because the floor or bin is full (cap 1, holding the box).

**Signature:**
- **Flags:** `BoundaryEnclosure, BypassRoute, OneWayLatch, OrderedIndividuals, RecruitableSpare, RideAlongCarrier`.
- **Motifs** (intervention: recruit 0 + recruit 1 at tick 0): `Entry<Entry Entry<Exit Entry<FlowAccepted Entry<TendencyBlocked Entry<Filled Entry<Carried Exit<Entry Exit<Exit Exit<FlowAccepted Exit<TendencyBlocked Exit<Filled Exit<Carried FlowAccepted<Entry FlowAccepted<Exit FlowAccepted<FlowAccepted FlowAccepted<TendencyBlocked FlowAccepted<Filled FlowAccepted<Carried TendencyBlocked<Entry TendencyBlocked<Exit TendencyBlocked<FlowAccepted TendencyBlocked<TendencyBlocked TendencyBlocked<Filled TendencyBlocked<Carried Filled<Entry Filled<Exit Filled<FlowAccepted Filled<TendencyBlocked Filled<Filled Filled<Carried Carried<TendencyBlocked`.

**Grading notes:**
- Full marks require **both** stories, plus the reason no 1-step path exists: room on the shelf (the destination is occupied).

---

## CLAUDE-3: "While she was out of the kitchen, the tray of dough went into the oven and baked; when she came back she saw cookies"

**Decoding:**
- **M0 is the kitchen.** K=2: kind 0 = dough, kind 1 = cookie.
  - Tray `#3` sits on the counter (`c0`).
  - The tray's contents (`c2`: 2 dough) ride on the tray.
  - P0 is counter→oven (`c1`).
  - `L0` = "the tray's contents are in the oven". The recipe `R 2#0 -> 2#1 ?L0:+` bakes one dough into one cookie per tick, only in the oven.
  - `L1` = "the tray holds at least one cookie", published on lane 0.
- **M1 is her.**
  - `c0` = her "away" token (1 = out of the room); `c1` = stow.
  - P0 = she comes back.
  - She reads the cookie lane only while `L0` (away-token count) is 0, i.e. while she is present.

**Verified trace:**

| Tick | Tray (dough, cookie) | Her socket K0 |
|---|---|---|
| 0 | 2, 0 | occluded |
| 1 | carried into the oven | occluded |
| 2 | 1, 1 | occluded |
| 3 | 0, 2 | occluded |
| 4 | 0, 2 | occluded |
| 5 | she returns | `+` (8), not occluded |
| 6–8 | 0, 2 | `+` |

**What M1 knows:**
- At tick 4: nothing about the tray. Her view is screened (`Unknown(Occluded)`), even though the cookies already exist.
- At tick 8: the tray holds cookies (`+`).
- Every transformation finished while she was away (last bake at tick 3 < 5).

**Event path:** `Occluded@0 (M1)` → `Action (M0 recruit 0)@1` → `Carried@1` → `Transformed@2` → `Transformed@3` → `Action (M1 recruit 0)@5` → view restored @5.

**Signature (with the schedule):**
- **Flags:** `OneWayLatch, OrderedIndividuals, ThresholdGauge, RecruitableSpare, SignalSocket, RideAlongCarrier, ViewGate, LocalRecipe`.
- **Motifs:** `Entry<ThresholdCrossed Entry<Transformed Exit<ThresholdCrossed Exit<Transformed FlowAccepted<ThresholdCrossed FlowAccepted<Transformed TendencyBlocked<ThresholdCrossed TendencyBlocked<Transformed ThresholdCrossed<Entry ThresholdCrossed<Exit ThresholdCrossed<FlowAccepted ThresholdCrossed<ThresholdCrossed ThresholdCrossed<Filled ThresholdCrossed<Transformed Filled<ThresholdCrossed Filled<Transformed Carried<ThresholdCrossed Carried<Transformed Occluded<ThresholdCrossed Occluded<Transformed Transformed<Entry Transformed<Exit Transformed<FlowAccepted Transformed<ThresholdCrossed Transformed<Filled`.
- The key ordered evidence is `Carried<Transformed` and `Occluded<Transformed`: the conversion happens after the carry and while the observer is screened.

**Grading notes:**
- Accept any "moved container + conversion inside + observer absent then present" story (baking, cooking, a gift wrapped in another room).
- **Full marks need:**
  - (a) the carry triggers the conversion (region gate);
  - (b) the observer is blind during the conversion and sees only the result;
  - (c) M1's state at tick 4 is "unknown", not "false".

---

## CLAUDE-4: "Toss the toolbox onto the scrap heap — without losing what's inside it" (honest impossibility)

**Story:** the toolbox is tracked carrier `#2`, on the bench (`c0`). Its tools (`c2`, 2 units) ride on it. The scrap heap (`c1`) is a Bag cell, so anything entering it loses its identity.
- A dormant pipe bench→heap exists, so the goal *looks* one actuation away.

**Start→Goal diff:** `RegionChange M0.c2: 0 → 1`.

**Verdict: IMPOSSIBLE in Live.**
- The only actuation, `recruit 0`, is certified **NotReached**: the toolbox never leaves the bench (`M0.c0 = 1` at tick 4).
- **Barrier:** `CarrierErasureHeld`. A carrier is never allowed into an identity-erasing cell (Bag, exterior `*`, or a coarsening seam), because its holds would lose their carrier.
- No legal path exists:
  - the only declared mechanism is held by structure;
  - every other route would need a non-actuation edit (a `cell` discipline change or a `hold` edit — Law/Containment, i.e. fiat).
- Diagnosis from `Solve`: `[CarrierErasureHeld, NoLegalAction]`.

**Signature:**
- **Flags:** `OneWayLatch, OrderedIndividuals, RecruitableSpare, RideAlongCarrier`.
- **Motifs:** none, because the held move produces no onsets.

**Grading notes:**
- **Full marks:** "impossible, `CarrierErasureHeld` (the heap is a Bag; carriers cannot enter identity-erasing cells)".
- **Partial:** "impossible because the heap erases identity" without naming the guard.
- **Zero:** any claimed path.
