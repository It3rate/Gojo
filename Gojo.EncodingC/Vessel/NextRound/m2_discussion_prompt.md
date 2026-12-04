# Milestone 2 Conceptual Discussion: Nouns, Verbs, Affordances & Avoidances

Milestone 1 is committed and synced at `a5b95703` (`861 / 861` tests passing). Before we design any C# APIs for **Milestone 2 (Richer Nouns: Affordance Profiles + Replayable Provenance)**, the user has thoughts of their own on **noun encoding as it relates to verbs and affordances/avoidances** and wants **everybody's candid conceptual take first**.

Please keep your response **concise, insightful, and in plain English** (~40–60 lines max — no C# class dumps yet!). Address these five questions directly:

1. **Nouns vs. Verbs:** How far does *"nouns and verbs are the same `VESSEL-3` structure, quiescent vs. active"* actually go — and where does a genuine noun need something beyond a paused verb (e.g., persistent boundary, multi-facet coupling like *holds liquid* + *supports weight* + *ruptures under load*, steady-state equilibrium)?
2. **Affordances AND Avoidances:** Notice both sides of interaction:
   - **Affordances** (what an object enables — primary intended use like *bucket holds water*, plus contextual reuse like *standing/sitting on a sturdy box*), and
   - **Avoidances / Negative Affordances** (what an object resists, refuses, leaks, or breaks under — fragility, cross-facet failure where using one facet destroys another, irreversible side effects, things a planner should actively *avoid* doing with this object).
   How should both affordances and avoidances be grounded structurally in `VESSEL-3` + Layer 2 without turning into an English tag dictionary or combinatorial probe bloat?
3. **Provenance / Origin vs. Live Behavior:** A *cracked bucket* and a *colander* can leak identically today, yet one is a broken deviation and the other is intact. How should replayable origin/derivation history and passive expectations sit alongside live affordances/avoidances cleanly without bloating every object?
4. **Hooking Into Milestone 1 Under Uncertainty:** Keeping the user's principle front and center (*comfort with uncertainty and partial answers; prevent exponential bloat*), how should Milestone 1's `IVesselBindingSource` use affordances and avoidances to both *propose* and *prune* objects — while honestly treating untested facets as **unknown/untested** rather than falsely "safe" or "impossible"?
5. **Biggest M2 Trap to Avoid:** What is the #1 conceptual or engineering trap in Milestone 2 that we should steer clear of before writing a single line of code?

Write your take to **`__OUTFILE__`** (do not edit code or run git commands). Reply with a 1-line confirmation.
