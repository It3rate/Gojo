# Milestone 4A Report (Claude)

**Baseline:** `98342eb5`, with Core `VESSEL-4` frozen.
- `git diff HEAD -- Gojo.Encoding` is empty.
- Every file is new and lives under `Gojo.EncodingC/Vessel/`:
  - `Readings/`: 8 files, about 1,800 lines;
  - 4 test files, `VesselM4a*Tests.cs`.

## Verification

`dotnet test Gojo.slnx --no-restore -v minimal` exited with 0.

| | Result |
|---|---|
| Test assemblies | 20, all passed |
| Total passed | **7,963** |
| Failed | **0** |
| Skipped | **0** |
| Core (including the SHA-256 lock tests in Core and `VesselM2HygieneTests`) | 375/375 |
| `Gojo.EncodingC` | 643/643, including the **34 new M4a tests** |
| Warnings in `Vessel/` | **0**, confirmed on a `--no-incremental` rebuild |

The two remaining `Gojo.EncodingC` warnings are pre-existing ones in `Flow/Engine.cs`.

**Toolchain note.** A solution-level `dotnet restore` fails on the `*.Browser` wasm projects because the wasm workload is not installed. I restored each test project on its own instead, which installed nothing. After that, `dotnet test Gojo.slnx --no-restore` ran all 20 test assemblies.

### The 34 M4a tests

| Suite | Tests | What it covers |
|---|---|---|
| A, algebra vs oracle | 4 | **52 compositions**, checked in full: Met/Unmet/Unknown agreement, plus agreement on the *cause* of each Unknown |
| S, native scenarios | 14 | S1 dam ×5, S2 bucket ×4, S3 knife ×3, S4 street ×2 |
| W, wall probes | 7 | W1 ×3, W2 ×2, W3 ×2 |
| G/H, signature and hygiene | 9 | relabel invariance, noise and reversal, cross-domain match, static flags, meter honesty, static hygiene, meter on every entry point, caller untouched |

## Architecture (`Gojo.EncodingC/Vessel/Readings/`)

**1. One judge, one replay.**
- `VesselReadings.Evaluate(machines, ticks, reading, meter)` gathers every counterfactual case the reading tree needs.
- Each case is a `VesselIntervention`: a complete probe edit list, deduplicated by a canonical key.
- All cases run through **one** `VesselCertify.Path` call, with an empty path and one inert anchor clause per case. The optional `IVesselReplayMeter` is passed straight through.
- Readings then evaluate as pure functions over the certificate's per-case `VesselPressureTrace`: snapshots, transfers, unit transfers and pressure events.
- `Readings/` never runs a world. The hygiene test bans `VesselWorld`, `VesselProject.Record`, `VesselPressureRead.Record`, `VesselRecorder`, `VesselOutcomeTable` and `CheckPassivity`.

**2. Honest unknowns.**
- Every result is a `VesselReadingResult(Truth, Cause, WitnessTick)`.
- The unknown causes are `OpenSlot`, `Unobserved`, `Overdetermined`, `BudgetExhausted`, `Refused` and `AbsentRole`, and they never merge.
- A case-level cause (meter, refusal, horizon) dominates every reading over that case.
- `VesselCaseObservation` resolves proxies to their owners for each tick. It reports:
  - `OpenSlot` for formal slots;
  - `Unobserved` for exterior counts or ticks past the horizon;
  - `AbsentRole` for missing machines, cells or sockets.

**3. Kleene algebra.**
- `VesselKleene.Not/And/Or/All/Any` are strong Kleene. `Not(Unknown)` stays Unknown and keeps its cause.
- When several operands are Unknown, the leftmost cause is reported.
- `A ∨ ¬A` over an Unknown stays Unknown. There is no excluded middle.

**4. Predicates and readings.**
- Tick predicates come in two flavours:
  - **states** (`CountIn`, `Full`, `TrackedIn`, `SocketWordIn`, `SocketUnread`), where an occurrence is an *onset*;
  - **pulses** (`Arrival`, `Departure`, `PipeFlow`, `TendencyBlocked`), where each true tick is a distinct occurrence.
- That split is what makes "again" mean two occurrences rather than two ticks of one ongoing state.
- Reading families:

| Family | Readings |
|---|---|
| Reference & quantity | `HoldsAt`, `OneMore`, `IndividualMatch` (same / another), `AllOf` / `AnyOf` over explicit sets |
| Boundary & path | `OccursIn` (into / out of / again / N uses), `Traverse`, `Bypass`, `Between`, `Then` |
| Episode | `Persists`, `Already`, `NotYet`, `JustOccurred`, `Until`, `WhileNot`, `InTime(Just)`, `IncompleteOngoing` |
| Degree | `CompareCounts`, `Threshold` (Enough / TooMuch / Almost / Barely), `Ratio`; pure integer cross-multiplication |
| Force | `BlockedOffer` (try / against), `Prevent`, `Enablement` (Let / Make), `Despite`, `Because` (with `VesselAlternativeCause`), `WithInstrument`, `WithoutInstrument` |

- **Agency comes from observed pressure and flow, never from edit text.**
  - Let vs Make is decided by whether the Before case witnessed a held-back tendency anywhere along the After case's delivering chain. The chain is computed transitively, upstream, from accepted transfers.

**5. Skeleton signature.**
- `VesselSkeletonSignature(Flags, Motifs, Lag, Observed)` has two parts.
  - **Static flags (13):** `BoundaryEnclosure`, `BypassRoute`, `OneWayLatch`, `CatalystGate`, `MultiKindFilter`, `OrderedIndividuals`, `ThresholdGauge`, `FeedbackCycle`, `ExteriorSource`/`ExteriorSink`, `RecruitableSpare`, `SignalSocket`, `OpenSlot`.
  - **Motifs:** a 64-bit mask over 8 event kinds (Entry, Exit, FlowAccepted, TendencyBlocked, GateClosed, ThresholdCrossed, Filled, IdentityErased).
- How motifs are built:
  - Onsets are stutter-collapsed *per locus* (pipe, cell or mark).
  - The locus is then discarded, which keeps motifs relabel-invariant.
  - `A ≺ B` means `ta < tb ≤ ta + lag`.
- `VesselSkeleton.Project(reading)` maps any reading into the same space: required flags, motif hints, and first/last events. `Then` chains the motif `last(A) ≺ first(B)`.
- `signature.Satisfies(projection)` is a plain bitmask test, ready to serve as the coarse key for later retrieval.

## Edge cases caught along the way

- **A closed gate in front of nothing is not a tendency.**
  - Core's `GateClosed` pressure always has `Amount = 0` and fires even on an empty source.
  - `TendencyBlocked` therefore requires the pipe's source to hold stock at `t-1`, or a positive room backlog.
  - This is what makes the dry-bed control fail `Prevent`, `Try` and `Let` correctly.
- **`Because` needs a sufficiency check before it can call a cause "overdetermined".** My first draft reported `Overdetermined` whenever removing the cause together with an alternative stopped the outcome. That would wrongly flag an empty second pusher. `VesselAlternativeCause` now also requires the examined cause to be **sufficient on its own** (outcome still occurs with only the alternative removed). S1e checks all three outcomes:
  - two live pushers → Unknown(Overdetermined);
  - "because of A", with only A pushing → Met;
  - "because of B", where B is empty → Unmet.
- **`Until` vs `WhileNot`.**
  - `Until` is never Met unless the stopping event is *observed* inside the horizon. If the state held anyway it is Unknown(Unobserved); if the state broke, it is Unmet.
  - `WhileNot` is Met when the stop never comes.
  - The ±1 boundary shifts are tested in S2c.
- **Just in time.** It is the *first* occurrence at exactly `Deadline-1`. Early is Unmet, late is Unmet, and a deadline beyond what was observed gives Unknown(Unobserved), never "missed".
- **Again.** A socket that keeps reading "at the wear mark" for five ticks is one onset (S3c). The knife being present at every tick never re-occurs.
- **Was crossing.** It stays Met at ticks 2, 4 and 8 when a timed `cut` blocks the middle and the person never finishes. It is Unmet once she has arrived, and Unmet before she starts.
- **Kleene `AllOf`.** One definitely-Unmet member dominates an open member, so the result is Unmet. With only Met and open members the result is Unknown(OpenSlot). Both are verified against the oracle.
- **Despite.** A "resistance" whose removal stops the outcome was really a cause, so Despite is Unmet. With no resistance active, Despite is not licensed.
- **Core name clash.** Core already defines `VesselComparison`, so the reading enum is `VesselCountRelation`.

## What the three wall probes teach V5

**W1 (moving tray): containers cannot carry things.** Every V4 emulation fails one invariant.
- **Transfer emulation:**
  - **Cost:** crossings scale with contents, 1/2/4 crossings for 1/2/4 cups, and every carried cup's history records that it crossed pipe 0 itself.
  - **No single location:** a narrow "move" leaves the tray **in two rooms at once**.
  - **Invisible empty move:** an *empty* tray's move leaves **no trace at all**.
- **Token emulation:** the tray token moves with zero cup crossings, but the cups stay behind. "Cup 1 in the kitchen" is Unmet.
- **Group words:** "every cup currently in the room" can only be an author's fixed list. Cup #7 arriving in the kitchen leaves the quantifier's answer unchanged.
- **For V5:** a non-erasable carrier occurrence moved by ordinary pipes, plus a residence/region relation that quantifiers can range over.

**W2 (two readers, one screen): no reader can be blinded on its own.** Neither material nor topology can make *one* bound socket unread.
- **The screen is inert:** Alice's word equals Bob's at every tick, with or without the screen. Bob sees at least two distinct words, so he is reading live updates.
- **Relays and producers don't help:** a relay only adds one tick of latency. An unread producer blinds Bob too.
- **Only a host edit works, and it is the wrong kind of unknown:** the one way to blind Alice alone is the host edit `plug K0 ?`. That yields **OpenSlot** (an unbound slot), not a world-caused Unread, and it ignores the screen.
- **For V5:** a fixed-target socket gate whose read-availability is separate from `AllMask`, so "can't see" is distinct from "zero" and from "producer unknown".

**W3 (dough / freezing): V4 has no atomic recipe.**
- **The best-effort mixer:** every pipe is gated on flour, water and room. Undisturbed, it happens to balance at **2/2/2**, which is coincidence, not a guarantee.
- **Withholding water:** withholding water at `@2` gives **(flour 2, water 1, dough 2)**. Gates read the previous tick's gauges, so dough is made from flour alone.
- **A rival consumer winning the last flour:** gives **(1, 2, 2)**, with `SourceContested` on the mixer's flour pipe, so dough is made from water alone.
  - This outcome depends on rotor order. With the opposite pipe order the mixer wins and the run balances.
  - That *is* the wall: any balance is down to arbitration, not to a law.
- **Freezing at 1 water → 2 ice:** loses the ratio when ice room runs short. Withholding water still "produces ice".
- **For V5:** one all-or-nothing recipe step that consumes integer inputs and produces integer outputs atomically, with an explicit identity rule (keep / lineage / erase).

## Hard constraints

| Constraint | How it is met |
|---|---|
| Frozen Core | Zero diffs |
| Sole judge | Single `VesselCertify.Path` replay per evaluation, metered |
| Zero floats / `Math` | Hygiene test H1 |
| Zero English runtime literals | H1 checks every string literal outside interpolation holes for runs of 3+ letters |
| No refusal-string parsing; no `.Lens` / `.Assumption` | H1 |
| Caller untouched | Asserted on every evaluation in A1 and S, and on *live, already-ticked* machines in H3 (same `State` references, same counts) |
| `IVesselReplayMeter` on every public entry point (`Evaluate`, `Observe`, `Extract`) | H2 |
| Exhausted meter gives `BudgetExhausted`, never Unmet | G5, A3 |
