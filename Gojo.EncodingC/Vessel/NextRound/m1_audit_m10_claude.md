# M1.0 Audit (Claude): the core tick math passes; 6 bugs and 5 test gaps to fix before M1.1

**(1) Does VesselPressureRead match VesselWorld.Tick / Resolve?**
- PASS: the per-pipe B, D and F values are read back from the real `Tick` on a clone, so the rotors cannot drift.
- PASS: same-tick spare recruitment (the `willRecruit` check mirrors Tick step 1, and words do not depend on `Active`).
- PASS: timed edits at `@t` call `Sync`, then `Reresolve`, before the pre-tick snapshot.
- PASS: negative flow uses `Ends(p, step)`, keeps `F` signed and makes `Amount` the absolute value. Reorient only touches sockets, which Gather has already handled.
- BUG P1 (endpoint-order drift): take a pipe whose `A` is a dangling proxy and whose `B` is an unbound formal proxy.
  - `Resolve` adds the skip on `A` with no message. It then also produces no formal message on `B`, because `Skip.Add` returns false.
  - `CollectSkipEvents` still counts `formal++`.
  - Result: `OpenSlotSkipCount` is 1 too high, compared with both `Refused.Count` and `VesselProject.Record`'s `OpenSlotNotes`.
  - Fix: count the formal case only when it is the first null endpoint, or count per pipe from `Skip`.
- BUG P2 (per-endpoint drift): `Resolve` writes one second-taker refusal per contested endpoint use. `CollectSkipEvents` counts one per pipe (`emittedContested`).
  - A pipe whose two ends are proxies to two different contested owner cells gives `Refused` = 2 but `WorldRefusalCount` = 1.
- BUG P3 (aggregation drift):
  - `Record` collects the union of distinct refusal strings across ticks.
  - The pressure reader keeps the maximum of the per-tick counts.
  - An `@t` edit that clears one refusal and causes another gives 2 vs 1. The parity test only checks `t0` with no edits, so it misses this.
- Pre-existing Core issue that interacts with P2: `ClassifyRefusals` sends any message with the prefix `M{mi} pipe {k}:` to `OpenSlotNotes` when that pipe touches a formal proxy.
  - So a second-taker refusal on such a pipe is filed as an open slot in the trace but as contested in the pressure reader.
  - Record this; do not fix it in M1.0, since it is in one of the 16 frozen files.
- BUG P4 (`RoomContested` is mislabelled): it fires whenever `B > 0` and `StartRoom > 0`, without checking for a rival incoming move.
  - Example: a single pipe of width 2 into a cell with room 1 gives `RoomContested`, but nothing competed for the room.
  - Fix: count the incoming moves to `dst`. Emit `RoomContested` only when there are at least 2; otherwise emit a new `RoomShort`.
- GAP P5:
  - `ShortAtSource` (`D > 0`) also fires when the out-rotor splits a well-stocked source across several outgoing pipes, or when `Cost > left`. This is the source-side version of P4 and needs a `SourceContested` kind.
  - `SpareInactive` does not carry the unmet recruit gate's index, ref or support, so Target C cannot turn "dormant spare" into a subgoal. It also cannot tell "no `^` gates" (needs a structural edit) from "`^` gate unmet" (needs pressure).

**(2) Can VesselDiff report Unchanged when it should not?**
- PASS: unread values, open slots, mask 0 and `AllMask` all give Unobserved (consistent with `VesselPhase.Status`).
- PASS: when only one side has a read gap, the other side's own gap is still recorded.
- PASS: `Covers` returns `NotSelected` for lanes outside the projection.
- BUG D1:
  - `Between` pairs lanes and passages of two different projections by index alone, and `Scope` stores only `before.Projection`.
  - The only check is `IsCell`, so a Landmark lane against a Socket lane, or two different cells, can come back Unchanged.
  - When `SameWorld` is true, `Crossings` reads `after`'s passage `i`, which may be a different pipe from `before`'s passage `i`.
  - Fix: store both projections, and give `KindMismatch` unless `Ref.Kind` (and the `LaneMeta` mark kind) match per index.
- BUG D2:
  - `VesselReadGap.RanWithWorldRefusal` is never produced, so a run with second-taker or dangling refusals still reports Unchanged lanes. `VesselPhase` and `VesselExpectation` treat such runs as inconclusive.
  - A passage on a skipped (formal or contested) pipe samples `f = 0, t = 0` and comes back Unchanged rather than OpenSlot/Refused.
  - Open-slot notes are also missing from `VesselDiffSide`.
- BUG D3: when `beforeTick > afterTick` on the same world, `Crossings` is null, so a round trip with equal stock is reported Unchanged. Sum over `(min, max]`.
- NIT D4:
  - `SameWorld` uses `WorldRevision`, which includes `ticks`: the same world recorded at two horizons counts as different. This only loses crossings, so it is safe.
  - The default `WorldRevision = 0` makes two traces built by hand count as SameWorld. Treat 0 as unknown.

**(3) Gaps in the fixtures and tests**
- `PressureParity` has these weaknesses:
  - It never applies timed edits.
  - It compares only per-tick sums of B, D and F, so a wrong kind, owner cell or pipe cannot fail it. Compare per `(machine, pipe)` and kind.
  - `Assert.True(t0SkipPipes.Count >= 0)` always passes.
  - No fixture has width ≥ 2, so P4 and P5 can never show up.
- `CoreExisting16Files_RemainUntouched` hashes none of the 16 files, so it tests nothing about them. Add pinned SHA-256 values.
- No test covers:
  - a cross-world `Between` (Target A siblings B06↔B07, C06↔C07);
  - a `Between` across mismatched projections;
  - a reversed tick order.
- The relabel test permutes cells in one machine only. It does not permute machines or pipes, and it does not check pressure events.
- Fixtures:
  - The 7 verbatim blocks trace to archive files whose sha256 values I re-checked: all 3 match.
  - Those archives sit outside the repo (`~/.gemini/.../scratch`), and the manifest holds per-file hashes, not per-block hashes. Add per-block sha256 values so the check is reproducible from the repo.
  - `m1-c-spare` and `m1-c-exterior` have no `^` recruit gates, so the Live regime can never wake them (see P5). Confirm this is intended.
**Verdict:** the tick numbers match the runtime, but M1.0 is not clean.
- Fix P1–P4 and D1–D3, and add the parity, mismatch and reverse-tick tests, before M1.1.
- P5 can land together with the Target C work.
