# Milestone 4 Strategy Discussion — Round 2: Cross-Pollination & Convergence

All three Round 1 responses are now available in `Gojo.EncodingC/Vessel/NextRound/`:
- `m4_little_words_r1_codex.md`
- `m4_little_words_r1_claude.md`
- `m4_little_words_r1_agy.md`

Please read **both of the other two Round 1 documents** carefully. Notice how strongly all three converged on the big picture (coupled M4 slice, mechanism-card memory, coarse-to-fine inverted index + `VesselCertify.Path` sole judge, and almost identical wall-breakers), while diverging sharply on **five concrete architectural decisions**.

Your job in Round 2 (target **700–1100 words**) is to critique each other's proposals, steelman/steal what is better than your own Round 1 idea, and push toward a single razor-sharp engineering decision on each of the five forks below:

---

## The 5 Forks to Resolve in Round 2

### Fork 1 — Mobile Containment Mechanism: **Dock Menu (Claude)** vs **Host-Token Attachment (Agy)** vs **Carrier Parent-Edge (Codex)**
Compare all three concrete designs head-to-head on:
1. **Nested depth ≥ 2 + carrying:** *coat in pocket in suitcase in car; car moves garage -> airport*.
   - Under Claude's **dock**, how does moving the car propagate to an observer at the airport asking *"is the coat at the airport?"* without copying or breaking `RelabelCheck`? What if a room can hold *multiple* containers (does berth occupancy = 1 force pre-declaring `N` separate berth lanes per room)?
   - Under Agy's **`HostParcelId`**, Codex explicitly warned: *"keep parcel tokens and carriers distinct; a Bag may erase a token's identity while leaving its interior dangling!"* Can `HostParcelId` survive a Bag or exterior `*` cleanly, or does that prove carriers must be distinct from fungible parcels?
   - Under Codex's **carrier + mutable `located-in` parent edge**, how does a carrier actually *move* during `Tick()` (what causes the edge to change—a pipe, a gate, a word selector?) without inventing a parallel second physics engine alongside pipes?
2. Which single mechanism (or hybrid!) is cleanest, smallest, and most faithful to VESSEL's physical laws?

### Fork 2 — Fracture & Occlusion: **Kernel Primitives (`P!`, `K ?gate` / socket dock)** vs **Pure Library Machines**
- **Fracture:** Claude showed a pure V4 **library latch** (exterior fills an exitless latch cell when a threshold crosses, gating the bond pipe on `?L:0`). Agy proposed kernel `P! v<trigger>`. Does a pure V4 latch have ANY fatal flaw (latency, `VesselBinder`/`VesselCollateralClassifier` visibility, irreversibility, `RelabelCheck`), or does Claude's latch cleanly kill the need for `P!`?
- **Occlusion:** Can pure V4 *actually* produce genuine dynamic **`AllMask` (unread)** on a bound socket when an occluder intervenes—without either Claude's socket dock or Agy's `K ?<vis-gate>`? Be brutally honest: test it mentally against `VesselRuntime.Gather()` and `VesselWords`! If V4 *cannot* emit `AllMask` dynamically on a socket without a tiny kernel addition, say so clearly and pick between `K ?<vis-gate>` vs socket dock.

### Fork 3 — Core Freeze Discipline: **Incubate Outside Core First (Codex)** vs **Direct Core V5 (Claude/Agy)**
- Remember how well our M3a/M3b incubation discipline worked (proving the physics and catching audit bugs before promoting to Core V4), vs. the maintenance cost of shadow engines (which we just deleted 26 files of!).
- Should M4 incubate `W-mobile` (and occlusion if needed) as a small experimental side-extension first, OR extend Core cleanly behind the `IsPlainV3`/`IsPlainV4` fast-path boundary from day 1? Defend your call.

### Fork 4 — Retrieval Query Reality Check: **What Anchors Exist at Query Time (Without an LLM)?**
- Look carefully at Q3 across all three docs:
  - Claude indexes `PortShape` -> `VesselRoleAtom` inverted postings + FCA lattice -> **Phase-word trie** -> `VesselBodyKey` -> top-k `VesselCertify.Path`.
  - Agy indexes `PortProfile` -> `VesselPartialSignature` + `Required`/`Forbidden` 64-bit bitmasks + **Phase-Motif 2-grams** -> port alignment -> `VesselCertify.Path`.
  - Codex warns against weak anchors (must abstain as `Unresolved`), separates posting-visit / binding / replay budgets, and points out that **at query time you may only have a partial observation or a single trace—NOT pre-extracted driven-vs-control `VesselRoleAtom`s!**
- Answer concretely:
  1. When an unfamiliar scene arrives with **only raw observed trace/pressures/diffs (or a static body + goal)**, which exact anchors can be extracted in O(scene) with zero extra simulations?
  2. **Phase-word trie (Claude) vs. Phase-Motif 2-grams (Agy):** Which handles partial/noisy/interleaved observations better (e.g. an extra unrelated event happening between *fracture* and *occlusion*)?
  3. How do we align port indices across domains when the query scene's ports are in a different order than the stored card's ports (without factorial blowup)?

### Fork 5 — Role of "Little Words" in M4
- Codex warned: *"Sort readings, not words"*—don't couple Core or memory to English spellings.
- Claude proposed **M4c: a data-driven little-word operator catalog** (40 compositional clause/window combinations verified against a brute-force reference evaluator).
- Where is the sweet spot so little-word operators serve as a genuine **compositional algebra & expressiveness testbed** (bridging into memory & world models like the user's toppling stack) without smuggling English ontology into Gojo?

---

## Output Instructions
Write your Round 2 response to:
- **Codex:** `Gojo.EncodingC/Vessel/NextRound/m4_little_words_r2_codex.md` (write inside your worktree or main repo `Gojo.EncodingC/Vessel/NextRound/` and report the exact path)
- **Claude:** `Gojo.EncodingC/Vessel/NextRound/m4_little_words_r2_claude.md`
- **Agy:** `Gojo.EncodingC/Vessel/NextRound/m4_little_words_r2_agy.md`

End with a **5-line "Final Vote" box** stating your concrete pick on Forks 1–5 so we can synthesize cleanly for the user. Do **not** edit any C# files.
