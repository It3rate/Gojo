# Core V4 adversarial peer audit — Codex

**Verdict: do not lock Core V4 yet.** A path can undo a counterfactual cut,
typed stock can wrap below capacity, and a kind-specific flow certificate can
attribute another kind's transfer to the requested kind across a bulk seam.
These are static reproducers, not executed tests. Paths below are repo-relative.

## Critical

### C1 — Whitespace bypasses the probe-cut guard
- **Code:** `Gojo.EncodingC/Vessel/Plan/VesselCertify.cs:310–327,409–425,610–617`;
  `Gojo.Encoding/Core/Vessel/VesselEdits.cs:44–53`.
- **Repro:** Give an active inlet a case probe `@0 cut 0`, leave stock at its
  source, and ask for accepted delivery in tick 1. Plain `@1 recruit 0` is
  blocked by the certifier. Replace the space with a literal tab:
  `@1 recruit<TAB>0`. The guard splits only on space, but the edit engine
  tokenizes whitespace and activates the cut inlet. The resulting delivery
  certifies the counterfactual using the mechanism that was disabled.
- **Fix:** Parse once into a common edit representation and use it in both
  cut collection and guard/application. Check semantics at actual scheduled
  order. Regression-test tabs in **both** probe and path, and assert the
  offending step index.

### C2 — Vector sums wrap and commit impossibly full stock
- **Code:** `Gojo.Encoding/Core/Vessel/VesselModel.cs:466–485`;
  `Gojo.Encoding/Core/Vessel/VesselRuntimeV4.cs:97–117,988–1000`;
  `Gojo.Encoding/Core/Vessel/VesselEdits.cs:486–514,554–581`.
- **Repro:** `V 4 / T 1 / M #3 / C 1 2147483647,2147483647,2` (slash
  denotes newline). Every component is legal in isolation, but the true sum
  is 4,294,967,296. Parse and Validate both sum in int, obtain zero and accept
  the cell as empty by total and heavily stocked by kind. The same vector
  also bypasses an edit capacity check. Shared room and total-stock evidence
  now contradict the actual stock.
- **Fix:** Accumulate all vector and bridge totals in long; reject totals above
  capacity before narrowing. Share validation between parse, construction,
  fill and append. Test exactly int.MaxValue and unsigned wrap-to-zero.

## High

### H1 — Typed flow through a bulk alias proves the wrong local kind
- **Code:** `Gojo.EncodingC/Vessel/Plan/VesselCertify.cs:962–1009,1013–1032`;
  compare `Gojo.Encoding/Core/Vessel/VesselRuntimeV4.cs:351–378,518–547`.
- **Repro:** On a K=2 machine bind a proxy to a K=1 owner via [0,0].
  Send only kind 1 through a #1 pipe into that owner. Ask for incoming kind 0
  at the proxy. EvalFlow maps requested kind 0 to owner kind 0, then matches
  the coarsened delivery of kind 1 as though it were kind 0 locally.
- **Fix:** A fine kind read across a many-to-one alias is unresolved unless
  explicitly scoped to a crossing that retains pipe-local/source evidence
  sufficient to identify it. Never invert the bulk owner histogram or treat
  an owner-local 0 as a fine kind. Test the sibling kind as a negative control.

### H2 — Timed flow clauses use the initial proxy, not the one at transfer
- **Code:** `Gojo.EncodingC/Vessel/Plan/VesselCertify.cs:962–1009,1013–1065`;
  contrast the tick-local parcel lookup at `:1196–1217`.
- **Repro:** Bind c0 to receiver A, replug it to receiver B before tick 1,
  then route one accepted unit via c0 into B. A max-zero flow clause on c0
  at tick 1 looks only at A and can return Met. An initially formal c0
  plugged before the observed window can instead remain falsely Open.
- **Fix:** Resolve target owner and any bijective kind translation from the
  matching tick's topology, like ParcelDelivered. Use the same helper for
  scalar and typed flow, including newly appended roles.

### H3 — Scalar mode selection ignores explicit vector stock
- **Code:** `Gojo.Encoding/Core/Vessel/VesselRuntimeV4.cs:306,336–349,595–605`;
  `Gojo.Encoding/Core/Vessel/VesselRuntime.cs:538–547`;
  `Gojo.Encoding/Core/Vessel/VesselEdits.cs:778–782`.
- **Repro:** Start a plain V3 world and edit a pipe to `mask 0 #0` at tick 1.
  This flips UseGeneralExecutor after Init. Sync grows Vec/Parcels only if
  already allocated. The general allocator happens to fall back to scalar N
  for that edit, but the transition is not a proper state upgrade. More
  concretely, set a programmatic K=1 explicit vector inconsistent with
  InitialN: IsPlainV3 ignores it, scalar execution trusts N, while forced
  general reads the vector or refuses validation.
- **Fix:** Define the normalized K=1 representation and validate explicit
  stock metadata irrespective of allocator selection. Initialize every
  affected live frame on mode transition or pin a compatible execution
  strategy for the schedule. Regression-test both forward and reverse
  transitions and direct dictionary mutation, with no stale vector reads.

### H4 — Scalar pressure invents arrival ordinals and expands without a cap
- **Code:** `Gojo.Encoding/Core/Vessel/VesselPressure.cs:499–516`;
  `Gojo.Encoding/Core/Vessel/VesselRuntimeV4.cs:632–666,938–954`.
- **Repro:** Two width-2 pipes supply one scalar bag with room four. General
  acceptance alternates pipes, but fast pressure expands all units of pipe
  0 then all of pipe 1 and labels that ArrivalOrdinal. The new public unit
  evidence disagrees even though old scalar counts/flows agree. An exterior
  feed with million-unit width also allocates a million records on scalar
  Record without opt-in. A scalar-only source in a mixed scene likewise
  escapes the general quantum cap if its immediate outputs are scalar.
- **Fix:** Keep scalar recordings aggregate by default. Capture true awards
  only on explicit bounded unit reads; use missing/capped status rather than
  fake ordinals or unbounded expansion. Keep legacy aggregate parity and
  test full unit evidence separately.

### H5 — Independent machine canonicalization aliases different seam behavior
- **Code:** `Gojo.EncodingC/Vessel/Nouns/VesselBodyKey.cs:114–138,646–662,806–819`.
- **Repro:** M0 publishes a K=2 bag with [1,0] and has no local pipes.
  M1 reads it through identity and has a #0 pipe. Compare the same noun
  with M0 stock [0,1], leaving M1 and the seam unchanged. M0's local key
  can rename the kinds independently, making both composite keys equal,
  but only the first noun flows through M1's #0 pipe. A remote bulk draw
  can also make a publisher's kind rotor significant without local exits.
- **Fix:** Canonicalize the connected noun jointly, composing both map legs
  under proposed permutations and freezing effective bag-rotor coordinates.
  Until then pin incident kind coordinates on all bound owners (or Unique).
  Test same topology and opposite stock with a remote selective draw.

### H6 — Projection can lose a refusal that is repaired at a later tick
- **Code:** `Gojo.Encoding/Core/Vessel/VesselProjection.cs:152–155,185–205,219–244`;
  `Gojo.Encoding/Core/Vessel/VesselRuntimeV4.cs:381–412`.
- **Repro:** Parse a K=2 bulk pipe from exterior (ambiguous supply), then
  narrow its mask at tick 2. Tick 1 skips the invalid direction. Projection
  accumulates legacy Refused strings each frame but adds structured refusals
  only after the final frame, after Reresolve clears the repaired error.
  A projection consumer can mistake the skipped tick for a clean zero.
- **Fix:** Accumulate structured refusal with tick/location from Init and each
  frame, as pressure does. Drive open/world classification from typed reason
  records instead of parsing the string prefix, which is also a hygiene leak.

## Medium

### M1 — Dual reconstruction is not the witnessed V4 assembly
- **Code:** `Gojo.EncodingC/Vessel/Nouns/VesselDualCheck.cs:176–202,338–361,423–465`;
  `Gojo.EncodingC/Vessel/Nouns/VesselHarness.cs:154–163`.
- **Repro:** Use DriverPublishes with the non-self-inverse map [1,2,0].
  Harness inverts the map, while Dual's reconstructed revision uses it as-is.
  The revision is therefore for a different transfer law. Additionally a
  reciprocal ParcelDelivered/Order pair can never match, because equivalence
  and mapping fall through for the identity clauses.
- **Fix:** Carry actual composed driven cases, negotiated relations and
  parcel rebasing from Harness into Dual. Compare mapped typed/unit ledgers
  with role-specific ordinals and compare the identity clauses structurally.
  Add a three-kind cycle map test (a two-kind swap hides inversion bugs).

### M2 — Buried repair switches late for a positive staging tick
- **Code:** `Gojo.EncodingC/Vessel/Plan/VesselBinder.cs:1275–1278,1294–1336,1354–1373`;
  `Gojo.EncodingC/Vessel/Plan/VesselCertify.cs:416–425`.
- **Repro:** Begin unit-width staging @1 with depth 1 and enough staging room
  for blocker and target. @1 settles the blocker; the generated switch is @3,
  so @2 can also send the target into staging. For a positive start s,
  successful clearing at ticks s…s+d−1 needs a switch before tick s+d.
  At @0 the first settlement is 1, so d+1 is correct only there.
- **Fix:** Use the pre-tick schedule convention and witness actual blocker
  passages. Also isolate inactive auto-recruiting extraction spares, not
  just pipes marked Active. Test both @0 and @1 with extra room.

### M3 — Rule A certifies stock parity beyond its work domain
- **Code:** `Gojo.Encoding/Core/Vessel/VesselCollapse.cs:88–113`;
  `Gojo.Encoding/Core/Vessel/VesselRuntimeV4.cs:645–648,724–735`.
- **Repro:** K=2, two owned bag cells, a full-mask width-4097 pipe, 4097
  source units and equal empty room. Analyze returns CanCollapseToK1,
  but the typed run caps at 4096 offers and the scalar run sends 4097.
  Analyze has neither a schedule nor a common work policy.
- **Fix:** Return static eligibility with explicit proof conditions, or require
  equivalent work bounds and validated schedules before claiming parity.
  Include a large finite nonselective counterexample, not just exterior cases.

### M4 — Machine-wide relative order still imposes a fictitious tie-break
- **Code:** `Gojo.EncodingC/Vessel/Plan/VesselCertify.cs:1319–1349`.
- **Repro:** Two different owned receivers each accept one tracked unit
  in the same tick. An exact machine-wide query is refused as ambiguous,
  but changing it to relative lets it sort both ordinal-zero events in
  implementation order and certify one ID before the other.
- **Fix:** Refuse cross-owner same-tick precedence for relative queries too,
  or evaluate partial order and require each requested comparison be witnessed.

### M5 — Refused discovery probes can count as negative evidence
- **Code:** `Gojo.EncodingC/Vessel/Nouns/VesselRoleInduction.cs:848–870,927–943,992–1001,1086–1090`.
- **Repro:** A valid positive trial yields an order atom. A negative trial
  with unbindable ports or a refused driven replay yields no atoms, yet is
  returned as supported/non-exhausted. Induction can treat that absent atom
  as observed separation. An openTick beyond the clamped horizon has the
  same problem.
- **Fix:** Report complete, refused, unsupported and budget-incomplete per
  probe, not just MeterExhausted. Do not use incomplete trials as negatives.
  Refuse or explicitly report horizons too short for the intervention.
  Keep all actual probe execution through Certify.Path.

## Low / coverage gates

- **V3 read compatibility:** `Gojo.Encoding/Core/Vessel/VesselModel.cs:315–351`
  now rejects trailing tokens on T and unknown V tokens. Old Parse ignored
  whole V lines and read only T's first operand. Test historically accepted
  forms (e.g. `V legacy` with an otherwise valid body), or explicitly scope
  compatibility to documented grammar rather than every previously read input.
- **Version labels:** same lines. `V 3` followed by `M #2` is accepted as
  typed; multiple conflicting V headers are ignored. If explicit version is
  an authority boundary, retain the declared version and validate it.
- **Invariant checks:** `Gojo.Encoding/Core/Vessel/VesselRuntime.cs:1253–1278,1337+`
  compare scalar traces in Reorient/Relabel checks. Verify remapped kind
  vectors and ID queue sequences too; equal totals can conceal lost identity.
- **Before lock:** Extend `Tests/Gojo.Encoding.Core.Tests/VesselV4CoreTests.cs:12–196`
  with the high-severity cases above, and use the existing ported M3 suites
  for cross-part and timed repair regressions. Preserve V3 writer/revision
  goldens rather than relying on a new hash manifest alone. The ordered
  single-mouth prefix and destination award application did not show an
  overtaking defect on valid uncapped traces.
