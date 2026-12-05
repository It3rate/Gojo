# VESSEL-5 Phase 1 — Codex

The strongest result is that **different certified histories can have the same end state and the same fingerprint**. The two-route experiment distinguishes histories by their actual carrier crossings. Lookup intentionally loses that resolution and needs a second, role-bound verification step.

## State diff and plausible paths

`VesselM5ExperimentTests.cs` implements a test-local prototype over frozen Core. Selected targets give both tick-0 and untouched-terminal truth, plus signed deltas for exactly selected counts and kinds. A missing read stays unknown. Unselected stock, routes and channels are not constrained. The prototype lowers targets to reading clauses, uses the existing bounded Live planner and projects every certificate in its returned minimal class. Failed forks retain pressure and a typed witness path alongside the search cause. Absence of a path within the budget is not by itself a physical impossibility proof.

| Experiment | Observation |
| --- | --- |
| Two-route abduction | Two one-edit paths put the same held load in the same destination. The first witnessed carrier crossing differs, so they are not cosmetic edits. |
| #6 Paint | A recruited local recipe consumes both selected ingredients and makes the product. The kind-target diff does not dictate which operation makes the product. |
| #7 Concealment | Moving the key's carrier changes its hold membership and screens the selected socket without losing the payload. No claim of 3D undersurface geometry. |
| #8 Freezing and rupture | Carrying the vessel opens freezing on the next tick. A room-held expansion is observed before a separately authored crack recipe fires. Nothing dynamically invents a rupture topology. |
| #17 Voice in the dark | The visual channel becomes occluded while the parallel published channel remains readable. The signal stands for identity evidence, not recognition of a waveform. |
| #19 Wet shortcut | The wet route reaches the same destination but admits wet stock. The alternate route reaches it dry. The geometry is authored as discrete routes. |
| Physical trap | The only route would erase the mounted carrier in a Bag. The attempted move is certified as held, not as zero evidence or an invented bypass. |
| Passive completion | A nonzero start diff can have a zero-edit solution if the untouched dynamics achieve the end state. |

## Structural memory lookup

A 13-body library spans paint, dough, local exchange, hidden key, curtain, explicit memory under occlusion, voice with a second channel, freezing pipe, screened mobile vessel, tray, dam/bypass, dry detour and reusable knife. All 13 fingerprints matched after reversing the cell permutation of every machine and replaying the same pipe/recipe-indexed schedules. Query keys are integer flags and motifs from `VesselSkeleton.Project` plus a strict Carried → Transformed motif for the last query. Domain names and relevance labels are used only to score results, never by the matcher.

| Query and predefined relevant analogues | TP | FP | FN | TN | Precision | Recall |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Local transformation, paint ↔ dough | 2 | 3 | 0 | 8 | 40% | 100% |
| View gate, hidden key ↔ curtain | 2 | 3 | 0 | 8 | 40% | 100% |
| Moving vessel then transformation, freezing pipe ↔ screened vessel | 2 | 0 | 0 | 11 | 100% | 100% |
| Micro total, 39 query/body pairs | 6 | 6 | 0 | 27 | 50% | 100% |

Recipe presence also retrieves local trade and freezing. Screen presence also retrieves the dual-channel and explicit-memory bodies. These are mechanism hits but false positives relative to the narrower relevance labels. Both static-only queries miss whether the desired event happened at the selected locus. Adding ordering rejected the plain tray from the freezer shortlist, but can still pair unrelated onsets in a connected component. This is a small authored sanity check, not a population estimate. Next step is a role-bound replay check on the shortlisted bodies, especially for same-component distractors and signal re-exports.

## Re-score of the original 20 clauses

Baseline is the M3b three-model consensus. E means the discrete causal spine is expressible without substituting an unrelated mechanism, P means an important slice is real but a central relation remains authored or absent, and O means only incidental scaffolding fits.

| # | Clause | M3b → V5 | What fits and what does not |
| ---: | --- | :---: | --- |
| 1 | Strain soup and catch bones | E → E | Masked transport and retained bones; no continuum needed for this reading. |
| 2 | Hand me my own coat | E → E | Tracked identity separates the two coats; owner association is supplied. |
| 3 | Wait in line without cutting | E → E | FIFO preserves turn order. |
| 4 | Pull bottom box without toppling stack | P → P | Tracked nesting and guarded moves help; gravity, support and stability are absent. |
| 5 | Three apples for a loaf | E → E | Two exchanges fit, and a single owned-Bag law can encode a local atomic trade; no inter-owner escrow or transfer of title. |
| 6 | Mix red and blue into purple | **O → E** | Atomic stoichiometry produces a third kind and gives input/room refusals; no color mixing model beyond authored kinds. |
| 7 | Hide a key under the mat | **O → P** | A carried key and observer-specific occlusion are runnable; physical “under” geometry and intent remain authored. |
| 8 | Pipe freezes overnight and bursts | **O → P** | Expansion consumes net room and generates an exact pressure witness that can trigger an authored failure; no thermal clock or spontaneous fracture. |
| 9 | Borrow and return a wrench | E → E | Tracked custody and return loop; no obligation or ownership law. |
| 10 | Shut the door to keep cold air out | E → E | Discrete ingress gate; no heat diffusion or seal mechanics. |
| 11 | Promise repayment with no intent | O → O | Observer scope and explicit memory do not constitute intent, obligations or calendars. |
| 12 | Fold letter and insert into envelope | P → P | A moving envelope can carry contents; folding and aperture fit remain absent. |
| 13 | First come, first served until seats run out | E → E | FIFO admission and finite room. |
| 14 | Bridge funding keeps startup alive | P → P | Limited runway and counterfactual support; no finance/legal semantics. |
| 15 | Soup cools during a conversation | O → O | A scheduled category change can be authored, but no autonomous cooling law or speech process. |
| 16 | Overflow drain routes excess outside | E → E | Gauge-driven flow to an exterior sink. |
| 17 | Recognize a voice in the dark | **O → P** | Independently gated channels preserve a speaker-specific signal during darkness; no acoustic discrimination or recognition. |
| 18 | Mixed drops lose pitcher identity | E → E | Bag erasure is irreversible. |
| 19 | Walk around a puddle with dry shoes | P → P | Carry the shoe-hold on a dry detour, but the graph does not derive 2D adjacency or contact. |
| 20 | Relief when the train finally arrives | **O → P** | A moving body and its contents can arrive and release an explicit pending-state gate; neither anticipation nor relief is itself modeled. |

Totals **10 E / 8 P / 2 O**, versus **9 E / 4 P / 7 O** at M3b. The uplift is one complete discrete transformation and four partial advances. The blind packet and its separate grading key were verified by parsing the actual public program blocks in the experiment tests.

## Verification

Both requested runs exited 0. **1,083 tests passed**, including 8 new Phase 1 tests, with no failures, skips or Vessel warnings. The build reported two existing nullability warnings in `Gojo.EncodingC/Flow/Engine.cs`, outside Vessel. Core had no diff against HEAD and both 22-file hash manifests matched. The six-file Plan layout and single executable certifier call in Readings are unchanged.

```text
dotnet test Tests/Gojo.Encoding.Core.Tests/Gojo.Encoding.Core.Tests.csproj --no-restore -v minimal
Passed!  - Failed:     0, Passed:   402, Skipped:     0, Total:   402, Duration: 284 ms - Gojo.Encoding.Core.Tests.dll (net10.0)
dotnet test Gojo.EncodingC/Gojo.EncodingC.csproj --no-restore -v minimal
Passed!  - Failed:     0, Passed:   681, Skipped:     0, Total:   681, Duration: 18 s - Gojo.EncodingC.dll (net10.0)
```
