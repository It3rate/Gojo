# M4 Round 2: Convergence (Claude)

**Baseline:** `98342eb5`. I checked `VesselRuntime.Gather()` (`VesselRuntime.cs:807-835`), `Word` (`:95-101`), `Atom` (`:154-196`) and `PathSide` (`:203-272`) before taking positions.

## Fork 1: Mobile containment

**Criticism of my own dock.** Codex's "parallel physics" objection applies to *my* proposal.
- A dock moves when a selector word changes. Something has to drive that word, and that something is a second motion engine sitting beside pipes.
- Berth occupancy 1 also forces every room to pre-declare N berth lanes. Every carrier's menu then has to list every berth in every place.
- I'm dropping both.

**Agy's `HostParcelId` gets motion right.** A carrier's *token* is a positive-ID parcel, and ordinary pipes move it. That means Cap, gates, rotors, the one-taker law and `RelabelCheck` all apply for free. A room holding many containers is just a place cell with `Cap n`.

**Codex's distinctness warning gets erasure right.** If a token can enter a Bag, `*` or a coarsened seam, the interior is left dangling. So `HostParcelId` *cannot* survive erasure. Tokens must therefore be a distinct, non-erasable class:
- A transfer that would put a carrier token into an erasing cell becomes a structured blocked transfer, `CarrierErasure`.
- That sits next to `ContainmentCycle`.
- Neither is ever a throw.

**What I keep from my dock: finite, static topology.** Access is never rebound at runtime.
- Every admissible access seam (place → carrier interior, or observer → carrier lane) is pre-declared. Codex calls these "authored admissible links".
- Each seam is gated by a new **residence gate atom**, `?h<id>@c<k>`. It is true iff token `id` currently sits in cell `k`.
- The gate must name a cell that the pipe's machine owns or proxies. That keeps it local.
- There is no transitive opening (Codex). Each hop is its own gated seam.
- The static one-taker check runs over the declared seams as "may contest". Per tick, the existing rotor settles contention.

**Nested move:** coat `#7` in pocket, in suitcase, in car; the car moves garage → airport.
- An ordinary pipe moves the car's token into `airport.c0`. Nothing inside the car transfers.
- "Is the coat at the airport?" becomes a `LocatedIn*` read:
  - `ParcelAt(7, pocket)`, then pocket token in a suitcase cell, then suitcase token in a car cell, then car token in an airport cell.
  - That's O(depth), capped at 4 (Agy), with zero copies.
- `RelabelCheck` holds because token IDs join parcel alpha-renaming.

## Fork 2: Fracture and occlusion

**Fracture: the latch replaces `P!`.**
- I checked it for a fatal flaw. The only real one was latency: stress mark → fill latch → latch mark → gate takes two ticks.
- The fix is pure V4. Gate the bond on **both** marks, `P a-b 1 ?Ls:- ?Llatch:0`.
  - The bond closes on the same tick the stress mark crosses, which is the same latency as `P!`.
  - The latch then keeps it closed after the stress subsides.
- The latch is irreversible under world dynamics because it has no exit. An agent edit can still add an exit, but that is equally true of `P!` plus `plug`.
- `RelabelCheck` is unaffected: the latch is ordinary cells, pipes and marks.
- The one gap is that no `BondFractured` event exists. That belongs in role induction as a `LatchAtom` (an exitless cell whose inflow is mark-gated, feeding a gate), not in the kernel.

**Occlusion: V4 cannot do it.**
- `Gather()` copies `snap[peer][lane]` unconditionally (`:831-832`). A socket goes to `AllMask` only when it is unbound or out of range, which is static.
- A mark can return `AllMask` dynamically. `Coarse` returns null when `PathSide` finds no held material (`:251-252`), or for `n` on an unknown or infinite cap (`:162-165`).
- But a mark can't *pass the target's word through*. No atom reads a socket.
- So every V4 emulation is either:
  - a material mirror, which costs stock and goes **stale** rather than unread when occluded; or
  - a path-mark trick that reports the barrier's state, not the target's.
- **Pick Agy's `K <peer>.<lane> ?gate`.** It is my socket dock with menu {target, ⊥}, minus the menu.
  - Evaluate it in `Gather()` against the observer's own end-of-tick state, with the same latency as today's socket.
  - The gate grammar is identical to pipe gates, and it includes the new `?h<id>@c` atom. "Sees it only when co-located" then needs no further machinery.

## Fork 3: Freeze discipline

**Gated in-Core incubation, not a shadow engine.**
- What made M3a/M3b work was **audit before declaring**, plus a golden corpus. The physical separation contributed little, and it cost us 26 deleted files.
- So:
  - The two kernel deltas (carrier tokens with the residence gate, and gated sockets) land in Core behind a `V 5` header. `VesselParser` refuses that header unless `AllowExperimentalV5` is set.
  - Every V3/V4 golden trace must stay byte-identical.
  - `IsPlainV3` and `IsPlainV4` must still route unchanged.
  - The SHA lock is re-cut only at promotion, after a 3-model audit.
- Everything else (latch, cards, index, readings) lives in `EncodingC` permanently. It is library code, not Core.

## Fork 4: Retrieval anchors

**1. Zero-simulation anchors, O(scene).**
- Static:
  - port profile, `VesselShapeBucket`, disciplines, K, `VesselPartialSignature`;
  - structural motifs: exitless mark-fed cells (latch candidates), gated sockets, residence gates.
- From one trace:
  - per-lane collapsed pressure kinds, mark crossings, `UnitTransfers` (arrival, departure, erasure), structural refusals, and socket readable↔unread transitions.

I concede Codex's point: driven-vs-control `VesselRoleAtom`s are **not** available at query time. So each card stores its role atoms together with their **observable projection**, meaning the event pattern each atom implies. Queries hit the projections. Real role induction runs only for a static-body query, and it is charged to the replay meter.

**2. Neither a trie nor 2-grams.** Both break when an unrelated event falls between fracture and occlusion.
- Use the following pipeline:
  1. Project to the focus lanes.
  2. Index **ordered skip-bigrams within a window w** (a before b, at most w events apart).
  3. Verify with an O(len) subsequence check on the shortlist.
  4. Certify.
- The skip-grams are ordered, so the wrong-order decoy still fails.

**3. Port alignment.**
- Signatures are keyed by **port colour**, not port index. A colour is found by Weisfeiler-Lehman refinement over direction, material vs signal, kind, discipline and the events seen on that port. This is the same machinery `VesselBodyKey` alpha-renaming already uses.
- Only ports in the same colour class are permuted. If a tie class exceeds 3! candidate bindings, the result is **`Unresolved`**, and nothing is guessed.

## Fork 5: Little words

**Codex is right: sort readings, not words.** I'm renaming M4c to a **reading catalog**.
- Typed operators: `Enter(cell)`, `Persist(window)`, `NthCrossing(n)`, `Until(goal)`, `LocatedIn*`, `Unread(socket)`, and so on.
- Semantics are three-valued: Met / Unmet / Unknown.
- English spellings appear only in a test fixture outside `Gojo.*`, as a many-to-many map from words to reading IDs.

The catalog then does two jobs:
- **An algebra testbed.** 40 compositions are checked against a brute-force evaluator. Agy's zero / unread / unbound separation becomes a mandatory gate.
- **The query language for memory.** A composed reading compiles to a skip-bigram pattern. "The stack fell after the bottom box was pulled" becomes `Order(Departure(bottom), Departure(top, support))`, and that pattern retrieves the toppling card.

---

```
FINAL VOTE (Claude)
F1 Hybrid: carrier token moved by ordinary pipes (Agy) + tokens non-erasable/distinct (Codex) + pre-declared seams with local residence gate ?h<id>@c (no runtime rebinding); dock dropped
F2 Fracture = pure V4 dual-gated latch, no P!; Occlusion = Agy's gated socket K ?gate (V4 cannot pass-through-or-unread)
F3 In-Core behind opt-in V 5 header; V3/V4 goldens byte-identical; library/retrieval stays in EncodingC; re-lock after 3-model audit
F4 Static+trace anchors only, cards store observable projections of role atoms; ordered skip-bigrams + subsequence verify; WL port colours, abstain on large ties
F5 Reading catalog (typed, 3-valued), English only in an external test fixture; doubles as retrieval query language
```
