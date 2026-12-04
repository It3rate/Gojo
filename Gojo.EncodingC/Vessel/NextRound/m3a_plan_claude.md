# Milestone 3a Proposal — Claude (`M3a-0` dual stitching + `W-typed` shared-capacity kernel)

**Baseline:** worktree at `3448ac57`. Line numbers are file-local in `Gojo.Encoding/Core/Vessel/`.

**Thesis.** The safest way to build a bit-identical typed kernel *without touching Core* is to **re-implement only settlement**: recruit, moves, offer, accept, move, and building the new state. Everything else is **delegated to Core's public API on a shadow `VesselWorld`** built over each typed machine's total projection, called *Base*:
- word evaluation (`Word`, `Gated`, `Step`, `Ends`);
- landmark, goal and join judgement (`Judge`);
- socket gathering (`Gather`).

This cuts the parity surface from about 1,460 lines to about 250. It also makes the Rule A collapse theorem a one-line differential: the typed world against Core run on the totals.

---

## 1. Audit: the VESSEL-3 settlement law the typed kernel must match exactly at K=1

### Resolve (`VesselRuntime.cs:640-741`)

**Global cell ids:**
- `Gid` is assigned **machine-major, then cell-minor, to owned (non-proxy) cells only** (`:649-660`).
- A bound proxy aliases the owner's gid, but only if the peer lane exports an *owned* cell (`:662-690`).
- A formal or dangling proxy gets gid `null`.

**Pipes that never run (`Skip`):**
- A pipe touching a null-gid proxy is put in `Skip` (`:704`).
- **One taker per owned cell:** the first machine to touch a proxied cell, in machine-major/pipe-minor scan order, keeps it. A pipe from any *other* machine touching that cell is put in `Skip` (`:715-727`). Several pipes of the same machine may all take it.

**Rotors:**
- `_orot` and `_irot` are zeroed per gid (`:739-740`).
- `Reresolve` keeps rotor positions by `(mi, ci)` across structural edits (`:614-637`).

### Init (`:757-775`)

1. `FreshState`.
2. `Judge(st, null)`.
3. `Gather`.
4. Reset `G`, `R`, `S`.
5. `Judge(st, null)` again.

### Tick (`:832-1052`). The order matters, and so does every tie-break.

1. **Recruit (`:834-847`).** A spare that is `!Active && !Skip` with a non-empty `Recruit` list, whose gates **all** `Holds` on the *current* state, gets `Active = true`. The change is latched and the pipe runs this same tick.
2. **Moves (`:849-869`).** A pipe that is `Active && !Skip && Gated` and has `Step ≠ 0` gets an entry in `moves[(mi,k)] = (srcGid, dstGid, step)`.
   - `Step` (`:89-97`): with no `Use` the word is `After`; `Neg` reorients it; an At-word or an ambiguous word gives 0.
   - `Ends` (`:102-103`) swaps the ends when the step is negative.
3. **Incidence (`:871-886`).** `inc[g]` lists **every Active, non-Skip pipe touching g**, in machine-major/pipe-minor order, de-duplicated when A and B resolve to the same gid.
   - **It includes pipes that are gated shut or have step 0.**
   - Rotor positions index this list, so the list must be rebuilt identically, not filtered.
4. **Offer (`:889-932`).** This runs only for a cell g that has at least one outgoing move. Note the `continue` before the rotor at `:897`: **`_orot[g]` does not advance when g has no outgoing moves.**
   - An exterior source (`cap == null`) offers the full `Width` and skips the rotor.
   - Otherwise, set `left = n0[g]` and `pos = _orot[g] % |inc[g]|`. Repeat:
     - scan cyclically for an outgoing key with `offer < Width && Cost ≤ left`;
     - then `offer++`, `left -= Cost`, `pos = hit + 1`.
   - This is **unit-by-unit round-robin**. `_orot[g] = pos` is stored afterwards.
5. **Accept (`:934-976`).** For each g with incoming moves:
   - An exterior destination accepts everything offered.
   - Otherwise, `room = cap − n0[g]` (**room at tick start**: room freed this tick is not usable). Set `pos = _irot[g] % |inc[g]|`. While room remains, pick the next key with `want > 0`, then `acc++`, `room--`, `pos = hit + 1`.
6. **Move (`:978-1009`).**
   - A finite source pays `acc·Cost`; a finite destination gains `acc`. **With `Cost > 1`, stock is not conserved.**
   - Invariants that throw: `0 ≤ n ≤ cap`, the accounting delta, and `acc ≤ offer`.
7. **New state (`:1011-1043`).**
   - Proxies keep `N = 0` (`:1020`).
   - `F = acc·step`, `T += F`, `B = offer − acc`, and `D = Width − offer` only for a finite source, else 0.
8. **Judge (`:1046-1047`)**, using `prev`, so the hysteresis edge, the `Jumps` counter and goal ledgers all advance. Then **Gather (`:1050`)**, which gives the 1-tick socket latency.

### Other laws

- **Timed edits** apply *before* their tick (`VesselVerifier :1364-1370`, `VesselPressure.Apply`). Edits at tick 0 apply before `new VesselWorld`.
- **Atoms (`:137-177`):**
  - `n` and `m` read counts through the world (they return null on an exterior);
  - `p` sums over the pin group;
  - `o` and `q` evaluate `Exits` on totals;
  - `f`, `t`, `b`, `d`, `g`, `r` and `s` read the per-pipe or per-goal state.
- **Stitch (`VesselStitch.cs:67-117`)** is atomic. `Check` (`:119-164`) and `CheckTakers` (`:166-203`) refuse before anything is built, and the parts are cloned, never mutated.
- **Pressure (`VesselPressure.cs:89-480`):**
  - It snapshots `n0` and caps before `Tick` (`:150-157`).
  - It classifies each pipe in this order: Skip, spare, gate, step.
  - A **B** event is `BlockedByRoom` when the start room is 0, `RoomContested` when there are two or more incoming moves, and `RoomShort` otherwise (`:322-340`).
  - A **D** event is `SourceContested` when there are two or more outgoing moves, and `ShortAtSource` otherwise (`:342-360`).
  - Transfers come from `st.F` resolved through `world.Cells` (`:363-378`).
- **Diff:** `VesselDiff.Lane(int, VesselProjectedValue, VesselProjectedValue)` (`VesselDiff.cs:273-347`) is **public**, and typed diffs reuse it unchanged.

### What we can and cannot reach from `EncodingC`

There is **no `InternalsVisibleTo`**, so `Gid`, `Skip`, the rotors and `Count`/`CapOf` are off-limits.

What is public: `Judge`, `Gather`, `Init`, `FreshState`, `Word`, `Gated`, `Step`, `Ends`, `Atom`, `State` (settable), `VesselEdits.TryApply`, `VesselDiff.Lane`, `VesselProject.WorldRevisionOf`, and the `VesselPressure` and `VesselAcceptedTransfer` constructors.

`Judge` reads counts through `machine.World`. That is set by the public `VesselWorld` constructor and read from `State.N`, which we may write.

---

## 2. M3a-0: dual-stitching conformance (no substrate change)

**Helper:** `Gojo.EncodingC/Vessel/Nouns/VesselDualCheck.cs`

```csharp
public sealed record VesselDualReport(bool Dual, IReadOnlyList<int> UnmatchedProtected,
    IReadOnlyList<int> UnmatchedResponse, bool DrivenTransfersEqual, bool CanonicalRevisionEqual);
public static class VesselDualCheck {
    // S: body B, drivers D. S*: body = D (roles swapped), drivers = B; clauses re-indexed by the machine permutation.
    public static VesselDualReport Check(VesselFacetSlice s, VesselMachine body, VesselFacetBinding bind,
        VesselFacetSlice sDual, VesselMachine dualBody, VesselFacetBinding dualBind,
        IReadOnlyList<VesselGoalClause> protectedOnBody, IVesselReplayMeter meter);
    public static uint CanonicalRevision(IReadOnlyList<VesselMachine> assembly, int ticks, IReadOnlyList<VesselTimedEdit> e);
}
```

**What it checks:**
- **Driven runs only.** The control runs legitimately differ, because a different side is inert.
- The transfer multisets must be equal after mapping machine indices through the swap permutation.
- `CanonicalRevision` orders the machines by `VesselBodyKey.Structure` before `WorldRevisionOf`.
  - A raw `WorldRevision` **cannot** be equal, because the harness puts the body at index 0. I state this up front so nobody "fixes" the test by weakening it.
- A clause is dual when a protected clause of S on B, re-indexed, equals a response clause of S\* on driver B, and both certify the same `Met`/`Unmet` status.

**Fixtures (all VESSEL-3):**
- **Buyer:** wallet `C 3 3`, bag `C 2 0`, plus `C ?` slots.
- **Seller:** till `C 9 0`, stock `C 2 2`.
- **The exchange:** wallet → till and stock → bag, each 1 per tick, each through a proxy in the opposite direction.

**Rejected alternative:** `Orient` is **not** the perspective flip, because it mirrors words and leaves material direction alone. Test E5 locks this in.

---

## 3. M3a-1: the shared-room typed kernel and the K=1 parity gate

All code is in `Gojo.EncodingC/Vessel/Typed/` (`namespace Gojo.EncodingC.Vessel.Typed`). Core is untouched.

### 3.1 Model (`VesselTypedModel.cs`)

```csharp
public sealed class VesselTypedMachine {
    public VesselMachine Base { get; }              // totals projection: Cap, InitialN = Σk, pipes, marks, ports, sockets
    public int Kinds { get; }                       // 1..4, default 1
    public List<int[]> InitialVec { get; }          // per cell, length Kinds; Σ == Base.InitialN[c]; proxies all-zero
    public List<int> PipeMask { get; }              // per pipe, local bitmask; default (1<<Kinds)-1
    public List<VesselKindMark> KindMarks { get; }  // typed landmarks n<c>#<k>, realised as ghost cells (3.5)
    public VesselTypedMachine Clone();
}
public readonly record struct VesselKindMark(int Mark, int Cell, int Kind, int GhostCell);
```

- **Rule:** `Base` is always a valid VESSEL-3 machine. It is the K=1 collapse, and it is what Rule A compares against.
- **Validation (as refusals, never exceptions):**
  - `1 ≤ Kinds ≤ 4`;
  - `Σ InitialVec[c] ≤ Cap[c]`;
  - masks are non-empty and within range;
  - **`Cost > 1` is only allowed on a single-kind mask when `Kinds ≥ 2`**. This keeps "Σ ≥ Cost" and "some kind ≥ Cost" from disagreeing, and Rule A depends on it.

### 3.2 Text (`VesselTypedText.cs`)

The typed reader is a **superset reader**. It strips the typed tokens and passes the rest, line by line, to Core's public `VesselText.TryParsePipe` and `TryParseLandmark`.

| Typed form | Meaning |
|---|---|
| `M [-] #<K>` | Kind arity for the machine. |
| `C <cap> <v0>,<v1>,…` | Per-kind initial counts. |
| Pipe suffix `#<k>[,<k>]` | Kind mask. |
| Landmark `L n<c>#<k> <m> [h] [edge]` | Count of one kind in a cell. |

- With no typed tokens, the reader returns exactly what `VesselParser.Parse` returns (test F12).
- **Seam kind maps are API data on bindings, not text**, just as Core bindings are not text.

### 3.3 Stitch with kind maps (`VesselTypedStitch.cs`)

```csharp
public sealed record VesselTypedBinding(VesselBinding Core, IReadOnlyList<int>? KindMap, bool DoseDeclaration = false);
//   KindMap[proxySideKind] = ownerSideKind (length = Kinds of the proxy machine). null => identity (both sides must have equal K).
public enum VesselKindSeamKind { Bijection, CollapseToBulk, DoseDeclaration }
public sealed record VesselTypedStitchResult(bool Ok, IReadOnlyList<VesselTypedMachine> Machines,
    VesselStitchWitness? Witness, IReadOnlyList<VesselKindSeamKind> SeamKinds, IReadOnlyList<VesselStitchRefusal> Refusals);
```

**Steps:**
1. Run Core `VesselStitch.Stitch` on the `Base` machines. A Core refusal is a typed refusal.
2. Classify each material seam:
   - **Bijection:** equal K and a permutation.
   - **CollapseToBulk:** the owner has K=1 and the map is many-to-one (Rule B, the slurry case).
   - **DoseDeclaration:** the proxy side has K=1 and maps injectively into one owner kind.
     - **This is my one clarification of the consensus.** It does not create information *out of* bulk. It is an explicit, witnessed assertion that this bulk *is* pure kind j.
     - M2 evidence obtained through it is flagged `ConditionalOnDose`.
   - **Anything else is refused.** That includes one-to-many and the non-injective/non-surjective mixes.
3. **Cycle consistency:**
   - Build a union-find over nodes `(machine, kind)`, joined **only along bijection seams**.
   - If any machine has two of its kinds in one class, that is transmutation around a cycle, so refuse with "kind cycle conflict".
   - Collapse and dose edges are directional. They are not unioned, so they cannot erase a typed machine's separation.

### 3.4 Fork 3: precompiled per-pipe translation, not world normalisation

Each machine's cells stay in **owner-local kind space**. In `Resolve`, each runnable pipe direction compiles two tables in the source owner's kind space:

| Table | Contents |
|---|---|
| `SrcKinds` | The bitmask image of the pipe's mask under φ(pipe machine → source owner). |
| `DstKindOf[]` | For a source-owner kind j: `φ_dst(φ_src⁻¹(j) ∩ mask)`. |

- `DstKindOf[j]` must be a single kind for every j in `SrcKinds`. Otherwise the pipe is put in **Skip**, with typed refusal `UntranslatableKind`.
- A pipe with `Use` can reverse at runtime, so it must compile in both directions or it is skipped. Pipes without `Use` have a fixed direction (`Step :89-97`).

**Why not normalise to world-wide kind ids at `Init`:**
- Unioning across a many-to-one seam would merge the typed side's kinds, which destroys exactly the separation a filter needs.
- It would also recreate a hidden global vocabulary.

The tables cost O(K) per pipe, are built once, and need zero translation work per transfer.

### 3.5 World and settlement (`VesselTypedWorld.cs`)

```csharp
public sealed class VesselTypedWorld {
    public VesselTypedWorld(IReadOnlyList<VesselTypedMachine> machines, IReadOnlyList<VesselTypedBinding> seams); // clones; never mutates caller
    public IReadOnlyList<VesselTypedRefusal> Refused { get; }   // typed structural refusals (enum-coded, no parsing)
    public int[][] Vec(int gid);                                  // per-kind counts, owner-local
    public void Init(); public void Tick();
    internal VesselWorld Shadow;                                  // Core world over the Base machines: Judge/Gather/Word/Gated/Step source of truth
}
```

**Resolve replica:**
- Rebuild `Gid`, `Cells` and `Skip` exactly as in §1.
- **Parity check (F1):** our count of skipped pipes and unbound proxies equals Core's `Refused.Count` and `Unbound.Count` on the shadow world. These are counts only; no strings are parsed.
- The typed-only skips (`UntranslatableKind`, unselective `*` supply on K≥2, `Cost > 1` mixed) are added on top.

**Each tick:**
1. **Recruit:** replicate `:834-847` on `Base` pipes, using `m.Word(...)` and `VesselWords.Holds`.
2. **Moves and incidence:** replicate `:849-886`, using `m.Gated`, `m.Step` and `VesselMachine.Ends` from Core.
3. **Typed offer, for a finite source g with outgoing moves:**
   - Set `left[k] = n0[g][k]` and `pos = _orot[g] % |inc|`.
   - A key is **eligible** iff `offer < Width` and some `k ∈ SrcKinds(key)` has `left[k] ≥ Cost`.
   - On a hit, choose the kind (§5, Fork 2), then `offer++`, append k to `seq[key]`, `left[k] -= Cost`, `pos = hit + 1`. Store `_orot[g]` afterwards.
   - **At K=1** this is literally the condition `Cost ≤ left`.
   - **Exterior source:** `offer = Width`, and every unit takes the pipe's single kind (§5, Fork 1).
4. **Typed accept, for g with incoming moves:**
   - Set `room = cap − Σk n0[g][k]`. **One room budget across all kinds** (the A10 law).
   - Run the `_irot` rotor exactly as at `:950-975`.
   - Each accepted unit of a key consumes the **next element of `seq[key]` in offer order**. This is only this tick's offer order; it carries no identity.
   - Refused units never left the source.
5. **Move:**
   - The source pays `Cost` units of kind k for each accepted element.
   - The destination gains 1 unit of `DstKindOf[k]`.
   - An exterior side keeps no vector.
   - Invariants, which **throw** exactly as Core does: per-kind `n ≥ 0`, `Σ ≤ cap`, the total-accounting delta, and `acc ≤ offer`.
   - **Per-kind conservation:** for each kind, the change equals what crossed exteriors and translation edges, with cost losses booked to the paying kind.
6. **New state:** build each Base machine's new `VesselMachineState` exactly as in `:1013-1043`.
   - `N` holds totals for owned cells and 0 for proxies.
   - **Ghost cells** hold `n0[c][k]` for each typed landmark.
7. Call `m.Judge(nst, prev)` for every machine, then `Shadow.Gather()`. This is Core's own code, so words, goals, joins, edges and `Jumps` match by construction.

**Ghost cells** (typed landmarks `n<c>#<k>`):
- Each one is an extra owned cell **appended after the real cells** of its machine in `Base`.
- It has cap = `Cap[c]` (or `null` when the kind read is ambiguous through a collapse seam, which yields `AllMask`, an honest unknown).
- It has no pipes and is never exported. Its mark is rewritten as `L n<ghost> <m>`.
- Appending keeps every real local index unchanged. Gid shifts for later machines do not affect rotor semantics, because rotors index incidence lists, not gids.
- Ghosts are hidden from typed projections, keys and writers.

**Kind-blind atoms in M3a:** `o` and `q` stay on totals. `q` on a selective pipe can therefore over-report payability. Typed `q#k` is deferred.

### 3.6 Edits (`VesselTypedEdits.cs`)

- **K=1 machines:** every edit is delegated to `VesselEdits.TryApply` on `Base`.
- **K≥2 machines:** these typed verbs maintain the side tables, then delegate:
  - `fill <c> <v0>,<v1>`
  - `add|spare <a>-<b> <w> … #<mask>`
  - `cell <cap> <v0>,<v1>`
  - `mask <pipe> #<mask>`
  - `landmark n<c>#<k> <m>`
- Index-stable Core verbs are delegated unchanged: `cut`, `recruit`, `reverse`, `reorient`, `width`, `cost`, `gate`, `ungate`, `use`, `retarget`, `cap`, `pin`, `mark`, `res`, `agree`, `goal`, `want`, `invert`, `negate`, `watch`, `socket`, `plug`.
- Bare `fill c n` on a K≥2 cell is refused, because its composition is ambiguous.

### 3.7 Pressure, projection and diff

**`VesselTypedPressure.Record`:**
- It returns the **Core `VesselPressureTrace`**, built with the public constructors. At K=1 it is identical to `VesselPressureRead.Record` (F1).
- It also returns `IReadOnlyList<VesselTypedTransfer>`, with fields `(TransferIndex, SrcKind, DstKind)` in owner-local kinds and the per-kind amount.
- It also returns `IReadOnlyList<VesselTypedPressureDetail>`, which splits Codex's distinct witnesses:

```csharp
public enum VesselTypedPressureKind {
    KindAbsentAtSource,   // ShortAtSource and the masked kinds total 0 while the cell holds other kinds
    RoomTakenByOtherKind, // B > 0 and the room was taken this tick by units of other kinds
    UntranslatableKind,
    DoseConditional
}
```

**Projection and diff:**
- `VesselTypedLaneRef(Machine, Cell, int? Kind)` records count lanes, where `Kind == null` means the total.
- Diffs reuse `VesselDiff.Lane` with `VesselLaneValue.Count(v)`.
- **A kind omitted from the projection is `Unobserved`, never 0.** A known kind with observed zero is a real sample.
- Equal totals with a changed mix show up as `Unchanged` on the total lane and `Changed` on the kind lanes. Test F13 locks this.

---

## 4. M3a-2: unselective bulk pipes, exact collapse, and thin M1/M2 integration

**Bulk draws:** an unselective pipe (a mask with two or more kinds) takes its kind from the source cell's `_krot[g]` (§5, Fork 2).

**Rule A collapse analyser (`VesselTypedCollapse.cs`):**
- Components are formed by material seams.
- A component is **selective** iff it contains any of:
  - a pipe mask ≠ all kinds;
  - a ghost (typed) landmark;
  - a typed clause naming one of its cells;
  - a single-kind `*` supply;
  - a dose seam.
- **The theorem:** in a non-selective component, `Cost = 1` holds on every mixed pipe (enforced in §3.1). Eligibility (some k with `left[k] ≥ 1`) is then equivalent to `Σ ≥ 1`, and accept depends only on Σ. So **the totals, F, T, B, D, words and transfers equal Core run on `Base`**.
- G3 checks this differentially over random programs.
- At runtime, a non-selective component may skip vector bookkeeping, but only after G3 is green.

**`VesselTypedCertify.Path`:**
- Supports `VesselCountClause`, `VesselFlowTerm` and `VesselWordClause`, plus two new typed records:

```csharp
public sealed record VesselKindCountClause(VesselLaneRef Lane, int Kind, VesselTickWindow Window,
    int? Min = null, int? Max = null, VesselWindowQuantifier Quantifier = VesselWindowQuantifier.All) : VesselGoalClause;
public sealed record VesselKindFlowTerm(int Machine, int? Cell, int Kind, int Direction,
    VesselTickWindow Window, int MinAccepted = 1, int? MaxAccepted = null) : VesselGoalClause;
```

- Any other clause kind is a `Refused` term, which classifies as Untested and never as Supports.
- It reserves through `IVesselReplayMeter` before every typed recording, using the M2 pattern.
- It returns a Plan `VesselPathCertificate`, so the **M2 `VesselCollateralClassifier` is reused unchanged**.
- Contamination is simply a protected `VesselKindCountClause` (for example "the collector holds #1 at most 0"), which yields `ProtectedDeviation`. There is no new collateral kind.

**`VesselTypedPlanner`** is a thin bounded search, not a fork of `VesselPlanner`:
- **Anchors come only from failing typed terms.** A `BlockedByRoom` or `RoomTakenByOtherKind` on cell c, for a wanted kind k, proposes `add c-x w #j` for each kind j ≠ k actually present in c, toward an existing exterior or sink. This is A10's "drain #1 to unblock #0".
- `KindAbsentAtSource` or a contamination failure proposes `mask p #k` on pipes incident to the failing cell. This is B05's selective routing.
- Branching is **O(K × anchors)**, never 2^K. Depth is at most 2. It shares `VesselPlanBudget` and the meter.

**`VesselTypedBodyKey`:**
- WL colour refinement on `Base` (reusing `VesselBodyKey` as a prefilter), then the minimum serialisation over the **local kind permutations** (≤ 24), applied consistently to vectors, masks and kind marks.
- Seam maps belong in the assembly key, not the body key.

**`VesselTypedSlice` and harness:**
- `VesselFacetSlice` plus a per-port `KindMap` (the seam map at the binding) and typed response or protected clauses.
- The harness is a typed twin of M2's `Evaluate` (paired driven and control runs) that calls `VesselTypedCertify`.

**`VesselTypedRoleAtoms`:**
- `ReachKind(port, k)`, `LeakKind(k)`, `SharedRoomClog(cell)`. The last one is a `RoomTakenByOtherKind` witness in a driven run that is absent in control.
- They plug into M2's existing S/G hitting-set machinery as extra universe atoms. **Discovery is capped at K ≤ 2.**

---

## 5. Firm stands on the four forks

**Fork 1: exterior `*` supply.** A pipe drawing from `*` on a machine with K ≥ 2 **must carry a single-kind mask**. An unselective `*` supply on K≥2 is a typed refusal (Skip).
- `*` holds no composition, so a mixed draw would invent one. That breaks Rule B.
- A mixed stream is written as **two single-kind supply pipes**, which makes the composition per tick explicit (`Width` each).
- `*` as a *sink* accepts every kind and books it per kind.
- At K=1, the mask is {0} and the behaviour is identical.

**Fork 2: `_krot` advances per unit, inside offer.**
- `_krot[g]` belongs to the **cell**, so all pipes leaving one stirred cell see one mix, not private mixes.
- When an unselective key wins a unit (chosen by `_orot` exactly as today), take the first kind cyclically from `_krot[g]` with `k ∈ SrcKinds(key)` and `left[k] ≥ Cost`, then set `_krot[g] = k + 1 (mod K_g)`.
- Selective single-kind keys neither read nor advance `_krot`.
- **Parity:** at K=1 there is only kind 0. `_krot` is always 0 and is never stored in any Core-visible state. The pipe choice is still made purely by `_orot`, so the offer sequence is identical.
- **No starvation:** a kind with stock is chosen within K units for every unselective pipe. Units refused at accept stay at the source, so advancing on offer cannot lose stock.
- Advancing on acceptance would couple the kind order to downstream room. That is non-local and order-dependent, so I reject it.

**Fork 3: precompiled per-pipe translation (§3.4).** I reject world normalisation because it erases many-to-one boundaries and recreates a global vocabulary. Union-find is used for **validation only**.

**Fork 4: typed clauses are new records, not new fields.**
- `VesselKindCountClause` and `VesselKindFlowTerm` live in the `Typed` namespace. M1 and M2 records, `SliceKey`, `CanonicalPathKey` and the profile keys therefore stay byte-stable.
- Edits are anchored to the failing kind (§4), at O(K) per anchor.
- Role atoms: `ReachKind`, `LeakKind`, `SharedRoomClog`. That is enough for all four targets:

| Target | What it needs |
|---|---|
| A10 | Room plus a drain edit. |
| B05 | A mask edit plus a kind landmark gate. |
| Coffee filter vs colander | A mask, with the contamination clause as protected. |
| Gravy separator vs top-pour jug | A bottom pipe `#0`, versus a top pipe `#1` while `n0#1 > 0` and then `#0` (the separation line is built from `L n0#1 0` and gates). |

---

## 6. Acceptance matrix: Suites E–H

**E: dual stitching (`VesselM3aDualTests.cs`), M3a-0**

| Test | What it checks |
|---|---|
| E1 | Buyer↔Seller: the driven transfer multisets are equal under role swap, and the canonical revisions are equal. |
| E2 | Each protected buyer clause re-indexes to a seller-dual response clause, with the same certified status. |
| E3 | Farmer→Grocer→Customer: every adjacent pair swap is dual, and the chain composite transfers are invariant. |
| E4 | Asymmetric controls report `Dual = false` with the exact unmatched clause indices: a gift with no return leg, and a seller who keeps a receipt copy through an internal pipe. |
| E5 | Flipping `Orient` alone changes the words and leaves the transfers alone, so it is **not** a perspective flip. |
| E6 | The caller's machines are unchanged after each check. |

**F: kernel and parity (`VesselM3aKernelTests.cs`, `VesselM3aParityTests.cs`), M3a-1**

| Test | What it checks |
|---|---|
| F1 | **K=1 parity** on every VESSEL-3 program in the Core test fixtures and the 36-item / 72-probe corpus, with timed edits. Per tick: `N`, `F`, `T`, `B`, `D`, `L`, `K`, `GWord`, `Jumps`, the full Core pressure trace (events and transfers) and the Refused/Unbound counts must all be equal. |
| F2 | The same comparison on 500 seeded random programs: 1–3 machines, proxies, spares, `Use` and `Cost` included. |
| F3 | Shared room: one free slot and two incoming offers of different kinds. Exactly one wins, the loser keeps its stock, and `_irot` alternates the winner across ticks. |
| F4 | Property check: per kind `n ≥ 0`, `Σ ≤ cap` and per-kind conservation hold every tick. |
| F5 | A `#1` pipe from a cell holding only `#0` gives Core `ShortAtSource` plus `KindAbsentAtSource`. |
| F6 | When room is lost to a rival kind, the detail is `RoomTakenByOtherKind`. |
| F7 | Seams: a bijection swap round-trips; many-to-one goes into bulk; one-to-many is refused; a cycle conflict is refused; a dose declaration is accepted and witnessed. |
| F8 | `n0#1` gates a pipe with exactly 1-tick latency, the same as an untyped landmark. |
| F9 | Kind relabelling (permute a machine's kinds together with its maps and masks) gives identical results under the relabel. |
| F10 | No caller mutation, and no exceptions on malformed input (refusals are data). |
| F11 | Meter: reserve before record; exhaustion gives Untested. |
| F12 | A typed reader with no typed tokens produces the same result as `VesselParser.Parse`. |
| F13 | Equal totals with opposite mixes: the total lane is `Unchanged` and the kind lanes are `Changed`; an omitted kind is `Unobserved`. |

**G: bulk and slurry (`VesselM3aBulkTests.cs`), M3a-2**

| Test | What it checks |
|---|---|
| G1 | `_krot` round-robin from a 2:2 cell yields `#0,#1,#0,#1`. |
| G2 | Two unselective pipes leaving one cell share a single `_krot`. |
| G3 | **The Rule A theorem:** in 300 random non-selective components, typed equals Core run on `Base` (all fields from F1). |
| G4 | Adding one mask flips the analyser to selective, and only that component. |
| G5 | A one-to-many seam gives an Untested slice; a dose-declared slice gives Supports flagged `ConditionalOnDose`. |
| G6 | An unselective `*` supply on K≥2 is refused. |
| G7 | Unselective `Cost > 1` on K≥2 is refused. |

**H: integration (`VesselM3aIntegrationTests.cs`, `VesselM3aHygieneTests.cs`), M3a-2**

| Test | What it checks |
|---|---|
| H1 | A10: a hold full of `#1` blocks the `#0` intake, and the typed planner finds "drain `#1`, then load `#0`" within budget. |
| H2 | B05: the planner masks the reject route `#1` and the accept route `#0`. |
| H3 | Coffee filter **Supports**; the colander **Resists** (the kind-flow clause fails). With contamination set as protected instead, the colander gives **Breaks / ProtectedDeviation**. |
| H4 | Gravy separator vs top-pour jug: my blind item L4, which M2 could not separate, now gives Supports vs Resists. Their typed keys differ while their `Base` keys stay equal. |
| H5 | Kind-relabelled twins share a typed key; a near-miss with the mask flipped does not. |
| H6 | S/G induction recovers `{ReachKind(out,#0), ¬ReachKind(out,#1)}` from mixed harness trials, with no English. |
| H7 | The hygiene scan now covers `Typed/`: no floats or `Math`, no string literals in kind positions, no `.Lens` reads, and no refusal-string parsing. |
| H8 | Regression gate: 899/899 tests, the 36/36 (72/72) corpus, and the 18-file SHA lock all unchanged. |

---

## 7. Staged plan, files, and the main risk per stage

### M3a-0 (2 files)

- **Files:** `Nouns/VesselDualCheck.cs` and `VesselM3aDualTests.cs`.
- **Exit:** E1–E6 pass.
- **#1 risk: a tautological dual.** For example, comparing a run against itself, or loosening equality until anything passes.
- **Mitigation:**
  - E4's asymmetric controls must *fail* duality with exact indices.
  - The revision is canonicalised, not dropped.

### M3a-1 (8 files)

- **Files:** `Typed/VesselTypedModel.cs`, `VesselTypedText.cs`, `VesselTypedStitch.cs`, `VesselTypedWorld.cs`, `VesselTypedEdits.cs`, `VesselTypedPressure.cs`, `VesselTypedProjection.cs` (with the diff), and tests `VesselM3aKernelTests.cs` and `VesselM3aParityTests.cs`.
- **Exit:** F1–F13 green, with F1 and F2 at zero diffs.
- **#1 risk: parity drift** in the two pieces we must replicate (the `Resolve`/`Skip` replica and the pressure classifier).
- **Mitigation:**
  - Delegate Judge, Gather, Word, Gated and Step to Core through the shadow world.
  - Use differential corpus plus random tests on every field.
  - Cross-check the Refused/Unbound counts against the shadow world.
  - Treat any parity diff as a stop-ship, never as a tolerance.

### M3a-2 (8 files)

- **Files:** `Typed/VesselTypedCollapse.cs`, `VesselTypedCertify.cs`, `VesselTypedPlanner.cs`, `VesselTypedBodyKey.cs`, `VesselTypedSlice.cs` (with the harness), `VesselTypedRoleAtoms.cs`, and tests `VesselM3aBulkTests.cs`, `VesselM3aIntegrationTests.cs` and `VesselM3aHygieneTests.cs`.
- **Exit:** G1–G7 and H1–H8 green, plus a fresh blind mini-bench on typed concepts.
- **#1 risk: integration bloat.** That means re-growing a second certifier and planner.
- **Mitigation:**
  - Typed certify supports only Count, Flow and Word plus the two kind clauses, and refuses everything else as data.
  - The planner is anchored to the failing kind, depth ≤ 2.
  - The M2 classifier, profile store and meter are reused unchanged.
  - **If H1–H6 need any change to an M1 or M2 record, stop and re-plan.**

**Promotion (after M3a, out of scope here):**
- Fold §3.5 into `VesselRuntime.Tick` behind `V 4`.
- Delete the shadow world and the ghost cells, replacing ghosts with real typed atoms.
- Re-baseline the SHA lock in one reviewed commit.
- Delete the spike.
