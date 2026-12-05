# Milestone 4A Cross-Check & Winner Selection Round

All three Milestone 4A implementations passed `dotnet test` cleanly in their isolated worktrees (`Readings/` + `VesselM4a*Tests.cs` + `m4a_report_*.md`).

Snapshots of all three implementations are placed inside your worktree at:
- `.m4a_crosscheck/codex/` (`m4a_report_codex.md`, `Readings/`, `VesselM4a*.cs`)
- `.m4a_crosscheck/claude/` (`m4a_report_claude.md`, `Readings/`, `VesselM4a*.cs`)
- `.m4a_crosscheck/agy/` (`m4a_report_agy.md`, `Readings/`, `VesselM4a*.cs`)

> **Do NOT edit any C# files in this round.** Inspect the OTHER TWO implementations (and compare honestly against your own) and write a crisp, adversarial cross-check report (target **600–1000 words**) to:
> - **Codex:** `Gojo.EncodingC/Vessel/NextRound/m4a_crosscheck_codex.md` (inside your worktree)
> - **Claude:** `Gojo.EncodingC/Vessel/NextRound/m4a_crosscheck_claude.md` (inside your worktree)
> - **Agy:** `Gojo.EncodingC/Vessel/NextRound/m4a_crosscheck_agy.md` (inside your worktree)

## What to Check & Answer

1. **Adversarial Audit of the Other Two Implementations (cite exact `file:line`):**
   - Look for real bugs, subtle semantic errors, or hidden cheats:
     - Does `Not(Unknown)` preserve `Unknown` + cause? Does `AllOf` return `Unknown` when one member is open and all others are `Met` (and `Unmet` when any member is `Unmet`)?
     - Does `Prevent` / `Try` fail cleanly on a dry-bed control (empty source behind a closed gate)?
     - Does `Let` vs. `Make` truly determine agency from observed pressure/flow (not edit-string hacks)?
     - Does `Because` require BOTH sufficiency-alone AND joint-removal to classify `Overdetermined` (never confusing an inert bystander with a second pusher)?
     - Does `Until` require an actually observed stopping event, while `WhileNot` does not?
     - Does `Again` distinguish discrete crossings/onsets from steady multi-tick held states?
     - Are `VesselSkeletonSignature` flags & bounded-gap motifs truly relabel-invariant, noise-tolerant, and order-sensitive?
     - Do `Readings/` files strictly obey sole-judge (`VesselCertify.Path`), zero floats/`Math`, zero English literals, zero refusal-string parsing, caller-untouched, and `IVesselReplayMeter` propagation?
     - Are the 3 empirical wall probes (`W1`, `W2`, `W3`) genuine best-effort V4 tests (not strawmen)?
2. **Best Ideas to Steal from Each of the Three Implementations:**
   - What did each of `codex`, `claude`, and `agy` do better than the other two?
3. **Promotion Recommendation:**
   - Pick **one** implementation as the cleanest **base** to promote into main `Gojo`, and list the exact **3–5 concrete improvements / tests to cherry-pick** from the other two during synthesis.
