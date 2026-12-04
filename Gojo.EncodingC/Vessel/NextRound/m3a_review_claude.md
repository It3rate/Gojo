# M3a Phase 2 — Cross-Review and Ballot (Claude)

Everything below was checked against the worktree at `3448ac57`. Line numbers are file-local.

**Up front: I am changing three of my own Phase 1 positions** (Votes 1, 3b and 6), and splitting 4b. In each case, reading the code showed that my design had a real defect, not just a matter of taste.

---

## 0. The converged items: confirmed, with one hidden bug

1. **SHA lock and incubation in `Typed/`.** Confirmed.
2. **Fork 1 (an exterior `*` supply has exactly one kind).** Confirmed.
   - Codex adds a good detail: the check must hold **after `Step`**, so a reversible pipe with a `Use` word cannot later draw from `*` in the other direction. All three proposals need that check.
3. **Fork 2 (`_krot` advances per offered unit, with one shared room budget).** Confirmed. I checked it against `VesselRuntime.cs:892-931` (the offer loop advances `_orot` on *offer*, even when the unit is later rejected) and `:950-975` (room at tick start, then the `_irot` loop).
4. **Union-find over bijections only.** Confirmed. Agy's counterexample, where A feeds both a slurry sink and a filter, is exactly why a collapse seam must never be unioned.

**Hidden bug in item 3 that all three proposals share: kind-permutation invariance is overstated.**
- Any cyclic `_krot` makes the draw order depend on the *cyclic order* of kind indices.
- With K ≥ 3, a relabelling that is not a rotation, such as swapping #0↔#1 while #2 stays put, changes the round-robin sequence out of a stirred cell. That changes which kind wins contested room.
- So my F9, Agy's H1 ("full kind-permutation invariance") and the `K!` canonicalisation in all three body keys are all **unsound** for bodies that have a multi-kind pipe leaving a K≥3 cell.
- **Fix:**
  - When any multi-kind pipe exists, canonicalise only over **rotations**, with the cursor transported along (this is Codex's "transport the cyclic order and cursor" point).
  - When every pipe is single-kind or the cell has K ≤ 2, the full set of `K!` permutations is fine.
  - Test it with a K=3 non-rotation relabelling that *must* change the trace.

## 1. Vote 1: runtime architecture and typed landmarks. **Vote B: standalone settlement with a native `Judge`.**

I stress-tested my own ghost-cell design (Option A), and it breaks:

- **Timed `cell` edits.**
  - `VesselEdits` `cell` appends at `m.Cap.Count` (`VesselEdits.cs:213-223`).
  - On a `Base` machine that already carries ghost cells, the new real cell's index ends up *after* the ghosts. The typed model's index and the Base index then disagree.
  - Every later `watch c…`, `fill c…` and pipe end is off by the number of ghosts.
  - The planner emits exactly these edits (`cell`, `add`), so this is a correctness bug, not an edge case.
- **Revisions and projections.**
  - `VesselProject.WorldRevisionOf` hashes `VesselText.Write(machines)` (`VesselProjection.cs:282-295`). Ghost cells change the text, so a Base revision is no longer the K=1 revision.
  - `Cap.Count`, `VesselProject` lane indices and the shadow world's `Refused`/`Unbound` counts all see the ghosts.
  - Hiding them everywhere is a second layer of index translation, and an easy place for drift.
- **Shadow `Reresolve` is reachable only through `VesselEdits.Sync`** (`VesselEdits.cs:415-433`, which calls the internal `m.World?.Reresolve()`). Any typed structural change that goes through our own side tables rather than a Core edit leaves the shadow's internal `Gid` stale, and we have no public way to refresh it.

**Option C (shadow world, no ghosts) is worse.**
- `Atom("n0#1")` would hit `int.Parse("0#1")` and throw (`VesselRuntime.cs:140`), so the typed mark needs a placeholder in `Base`.
- `Judge` then runs `Narrow` (joins) and goal `Gap` over the **placeholder**, *before* any native overwrite can happen (`:450-499`). Overwriting afterwards leaves the joins, goal words and stratum-2 marks computed from the wrong value.
- An `Open` placeholder is worse still: it is writable by joins (`:311-314`).

**What B costs, honestly:**
- Replicating `Side`, `Narrow`, `Gap`, `PathSide` and `Exits` is roughly 400 lines.
- It can still reuse the **world-free** public primitives:
  - `VesselMachine.Word`, `Gated` and `Step`, which read only `VesselMachineState` (`:81-100`);
  - `Ends`;
  - `VesselWords.Holds`, `Agree` (`VesselWords.cs:141`) and `Reorient`.
- Everything that goes through `World` (`Atom`, `Count`, `CapOf`, `Exits`, `PathSide`) must be native.
- **Mitigation:** Codex's rule. Compare *independently executed* ticks against Core, and treat any inability to reproduce an observer or edit semantics as a **parity blocker, not a skipped probe**.

## 2. Vote 2: should single-kind pipes touch `_krot`? **Vote A: only multi-kind pipes read or advance it.**

Stress case: cell g holds 2 of #0 and 2 of #1, with a selective `#0` pipe P and a bulk `{#0,#1}` pipe Q leaving it.

- **Under B,** every unit P takes pushes `_krot` to #1. Q's sequence therefore depends on whether, and how often, P happened to fire.
  - That is **gate state on P coupling into the composition of Q's stream**, which is a non-local effect with no physical reading.
  - It also means that a cut or gated-shut P changes what Q delivers.
- **Under A,** Q sees one stirred mix whatever P does. P simply draws its kind. Both are physically sensible ("a stirred pot with a selective siphon and a ladle").
- **Rule A is unaffected:** non-selective components have no single-kind pipes, so both rules agree there.
- **K=1 parity is unaffected:** at K=1 the mask is {0}, and whether it is "single-kind" or "all kinds" is the same thing. **Define it as "multi-kind ⇔ popcount ≥ 2"**, so a K=1 pipe never touches `_krot` under either reading.

## 3. Vote 3: seam translation and `DoseDeclaration`

### 3a: translation mechanism. **Vote B as Codex worded it, which is functionally my A.**

Codex's version is: "compile dense local lookup arrays from the union classes at `Init`, preserve source/destination labels for reads, no union-find in `Tick`". That is equivalent to my per-pipe tables. Agy's compact world ids are fine **only if**:

1. Cell vectors, landmarks, diffs, body keys and transfers stay in **owner-local** coordinates. World ids are an internal index, never surfaced, or they become a hidden global vocabulary.
2. Coarsening is applied per pipe direction, with the source label retained on the crossing (Agy's `Coarsened = true` plus the source kind).

**Bug in Agy's §3.3, step 3:** "bijective transfers run directly on WorldKind" combined with "conservation per bijective world kind" is wrong when a world kind's class also *feeds* a coarsening seam.
- Conservation for that class must book the coarsened outflow as an exit.
- Otherwise the per-kind check throws on a legal slurry pour.
- The fix is to book coarsening edges like exterior outflow in the per-kind ledger.

### 3b: `DoseDeclaration`. **Vote B: refuse every K=1 → K>1 material seam in M3a. I withdraw my proposal.**
- No target in suites E–H needs it. A10, B05, the filter and the gravy separator can all be driven by K≥2 driver machines or by single-kind `*` supplies.
- It would add a seam law, an evidence flag (`ConditionalOnDose`) and an M2 profile-key dimension, all of it speculative.
- Codex's framing is right: a measured dose is *new input*. It belongs in a K≥2 driver, not in a seam annotation.

## 4. Vote 4: text reader and `Cost > 1`

### 4a: text reader. **Vote A, narrowed: an internal, incubation-only reader.**
- The blind sanity check that gates promotion needs **text** that guessers can read. Hand-built C# fixtures are neither blind-shippable nor easy to audit.
- Without a shared reader, all three of us will each improvise notation for fixtures.
- **Scope rules:**
  - `internal` to `Typed/` and the tests;
  - **not** a promoted grammar (promotion picks the final `V 4` syntax);
  - with no typed tokens, it must give the same result as `VesselParser.Parse`.
- **Correction to my own plan:** Core does *not* tolerate the new tokens. `TryParsePipe` refuses `#0` ("bad pipe token", `VesselText.cs:166-170`), and `TryParseAtom("n0#1")` fails. So the reader must strip `#…` tokens *before* delegating, exactly as I specified. It must also never parse refusal strings, because the hygiene rule applies.
- If Codex vetoes this hard, the fallback is a test-only fixture builder whose `ToText()` exists only for the blind packet.

### 4b: `Cost > 1` when K ≥ 2. **Vote B: Cost == 1 on every K≥2 pipe in M3a.**
- My single-kind exemption is sound, but no target needs it.
- Codex's rule is simpler to audit, and it keeps every per-kind ledger conserving.
- K=1 keeps `Cost > 1` with its legacy non-conserving debit (`VesselRuntime.cs:983-986`).

## 5. Vote 5: M3a-0 dual stitching. **Vote A: both tests, with my `CanonicalRevision` repaired.**

- **Codex's same-root focus swap is the strongest statement.** It is the *same* world queried with the roles swapped, so the raw `WorldRevision` **must** be equal, and no canonicalisation is needed. It should be the primary E1.
- **My harness role swap (body at index 0) tests the M2 path,** which Codex's version does not exercise. But my `CanonicalRevision` has **two bugs**:
  1. **It sorts by `VesselBodyKey.Structure`.** Symmetric traders (Agy's fixture) have equal keys, so the sort order is undefined. Break ties by `VesselText.WriteMachine` text, and if that is equal too, the order is irrelevant.
  2. **Reordering machines invalidates every proxy and socket endpoint (`C 1.0`, `K 0.1`) and every timed-edit machine index** that `WorldRevisionOf` hashes. The endpoints and edits must be **re-indexed through the permutation** before hashing. Otherwise the "canonical" revisions differ for the very worlds that are equal.
- **Bug in Agy's plan:** the asymmetric control claims a perspective flip "swaps seam polarity & `Orient`". `Orient` mirrors *words* (`Gather` re-orients only socket supports, `VesselRuntime.cs:803`), never material direction or who owns the pipe. Keep my E5 (an `Orient` flip leaves transfers unchanged) as the guard.
- **Merge the asymmetric controls:**
  - Codex's goods receipt with capacity 0: payment settles, the goods leg gets `B = 1`, and neither view certifies the two-leg agreement.
  - My gift with no return leg, and the receipt copy: the dual report names the exact unmatched clause indices.
  - The test must be one that a lenient dual check would *pass*. That keeps it from being tautological.

## 6. Vote 6: typed clauses and collateral. **Vote B: keep typed clauses in `Typed/`. I withdraw my subclass-and-reuse plan.**

`VesselGoalClause` *is* an open `abstract record` (`Plan/VesselGoal.cs:16`), and `VesselCertify`'s switch defaults to `Refused` (`Plan/VesselCertify.cs:~590`). But **the M2 clause switches are not safe for foreign subclasses:**

| Location | Default arm | Effect on a typed subclass |
|---|---|---|
| `Nouns/VesselFacetSlice.cs:253` (`SerializeClause`) | `_ => throw new InvalidOperationException("Uncompilable clause kind.")` | `Compile` **throws**, breaking the "refusals are data" rule. |
| `Nouns/VesselHarness.cs:~438` (`RebaseClause`) | `_ => cl` | A typed clause is **silently not rebased** when drivers are offset, so it reads the body's machine index. |
| `Nouns/VesselHarness.cs:~448` (`ExtractClauseSite`) | `_ => new VesselLaneRef(0, c0)` | Collateral is **silently attributed to machine 0, cell 0.** |

So the attractive "reuse the classifier unchanged" path would *crash* in compile, or **misattribute contamination** in the harness. Two of the three failures are silent, which makes them false-safe failures.

**Hybrid I can live with:**
- Typed clauses (`TypedCount` / `TypedFlow` with `int? Kind`) and the typed harness stay in `Typed/`.
- The typed certifier **may** emit the standard `VesselGoalTermDiff` / `VesselPathCertificate` shape, so that term status and meter semantics stay uniform. But typed clauses **never** enter `VesselFacetSlice` or `VesselHarness`.
- Contamination is an explicit typed collateral kind: a forbidden kind arriving in a protected cell during the driven run and absent from the control run (Agy).
- Add a hygiene test that fails if any `Typed/` type derives from `VesselGoalClause` while M2 switches still throw or default silently.

## 7. Other issues in the proposals

**Agy**
- §3 `VesselTypedMachine` re-declares every field (`Pipes` as `VesselTypedPipe`, and so on), but `FromVessel3` is only a stub. Without Codex's "template plus derived mirrors" discipline, two copies of topology will drift.
- **Prefer Codex's approach:** the legacy template supplies topology, refs, marks and goals; typed data is side arrays; scalar cap and totals are *validated mirrors*.
- G4 says colander → `Breaks(Contamination)`. That is only right when the contamination clause is **protected**. If "the cup holds no #1" is part of the *response*, it is `Resists`. The test must state which.
- The binder's "at most 3 bindings" includes `cut p`. Cutting the only intake also satisfies "no #1 in the cup", which is a degenerate repair. It needs an explicit preservation clause (the #0 delivery), or the planner will "solve" B05 by stopping the conveyor.

**Codex**
- The design is sound and the most careful about evidence. It is short on **files and tests per suite.** E–H appear as prose; they need falsifiable test names before coding starts.
- Its `_krot` text ("rejected reservations … advance selection") matches the converged rule, but it does not state the single-kind exemption. Under Vote 2, add it.

**Mine**
- Withdrawn: ghost cells and the shadow world (Vote 1), the dose seam (3b), subclass reuse (Vote 6), and the `Cost > 1` exemption (4b).
- Still kept:
  - the Rule A analyser plus the G3 differential;
  - E5 (`Orient` is not a perspective flip);
  - F13 (equal totals with opposite mixes);
  - the O(K) anchor-driven planner;
  - the "stop if an M1/M2 record must change" tripwire.

---

## Summary ballot

| Vote | Choice | Reason |
|---|---|---|
| Vote 1 | **B** | Standalone settlement and native `Judge`/`Gather`, reusing only world-free primitives. My ghost cells break `cell` edits and revisions. |
| Vote 2 | **A** | Only multi-kind pipes (popcount ≥ 2) read or advance `_krot`. |
| Vote 3a | **B, as Codex worded it** | Normalise at `Init` into dense lookups, keep all storage and reads owner-local, and book coarsening edges as ledger exits. |
| Vote 3b | **B** | Refuse every K=1 → K>1 seam in M3a. My `DoseDeclaration` is withdrawn. |
| Vote 4a | **A, narrowed** | An internal, incubation-only reader that strips `#` tokens before delegating, equals `VesselParser` when untyped, and is not a promoted grammar. Fallback: a test-only `ToText`. |
| Vote 4b | **B** | Cost == 1 on all K≥2 pipes. |
| Vote 5 | **A** | Codex's same-root focus swap (raw revision equal) **and** a repaired harness swap: canonical order with text tie-break and re-indexed endpoints and edits. |
| Vote 6 | **B** | Typed clauses never enter M2's `FacetSlice`/`Harness` switches (throw / silent non-rebase / silent site 0); explicit typed `Contamination`. |

**Must fix before coding:**

1. **Kind-relabel invariance only holds under rotations** once a multi-kind pipe leaves a K≥3 cell. Restrict the body-key kind canonicalisation and the invariance tests to rotations with the cursor transported, and add a non-rotation counterexample test.
2. **No typed `VesselGoalClause` subclass may reach M2's `VesselFacetSlice.SerializeClause`, `VesselHarness.RebaseClause` or `ExtractClauseSite`.** These throw or misattribute silently. Enforce it with a hygiene test.
3. **Any machine reordering for revision comparison must re-index proxy and socket endpoints and timed-edit machine indices before hashing, and break ties without `BodyKey`.** Better still, make same-root focus swapping the primary dual test, so no reordering is needed at all.
