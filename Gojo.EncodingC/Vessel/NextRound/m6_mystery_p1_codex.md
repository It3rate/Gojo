# Milestone 6 Phase 1 — Codex

**A certified ending is not a certified history.** Two routes in the public ambiguity fixture leave the same complete terminal state, but one stock read at tick 1 distinguishes them. In a separate parallel-route stress case, no state sample at any tick distinguishes the routes. Conversely, the planner's failure to explain the negative recipe clue is not a physical impossibility: exhaustively checking just five schedules finds the missing cut.

## Narrative explorer

`VesselM6MysteryExplorer.cs` runs the existing state-diff/anchor solver and independently enumerates a finite Live edit menu through `VesselCertify.Path`. Both consume the same selected clues. The exhaustive side uses the original lowered observations, without adding a suggested recipe firing as an extra requirement. Its domain is recruit/cut for declared pipes and recipes, the requested tick grid and depth, and a certification ceiling. It retains same-tick order and repetitions and marks incomplete grid runs. It does not enumerate plug edits or rewirings. All listed grid runs finished their configured depth. “Minimum” below counts edits in that domain, not all imaginable mechanisms.

Each winning schedule carries the actual projected chronology (including bulk transfers and restored views), plus unselected observation changes against the baseline at the **same tick**. Read addresses include owner counts and kinds, tracked occupancy and queue position, held-cell regions, socket visibility/words, and recipe batch pulses. The discriminator first seeks one read at the final tick, then an earlier read. It requires known, different values for each compared story. A missing word is not a zero; timing variants of a mechanism may still have different pressure histories. End equality is explicitly scoped to these persistent snapshot reads, not all possible observations or replay power. Direct recipe pulses are history evidence.

| Case | Smart outcome / forks | Grid certifications | Grid matches / minimum schedules | Finding |
| --- | --- | ---: | ---: | --- |
| M1 partial terminal clues | Certified / 5 | 21 | 2 / 2 | Four unconstrained endings, one action set for the clue, two equal-tick orders. |
| M2 merge ambiguity | Certified / 13 | 209 | 38 / 2 | Two one-edit route stories. The same terminal vector and a t1 count discriminate history, not ending. |
| M3 winning bank body | Certified / 2 | 5 | 2 / 2 | Same transformation with two valid firing ticks; exact inventory rejects the signature collision. |
| M4 negative recipe | Unresolved / 1 | 5 | 1 / 1 | Smart misses the only legal cut. |
| Parallel identical endpoints | Certified / 3 | 5 | 2 / 2 | Different traversed pipes, identical state samples at every tick in scope. |
| Carrier erasure | Unresolved / 2 | 17 | 0 / 0 | Independent direct replay witnesses `CarrierErasureHeld`; not a budget diagnosis. |
| Refill with t1 and t3 clues | Certified / 5 | 31 | 1 / 1 | Both find recruit @1 then cut @2. The t3 clue alone admits a one-edit late recruit. |

M5 is not a target-search case. xUnit parses the hidden program and compares the exact event rows and all three hexadecimal signature fields against the public packet, and asserts its start/end observations. The ordered evidence shows action, movement, conversion, visibility restoration and then recipe pressure. Its same-tick conversion and restoration do not identify the causal wiring.

### Failure analysis

- **Negative-polarity anchor gap.** `PredicatesOf` in `Plan/VesselBinder.cs` walks through negation without passing its polarity. The recipe branch in `AddReadingAnchors` starts from blockage, and the emitter works toward enabling/recruiting or feeding a recipe. A negative occurrence clause with a *positive firing witness* needs the opposite proposal. Use the certified firing's locus and tick to propose `cut Rn` before that tick, then certify the counterfactual. Do not make all negative clauses imply an arbitrary cut.
- **Irreducible state-only ambiguity.** Parallel passages with the same endpoints yield identical time-indexed state evidence. Their certified bulk-transfer pipe addresses differ, so an in-route witness distinguishes them. An intermediate sample alone is insufficient here. This is not a planner bug.
- **Actual barrier.** No grid schedule bypasses identity erasure at the only mounted carrier's Bag destination. This test distinguishes an unresolved search status from a separately established law-based obstruction.
- **What the four upgrades buy.** The event projector exposes both the ordinary transfers separating the M2 histories and the M5 reopening. The new fingerprint fields make expansion and revelation available before replay, but do not resolve the exact-count decoys below. A rank is not a physical or epistemic certificate.

## Lookup-assisted solving

The 12-entry bank contains local conversion variants, ordinary transfer, two screened mobile processes, a branched freight case, independent transfers, timed refill, dam/bypass, and an observer-only shutter. Every entry is indexed by live `VesselSkeleton.Extract` under a fixed demonstration. Reversing each machine's cell permutation preserves all 12 signatures under the same demonstration. Lookup uses only numeric flag masks, motif bits, revealed bits and stable bank index for ties. No text enters admission or scoring. Replays use role-bound observations; that correspondence is supplied in the query, not inferred from English.

For each query I ran an exhaustive bank scan as ground truth. At lookup time, a coarse query-flag screen precedes ranking, and only the top three admitted candidates are replayed. The fixed input-order top-three comparator does no structural ranking. Precision below is before replay; precision after replay is 3/3 across the returned mechanisms. Candidate counts measure scheduled verification *bodies*, not engine invocations; indexing demonstrations are offline work and are excluded from query cost.

| Query | Bank bodies | After flag filter | Verified shortlist size | True body's rank: input → lookup | Top-3 precision: input → lookup |
| --- | ---: | ---: | ---: | ---: | ---: |
| M3 terminal inventory + batch | 5 | 4 | 3 | 2 → 2 | 1/3 → 1/3 |
| Expansion then visible product | 12 | 3 | 3 | 7 → 2 | 0/3 → 1/3 |
| Two crossings with a mid-route stock read | 12 | 2 | 2 | 8 → 1 | 0/3 → 1/2 |
| Total | 29 | 9 | 8 | Top-1 recall 0/3 → 1/3; top-3 1/3 → 3/3 | 1/9 → 3/8 |

Candidate replay falls **29→8** (72.4% reduction with all three positives retained in this sample). M3 remains the cleanest collision: A and B have the same full integer signature but consume different quantities. The visibility query also ranks a different expansion above its true body because both demonstrate the same coarse structure while producing different quantities. The demonstrated temporal motifs separate routes from unrelated candidates but do not bind a causal producer to a particular observer. These are three small authored queries, not an estimate of general recall. The route query's bypass flag is a hypothesis, not a logical consequence of two crossings. A serial route could match the clue in a different bank. An unrepresentative index demonstration could also demote a valid body.

## Verification

The two Vessel-bearing assemblies in `dotnet test Gojo.slnx --no-restore -v minimal` passed **1,114 tests** (1,106 baseline plus eight new tests), with zero failures, skips or Vessel warnings. Both 22-file lock manifests match, and `git diff -- Gojo.Encoding` and `git diff HEAD -- Gojo.Encoding` are empty. No other worktree was read.

```text
Passed!  - Failed:     0, Passed:   402, Skipped:     0, Total:   402, Duration: 1 s - Gojo.Encoding.Core.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   712, Skipped:     0, Total:   712, Duration: 28 s - Gojo.EncodingC.dll (net10.0)
```

Full solution command exited **0** with **8,059 tests passed** across 20 assemblies, zero failed, zero skipped and zero Vessel warnings. Compiler/analyzer warnings elsewhere in the solution are outside this experiment.
