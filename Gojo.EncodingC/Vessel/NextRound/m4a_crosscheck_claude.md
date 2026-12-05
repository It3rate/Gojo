# M4A Cross-Check (Claude)

Paths below are relative to `.m4a_crosscheck/`. I read every `Readings/` file and test file of the other two implementations, and checked my own against the same list.

## 1. Adversarial audit

### Codex (about 890 lines in `Readings/`: compact and disciplined)

- **C1. `Try` cannot see a closed gate.** `codex/Readings/ForceReadings.cs:17-19` treats only `BlockedByRoom`/`RoomShort`/`RoomContested` with `Amount > 0` as a tendency.
  - Core always emits `GateClosed` with `Amount = 0`, so the canonical sluice (`P 0-1 1 ?L0:+` with water behind it) is never a "try".
  - It therefore never counts as `Prevent`, the opposing side of `Despite`, or a resistance-gated barrier.
  - S1 sidesteps this: its "dam" is a *full destination cell* (`codex/VesselM4aScenarioTests.cs:16`), not a gate.
  - The dry-bed control passes, but only because gates are invisible to it altogether.
- **C2. `AllOf` is not Kleene.** `codex/Readings/StructuralReadings.cs:28` returns the first Unknown before looking at later members.
  - So `AllOf([open, Unmet])` gives Unknown, where the prompt requires Unmet.
  - The comment on line 19 shows this was deliberate ("incomplete enumeration dominates failure"), but it contradicts the stated contract.
- **C3. `Because` can turn a budget gap into a definite answer.** At `ForceReadings.cs:94-100`, `alone` is never checked for Unknown.
  - Case: the cause is removed and the outcome is still Met; `alone` is Unknown (e.g. BudgetExhausted); `neither` is Unmet.
  - Line 99 is then false, and line 100 evaluates `Met ∧ Unmet ∧ Unknown`, which is **Unmet**.
  - The true answer is either Overdetermined or Unmet, so it should stay Unknown.
- **C4. Bulk flow has no path words.** `Bypass` (`StructuralReadings.cs:181`) and `Between`/`Traverse` require an `int Id`.
  - A bulk-water dam bypass, the M4A cross-domain exemplar, can't be stated as a reading. It can only be matched by the signature.
- **C5. `Rising` at tick 0 is Unknown** (`EpisodeReadings.cs:6`).
  - This is defensible: the onset happened before observation started.
  - But it means `Again` over a window starting at 0 cannot return Unmet when there is one real occurrence (`EpisodeReadings.cs:51`).
- **Sound:**
  - `Not` keeps Unknown and its cause (`VesselReading.cs:18`).
  - `Until`/`WhileNot` behave correctly.
  - `Again` counts onsets through `Rising`.
  - Counterfactual arms must share the root text (`VesselReading.cs:56-57`), which is a good guard.
  - The meter is shared across arms.
  - Motifs are stutter-collapsed per *machine role* (`VesselSkeletonSignature.cs:50`).
  - The hygiene gate is the strictest of the three: no letter may appear in any string literal, and there must be exactly one static `VesselCertify.Path(` call.
- **Wall probes:** genuine, but thin.
  - W3 runs for one tick, and its mixer gates on ingredient presence but not on dough-bin room.
  - W2 correctly shows that a filled barrier cell leaves both bound sockets identical.

### Agy (about 3,300 lines in `Readings/`: broad but loose)

- **A1. The hygiene gate is a blocklist, and the code fails a real one.**
  - `agy/VesselM4aSignatureAndHygieneTests.cs:259` bans only ~40 named nouns.
  - Meanwhile `Readings/VesselReadingEvaluator.cs:53-55` and `:1739` contain the runtime literals `"ROOT"`, `"|P:"` and `"NOINST:"`. Codex's gate and mine would both reject these.
- **A2. `Again` counts a gap in observation as a new occurrence.** `VesselReadingEvaluator.cs:1146` resets `inEpisode = false` on an Unknown tick.
  - A steady state observed as Met, then Unknown, then Met counts as **two** occurrences, so `Again` is Met.
  - That is exactly the "steady state is not two cycles" failure the prompt names, just reached through an observation gap.
  - A state that is already true at `Window.First` also counts as an onset.
- **A3. `AllOf` short-circuits on Unknown** (`:215`), the same deviation as C2.
  - `And`/`Or` also let `BudgetExhausted` override a later Unmet or Met (`:172`, `:193`).
  - This is honest, but it gives up the determinacy that Kleene logic allows.
- **A4. Agency rests on caller-built arms and on edit text.**
  - `Let` rejects any arm containing a "fiat" edit through `VesselCertify.IsFiatAction(pe.Edit)` (`:1433`), a verb parser in `Plan/`. Let validity is decided by the *name* of the edit.
  - `Make` treats the actor as a whole *machine* (`:1491`), so in a single-machine world, making the actor inert kills everything.
  - Let vs Make is otherwise decided by which counterfactual arms the caller supplies, not inferred from observed pressure.
- **A5. Counterfactuals bypass the probe language.** `CloneWithoutInstrument` (`:1700-1740`) edits `InitialN`/`InitialParcels` on clones.
  - The caller is safe: Core `Clone` deep-copies.
  - But these are counterfactual worlds the edit vocabulary cannot express, and they are cached under a hand-built key.
- **A6. The report overstates coverage.** It reports "Total (`Gojo.slnx`) 998", which is just Core plus EncodingC. The full solution has roughly 8,000 tests.
- **Sound:**
  - `Not` keeps Unknown and its cause (`:152-160`).
  - `Because` requires both the sufficiency check and the joint removal (`:1561-1606`).
  - `Until`/`WhileNot` behave correctly and handle unknown stop ticks carefully.
  - The dry-bed check is source-aware: it requires `N >= Cost`, treats exterior as stocked, and handles reversible `Use` pipes (`:1961-1985`).
  - It counts `HeadBlocked` identity pressure as a try.
- **Wall probes:**
  - W2's gated relay is the sharpest probe of all three: a material screen yields a **definite Unmet (false zero)**, never Unread.
  - W3 is a partial strawman: the mixer routes through `*` with no gate on dough-bin room, so losing inputs is built in.

### Claude (self-audit, equally hostile)

- **M1. A closed gate in front of an exterior source is never a tendency in mine.** `SourceHeldStock` (`Readings/VesselCaseObservation.cs:266-273`) reads `Count`, which returns Unobserved for `*`.
  - So `Try`/`Prevent` would miss a sluice fed directly by rain.
  - It also tests `n > 0` instead of `n >= Cost`, and ignores reversible `Use` pipes. Agy's handling is better on all three points.
- **M2. My `TendencyBlocked` ignores `HeadBlocked`**, so a FIFO head that is stuck is not counted as trying.
- **M3. My motifs drop the locus completely, so unrelated subsystems can pair up.**
  - My own G2b shows that noise *adds* motifs, which means more false retrieval candidates.
  - Codex's per-role pairing is tighter.
- **Sound (each verified by tests):**
  - Kleene `AllOf` gives Unmet over open members and Unknown(OpenSlot) when the rest are Met.
  - `Because` has the sufficiency guard (S1e).
  - `Until` needs an observed stop.
  - State onsets are distinct from pulses.
  - Let vs Make is inferred from observed pressure along the delivering chain, with no edit text.
  - There is **one** `VesselCertify.Path` call per evaluation covering every case.
  - The literal gate catches any run of 3 or more letters.
  - W3's mixer gates on room too, and the report discloses that the result depends on rotor order.

## 2. Best ideas from each

- **Codex:**
  - the root-equality guard on arms;
  - role-scoped motif pairing;
  - the "any letter in any literal" gate plus the static count of `Certify` calls;
  - `RecordingsReserved` assertions on a shared meter;
  - the smallest API surface.
- **Agy:**
  - source-aware tendency (exterior, `Cost`, `Use`, `HeadBlocked`);
  - the optional `RemoveUpstreamSupply` dry-bed arm built into `Prevent`;
  - `FingerprintLiveStates` in the caller-untouched check;
  - the gated-relay "false zero" probe in W2.
- **Claude:**
  - strict Kleene logic with a cause on every Unknown;
  - single-certificate evaluation with deduplicated interventions;
  - agency inferred from observation, with no caller-designated roles;
  - `Because` with `VesselAlternativeCause`;
  - bulk-flow `Bypass`/`Then` used in a cross-domain match against a decoy.

## 3. Promotion recommendation

**Base: Claude.**
- It is the only implementation that meets the prompt's `AllOf` contract (C2/A3).
- Its agency check involves no edit text (A4).
- It sees gates as tendencies (C1).
- It keeps budget gaps honest in `Because` (C3).
- It makes a single certified replay.
- Its known defects (M1–M3) are local fixes. The other two have defects in their contracts.

**Cherry-pick, in order:**

1. **From Agy, fix M1/M2:** port the `HasSourceTendencyAtStartOfTick` rules (exterior counts as stocked, `N >= Cost`, either end of a `Use` pipe) and the `HeadBlocked` witness into `TendencyBlockedAt`.
   - Add tests: a gated sluice fed straight from `*` is a Try, and a dry cost-2 pipe holding 1 unit is not.
2. **From Codex, fix M3:** pair motifs only within the same machine role (scope the stutter collapse per locus and the pairing per machine).
   - Make G2b assert that a disjoint noise machine adds **no** motifs.
3. **From Codex, harden hygiene:** replace my 3-letter literal rule with "no letter in any literal", and add a static check that exactly one `VesselCertify.Path(` call exists.
4. **From Agy, extend the W2 probe:** add the gated-relay probe (a material screen gives a definite Unmet, not Unread) to `VesselM4aWallProbeTests`. It sharpens the V5 requirement for read-availability that is separate from the producer's word.
5. **Regression tests from this audit:**
   - `Again` over Met → Unknown → Met must **not** be Met (A2);
   - `Because` with a budget-starved "alone" arm must stay Unknown (C3);
   - a `Prevent` through a real `?L0:+` gate must be Met (C1).
