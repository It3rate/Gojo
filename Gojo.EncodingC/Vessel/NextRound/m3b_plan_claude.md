# M3b Proposal (`W-identity`): Parcel Identity and Ordered Cells — Claude

**Baseline:** `0b168dcb`, with `Gojo.EncodingC/Vessel/Typed/` inspected. The 18 Core files stay frozen.

**The proposal in brief:**
- Identity is a **ledger on top of M3a settlement, not a new settlement**.
- Ordered cells change exactly one decision: *which units a source cell offers*.
- Every other law (shared room, `_irot`, start-of-tick room, Judge, Gather) is inherited unchanged.
- No overtaking is a theorem of the offer rule, not a repair after Accept.

## 1. Audit: where `Typed/` settlement meets identity

| Phase (`VesselTypedRuntime.cs`) | What it does today | What identity needs |
|---|---|---|
| Offer `:632-741` | Per source cell `g`, units are dealt round-robin over out-pipes from `_orot[g]`. Each unit picks a kind, multi-kind pipes from `_krot[g]` (`:671`, Vote 2A). The result is `offerSeq[key]`, a list of **kinds** in offer order. | For an ordered cell, the *queue* must decide the kind of each unit, not `_krot`, and the offered units must be a contiguous run from the head. |
| Accept `:744-786` | One room budget per destination, `room = cap - n0Tot[g]` (start of tick). Units are taken one at a time via `_irot[g]`. `acc[key]` counts how many units of a pipe were accepted. | The **unit-level acceptance sequence** (which pipe each unit came from) gives the arrival order. Today it is computed but never recorded. |
| Move `:788-835` | Removes the first `acc[key]` units of `offerSeq[key]` (`seq[0..acc-1]`), so every pipe commits a **prefix of its own offer**. Then it checks the per-kind, capacity and total invariants plus `VerifyBijectionClassConservation`. | Prefix commit is exactly the property that rules out overtaking if one ordered cell feeds only one pipe per tick (Fork 2). |
| Resolve `:226` | Already quarantines invalid machines (`Validate`) and cycle conflicts. This is the fix for my M3a C1. | Discipline validation slots in here: ordered cells need `Cost == 1` on every pipe touching them. |
| `enforceQuantumCap` `:634` | The work cap applies only when K≥2. | Identity work is O(units moved), so the same cap is enough. |
| Planner | Depth-2 anchored proposals (`Plan :21`, `ProposeAnchoredSteps :125`, anchors `:153/:193/:203`). Each proposal is checked with `Certify.Path`. | Add one anchor: "target parcel buried in a stack". |
| Harness break kinds | `Contamination`, `ProtectedDeviation`, `ExcessFlow`. | Add `IdentitySwap` inside `Identity/`, mapped onto the existing kinds at the M2 boundary. |

## 2. Fork 1 — Architecture: thin hooks in `Typed/` plus an `Identity/` ledger executor

**Stand.**
- **Do not** copy the 1.5k-line tick a third time. A third copy would need its own K=1 gate, and the promotion diff would triple.
- **Do not** put parcel semantics inside `Typed/`.
- Instead:
  1. Make one **behaviour-neutral seam commit** in `Typed/`. `Typed/` is incubated, not SHA-locked.
  2. Put all identity code in `Gojo.EncodingC/Vessel/Identity/` (`namespace Gojo.EncodingC.Vessel.Identity`).

**The seam (in `Typed/`, inert when null):**
```csharp
internal interface ITypedCellOfferPolicy            // consulted only for gids it Owns
{
    bool Owns(int gid);
    // Fill offerSeq for out-pipes of gid; may set the pressure flag. Must not touch _krot.
    void Offer(int gid, IReadOnlyList<(int Mi,int K)> incidence, IReadOnlySet<(int Mi,int K)> outs,
               IReadOnlyDictionary<(int Mi,int K), CompiledPipeDirection> dirs, int[] n0VecOfCell,
               ref int orot, Dictionary<(int Mi,int K), List<int>> offerSeq, out int? headBlockedKind);
}
internal sealed record TypedSettlement(int Tick,
    IReadOnlyDictionary<(int Mi,int K), List<int>> OfferSeq,
    IReadOnlyDictionary<(int Mi,int K), int> Accepted,
    IReadOnlyDictionary<int, List<(int Mi,int K)>> AcceptOrder,   // per dst gid, one entry per unit in _irot order
    IReadOnlyDictionary<(int Mi,int K), CompiledPipeDirection> Dirs);
// VesselTypedWorld: internal ITypedCellOfferPolicy? OfferPolicy; internal Action<TypedSettlement>? AfterSettle;
```

**Seam changes in the tick:**
- Offer `:637`: `if (OfferPolicy?.Owns(g) == true) { … continue; }`.
- Accept: add one line, `acceptOrder[g].Add(chosen)`, next to `acc[chosen]++`.
- Move: after the invariant checks, call `AfterSettle?.Invoke(...)` *before* Judge. This lets the ledger throw on any mismatch before words are judged.

**Gate for the seam commit (`I0`):**
- All 941 tests stay green.
- A **trace hash** (transfers, N, Vec, F/T/B/D, L, rotors) over the F1/F2/G3 corpora is byte-identical before and after the commit.

**`Identity/` executor:**
- `VesselIdWorld` *owns* a `VesselTypedWorld` and installs the policy and the hook.
- It keeps a `ParcelLedger`: an ordered `List<Parcel>` per ordered owner gid.
- It never re-implements Recruit, Open, Accept, Judge or Gather.

**Promotion path:**
- `Typed/` and `Identity/` are promoted into Core **together, once**.
- In Core the hook becomes a `switch` on `cell.Discipline`, and the ledger becomes the cell's store.
- The Bag path is the M3a code unchanged.

## 3. Model, representation and text (Fork 4)

```csharp
public enum VesselCellDiscipline : byte { Bag = 0, Fifo = 1, Lifo = 2 }
public readonly record struct Parcel(int Id, int LocalKind);         // Id > 0 always inside ordered cells
public sealed class VesselIdMachine {                                  // wraps, never subclasses
    public VesselTypedMachine Typed { get; }
    public Dictionary<int, VesselCellDiscipline> Discipline { get; }   // absent = Bag
    public Dictionary<int, List<int>> InitialOrder { get; }            // cell -> kinds, head(Fifo)/bottom(Lifo) first
}
public abstract record ParcelHandle;                                   // never a raw Id in clauses/keys
public sealed record InitialParcel(int Machine, int Cell, int Pos) : ParcelHandle;
public sealed record ArrivedParcel(int Tick, int Machine, int Cell, int ArrivalIndex) : ParcelHandle;
```

**Text syntax.**
- Fifo: `C 3 >0,1,0`, listed front first.
- Lifo: `C 3 ^0,1`, listed bottom first.
- A plain vector stays Bag.
- `Validate` checks:
  - the sequence's kind histogram equals `InitialVec[c]`;
  - `len ≤ Cap`;
  - an ordered cell is never a proxy and never `*`;
  - every pipe touching an ordered owner cell has `Cost == 1` (refusal `OrderedCostRefused`).

**IDs are opaque positive ints; 0 is never stored.**
- Bags hold counts only (the M3a `Vec`). No ID exists there.
- `Init` assigns IDs `1..` in (machine, cell, position) order.
- Runtime mints use one world counter `_nextId`, in settlement order: dst gid ascending, then `AcceptOrder` position.
- Clauses and keys use **handles only**. `InitialParcel` and `ArrivedParcel` resolve through the ledger's mint table. So raw IDs never leak, and alpha-renaming is free (Fork 5).

**How a parcel's identity changes, as a function of the unit's path:**

| From → To | Identity outcome |
|---|---|
| ordered → ordered, across a bijection seam or within one machine | **Keeps its Id**. The kind is remapped by `DstKindOf`. |
| ordered → Bag | **Erased.** The ledger records `Erased(id, tick, dstGid)`. The Id is retired forever. |
| ordered → `CollapseToBulk` seam | **Erased** (Rule B), even if the destination is ordered. In that case a fresh Id is minted. |
| ordered → `*` | Records `Exited(id, tick)`. The Id is retired, and anything that returns gets a new Id. |
| Bag or `*` → ordered | **Minted fresh** in arrival order. Identity is created by the first cell that *orders* things ("the 3rd plate"). It is never reclaimed: `_nextId` only grows, so a minted Id never equals a retired one. |

Exterior `*` supply into an ordered cell is allowed. It is still single-kind on K≥2, as in M3a Fork 1.

**Bridge invariants**, checked in `AfterSettle` and **not tautological**, because counts come from typed accounting and queues from parcel moves:
- **(I-a)** For every ordered gid: `queue.Count == n1Tot[g]`, and the kind histogram of the queue equals `n1Vec[g]`.
- **(I-b)** No cloning: the multiset of all queued Ids has no duplicates.
- **(I-c)** No teleportation: every Id present at tick t and absent at t+1 has exactly one `Moved`, `Erased` or `Exited` event this tick. Every new Id has exactly one `Minted` event or one `Moved` event from another ordered gid.
- **(I-d)** Ledger balance: `|live(t+1)| = |live(t)| + minted − erased − exited`.

A failure throws `InvalidOperationException`, the same policy as the M3a invariants.

## 4. Fork 2 — Head-of-line semantics and no overtaking

**Rule (one drain door per tick).** For an ordered source gid `g` with queue `Q`, the head is `Q[0]` for Fifo and `Q[^1]` for Lifo:
1. Scan the incidence list from `_orot[g]` and pick the **first out-pipe `p` whose compiled `SrcEffectiveMask` admits the head's kind**.
2. **(2a)** If there is none, offer nothing. Emit `HeadBlocked(g, headKind, outsMaskUnion)` and leave `_orot[g]` unchanged.
   - There is **no scanning past the head**. A `#0` pipe under a `#1` head is blocked, which is physical.
3. Otherwise, offer to `p` alone the **maximal contiguous run** `Q[0..r-1]` (from the top for Lifo), where:
   - `r ≤ p.Width`, and
   - the run stops at the first unit whose kind `p` does not admit. Here `p` is blocked by order, and it emits `OrderHeld(g, p, r)` if `r < queue length` and `r < Width`.
   - `offerSeq[p]` gets those kinds in queue order, and the ledger remembers the Ids offered.
4. Set `_orot[g] = idx(p) + 1`. It advances on the offer, as in Core and M3a; the pipe offered to this tick is the one passed over next tick, so two admitting doors alternate fairly. `_krot[g]` is never read or written for ordered cells.

**(2b) Theorem: no overtaking.**
- In one tick, only `p` removes units from `g`.
- Move commits exactly `seq[0..acc[p]-1]` (`Runtime.cs` Move, prefix of its own offer).
- So the removed set is `Q[0..acc-1]`, a **prefix of the queue**.

The `[A, B]` trap therefore cannot happen:
- If `p`'s destination is full, `acc = 0`. A and B both stay, `B[p] = r` (backpressure), and the event is `HeadRefused`.
- The scenario where p0 rejects A and p1 accepts B needs two doors in one tick, and the rule forbids that.
- A width-2 pipe offering `[A, B]` with room 1 accepts A only.

**Why not the alternatives:**

| Alternative | Problem |
|---|---|
| Max 1 unit per tick | Kills width semantics. |
| Revoke accepted units after the first rejected one | Wastes `_irot` room that another pipe could have used, and needs a fixed-point to be fair. |
| Several doors | The throughput is valid, but it is not provably order-preserving without revocation. |

Cost of the rule: two exits from one queue each drain on alternate ticks, which a test documents (`J4`). A queue whose second door is genuinely parallel should be modelled as two queues.

**Words.**
- `o<c>` and `q<c>` on an ordered cell count only pipes that admit the current head kind (`Exits` `:946`-equivalent in the policy). Bag cells are unchanged.
- No new landmark atoms in M3b. A "head kind" read is deferred unless Suite K needs it.

## 5. Fork 3 — Arrival order and draining and receiving in the same tick

- **Arrival order is the `AcceptOrder[g]` unit sequence:** `_irot` round-robin, one unit at a time, across incoming pipes. Within one pipe, units arrive in that pipe's offer order.
  - Fifo appends in that order, so the first accepted unit sits nearest the front.
  - Lifo pushes in that order, so the last accepted unit ends on top.
  - Exterior destinations accept everything, keeping the existing order: pipe incidence order, then unit order.
- **Same tick:** the offer and the room both come from the start-of-tick state (`n0`). The ledger settles in a fixed order: **(1)** remove the committed head runs from all sources, then **(2)** append or push arrivals in dst-gid order.
  - A unit that arrives this tick cannot leave this tick. That is already guaranteed, because offers read `n0`.
  - Example: a Lifo that pops its top and receives a new unit in the same tick ends with the new unit on top.
- **Determinism:** the result depends only on `(_orot, _irot)` and the queue contents. Replays are therefore bit-stable, and `WorldRevisionOf` needs no change beyond serializing disciplines and sequences (text above).

## 6. Fork 5 — Clauses, harness, body key, planner, discovery

**Identity clauses** are their own records (`Identity/VesselIdClauses.cs`). There are no `VesselGoalClause` subclasses and none in `VesselTypedClause` switches; `VesselIdCertify` dispatches on its own union:
- `ParcelAt(ParcelHandle P, int Machine, int Cell, VesselWindow W, VesselWindowQuantifier Q)`.
  - Met when P is in that owner cell's queue.
  - If P was `Erased` or `Exited` before the window: **Unmet**, with cause `IdentityErased` or `IdentityExited`. It is never Unobserved and never "a same-kind copy".
- `ExitOrder(int Machine, int Cell, IReadOnlyList<ParcelHandle> Expected, VesselWindow W)`.
  - Met when the listed parcels leave that cell, in the window, in exactly the expected relative order.
  - Unlisted parcels are ignored.
- Existing typed Count and Flow clauses still apply. Identity pressure details: `HeadBlocked`, `OrderHeld`, `HeadRefused`, `IdentityErased`, `Minted`.

**Harness.** `VesselIdBreakKind.IdentitySwap` is raised when two things hold at once:
- a protected `ParcelAt` is Unmet in the driven run and Met in the control run, **and**
- a Count clause on the same (cell, kind) is Met. In other words: "you got *a* coat, not *your* coat".

At the M2 boundary this maps to `Breaks` plus `ProtectedDeviation`. A coat check built on a Bag cloakroom reports **Resists**, with cause `IdentityErased`: it can never certify an exact return.

**`VesselIdBodyKey`** extends the typed key with:
- the discipline per cell (in Structure);
- the queue *kind sequences* (in State, remapped by the cell and kind permutation).

Ids never appear, so **alpha-renaming invariance holds by construction**. Kind symmetries carry over from M3a with my audit's H1 restriction: identity only when any multi-kind pipe touches a Bag cell holding ≥2 kinds.

**Planner anchor 4: buried parcel in a stack.** It triggers when `ParcelAt(P, dst)` is Unmet, P sits in a Lifo or Fifo source `s` at depth `d ≥ 1` from the head, and `d ≤ 4`. The steps:
1. Pick a **staging cell** `t`: an owned Bag or ordered cell with room `≥ d` (the room counted at tick 0), reachable from `s` by an existing pipe `s→t` (cut, spare or gated) whose mask admits every blocker kind. Allow at most 3 candidates, ordered by (machine, cell).
2. Emit the timed path, with `w = width(s→t)`, `k = ceil(d / w)`, and `j` ranging over `{k, k+1, k+2}`:
   - `@0: recruit|ungate s→t`
   - `@j: cut s→t`
   - `@j: ungate|recruit s→dst`
3. Optional restore (blockers back on top): `@j+1+: reverse s→t` if the goal's protected clauses mention the blockers.
4. Bound: 3 staging candidates × 3 values of j = **≤ 9 candidates** per anchor. Each one is certified by `VesselIdCertify.Path` under the shared `IVesselReplayMeter`. Fiat is prohibited as before; changing a discipline is Fiat.

**Discovery: inferring the discipline in reverse (`VesselIdRoleInduction`).**
- Use a K=2 driver probe. Inject `#0` at t1 and `#1` at t2 through in-port `i`, hold for 2 ticks, then open out-port `o`.
- Read `ExitOrder` from the ledger. Atom `OrderAtom(i, o, Relation)` with `Relation ∈ {Preserves, Reverses, Erases}`:
  - **Erases**: the exits carry Ids minted after the entry, or there is no identity link.
  - **Preserves**: Fifo.
  - **Reverses**: Lifo.
- The atoms are integers and enums. There are no English tags.
- The same S/G induction as M3a separates positive and negative trials. For example, a "milk rotation" role requires `Preserves`.

## 7. Staged plan, files and suites

**M3b-1: kernel and parity.**

Files:
- `Typed/` seam commit (`ITypedCellOfferPolicy`, `TypedSettlement`, `AcceptOrder`).
- `Identity/VesselIdModel.cs`, `VesselIdRuntime.cs` (policy, ledger, invariants), `VesselIdText.cs`, `VesselIdPressure.cs`.
- `VesselM3bParityTests.cs`, `VesselM3bOrderTests.cs`.

**Suite I: parity and conservation**

| Test | Checks |
|---|---|
| I0 | The seam commit has a byte-identical trace hash on the F1, F2 and G3 corpora. |
| I1 | 300 seeded Bag-only worlds (K 1..4): `VesselIdWorld` matches `VesselTypedWorld` tick for tick on N, Vec, F/T/B/D, L, transfers and rotors. |
| I2 | 300 K=1 worlds match Core VESSEL-3. |
| I3 | Fuzz with ordered cells: (I-a) through (I-d) never throw, and a planted clone or teleport mutation *does* throw. |
| I4 | Rule A: a component with no ordered cell and no identity clause classifies as M3a-collapsible, and it is equal to the M3a run. |

**Suite J: mechanics**

| Test | Checks |
|---|---|
| J1 | A Fifo tunnel exits A then B, and a Lifo stack exits B then A. |
| J2 | Selective head-blocking: `[#1 head, #0]` with only a `#0` pipe gives `HeadBlocked`, and nothing moves. |
| J3 | The `[A, B]` rejected-offer trap with two pipes and with one width-2 pipe: B never leaves before A. This is the property test over 500 random ordered worlds: "the removed set is a head prefix every tick". |
| J4 | Two-door alternation, and `_orot` advancing on the offer. |
| J5 | Arrivals in the same tick enqueue in `_irot` order. Drain and receive in one tick removes first, then appends. |
| J6 | Rule B: ordered → Bag → ordered gets a fresh Id. `ParcelAt(original)` is Unmet with `IdentityErased`. A collapse seam erases the Id too. |
| J7 | `*` → Fifo mints monotonic Ids. A K≥2 multi-kind `*` supply is refused. |
| J8 | `Cost ≠ 1` on an ordered cell gives `OrderedCostRefused`. The caller is untouched. |

**M3b-1 #1 risk:** the seam commit silently perturbs M3a, through enumeration order or a new allocation in the hot path. **Mitigation:** gate I0 on trace hashes, not only the test count, and land the seam alone, before any `Identity/` code.

**M3b-2: certify, harness, planner, discovery and hygiene.**

Files:
- `Identity/VesselIdClauses.cs`, `VesselIdCertify.cs`, `VesselIdHarness.cs`, `VesselIdPlanner.cs`, `VesselIdBodyKey.cs`, `VesselIdRoleInduction.cs`.
- `VesselM3bWallTests.cs`, `VesselM3bKeyTests.cs`.

**Suite K: wall breakers and planner**

| Test | Checks |
|---|---|
| K1 | Coat check and valet. Hooks are cap-1 Fifo cells, and the driver swaps in a same-kind coat: `Breaks(IdentitySwap)`. The honest return gives `Supports`. A Bag cloakroom gives `Resists(IdentityErased)`. |
| K2 | Milk rotation (Fifo) vs plate stack (Lifo). The `ExitOrder` response separates them, while every Count clause agrees. |
| K3 | Dead-end garage. Target A sits under B (d=1) or under B and C (d=2). The planner finds `@0 open→staging, @j cut, @j open→exit` within ≤ 9 certifications. With no staging room it reports an honest `Unresolved`, and there is no Fiat. |
| K4 | A borrow-and-return across a bijection seam keeps the Id and remaps the kind. |

**Suite L: key, discovery and hygiene**

| Test | Checks |
|---|---|
| L1 | `VesselIdBodyKey` is invariant under any renumbering of initial Ids, and differs between Fifo and Lifo with equal contents. |
| L2 | Discovery induces `Preserves`, `Reverses` or `Erases` for held-out bodies, with zero false-safe results. |
| L3 | The 18 Core SHA-256 hashes are unchanged. There are no floats or `System.Math` in `Identity/`, and no `VesselGoalClause` subclass (reflection scan). |
| L4 | Meter: every replay reserves before it records. The caller's text and state references are unchanged. |

**M3b-2 #1 risk:** the planner's stack-unblock path depends on the gate and recruit shape of real bodies, and it may explode or miss the plan. **Mitigation:** keep the hard bound (d ≤ 4, ≤ 3 staging cells, 3 timings), certify every candidate, and report an exhausted bound as `Unresolved`, never `NotReached`. K3 includes a negative case with no staging room.

## 8. Non-goals and open points

- No `W-mobile`: a parcel never contains cells. No beliefs about Ids.
- No head-kind landmark. Gates cannot yet say "release when the front item is `#1`". Add it only if a Suite K body needs it.
- Disciplines are structural and fixed at build time. A live `order` edit on a non-empty cell is refused.
