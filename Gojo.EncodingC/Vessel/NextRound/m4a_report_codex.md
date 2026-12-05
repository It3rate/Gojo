# Milestone 4A — Codex implementation report

Implemented above frozen Core V4 in `Gojo.EncodingC/Vessel/Readings/`. No Core or existing Plan/Nouns code was changed. All work took place in the Codex worktree.

## Design

- **One execution boundary.** Readings interpret the snapshots and accepted-transfer/pressure ledgers from `VesselCertify.Path`. A vacuous relative-order clause requests those ledgers without changing the scene. Counterfactual arms must share the root and horizon, replay lazily once per arm, and share the caller's optional meter. They are evidence for the stated intervention, not a general search for causes.
- **Typed composition.** Count, exact parcel identity, crossing, scoped events, threshold/ratio and causal comparisons compose with Kleene operators. Blocked, absent, refused and missing observations have separate causes. In particular, negation does not turn an open slot into a zero read. Explicit-domain `AllOf` requires observation of every listed member.
- **Timing matters.** `Until` requires a witnessed stopping boundary and checks the interval strictly before it. Its `WhileNot` variant accepts a fully observed interval with no stop. Repetition counts occurrence ticks, not successive samples of one held state. A parcel can still be in a crossing stage even if it cannot finish.
- **Physical evidence matters.** A dry bed supplies no blocked offer, and opening a route differs from providing the stock that crosses it. Two independently sufficient causes, with an observed neither-cause control, yield Overdetermined. A retained instrument is checked independently of throughput. The wear fixture closes the action after three accepted uses even with two readers on the tool signal.
- **Signatures do not certify.** Address-free flags describe local wiring. The optional observed signature adds a fixed-size event/pair mask with a bounded lag and role-local stutter collapse. Reading hints live in the same space, without English labels. A match is a lookup candidate, not causal proof or a complete behavioral description.

## What the wall probes establish

| Probe | Frozen V4 observation | Implication for future work |
|---|---|---|
| Moving tray | Flat emulation delivers three cups via three actual crossings. Moving only the tray leaves the cups at their old owned cell. An explicit three-cup domain does not grow when a fourth cup is added. | A stable moving placement relation is distinct from transfer. Dynamic quantification would need a complete reachable membership read, not an implicitly growing list. |
| Two readers | A barrier cell fills while equally oriented bound sockets continue to carry the same changing producer word. A formal socket is open, not a blocked read of that producer. | Reader-specific availability must be represented apart from the producer's support word. |
| Dough and freezing | Drain-and-refill approximations lose inputs when product room is full or an ingredient is missing. The expansion approximation can consume one unit and accept only one of two intended output units. | These emulations lack a single commit decision for all input and output legs. The evidence motivates an atomic conversion experiment, not a claim that physics compels a particular implementation. |

## Verification

`dotnet test Gojo.slnx --no-restore -v minimal` (SDK 10.0.404, launched by its absolute path) exited **0**.

- **7,991 passed**, **0 failed**, **0 skipped** across 20 test assemblies.
- Core Encoding: **375 passed**. EncodingC: **671 passed**, including **62 new M4A cases**.
- **0 Vessel compiler warnings**. The EncodingC rebuild emitted two existing nullability warnings in `Flow/Engine.cs:233`, outside Vessel.

The new suites comprise 48 independent trace-oracle comparisons, seven empirical scenarios, gap and shared-meter/caller-state checks, and five signature/hygiene tests. Both existing Core SHA-256 checks remain enabled. The worktree lacked restore assets, and restoring the entire solution asked for a browser workload. Restoring the solution's test projects and their dependencies separately prepared the assets for the exact requested no-restore command without changing the solution or installing a workload.
