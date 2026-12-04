# Pre-Sanity Triage: 20 Varied English Clauses — Rough Gojo Coverage Estimate

**Repo state:** Commit `2acc8241` (Core VESSEL-3 + M1 Diff/Pressure/Planner + M2 Nouns/Slices + M3a `W-typed` + M3b `W-identity`).

## Goal
Before running the larger Milestone 3b blind sanity test, we want a **fast, honest, rough estimate** of where Gojo currently stands against 20 widely varied everyday English clauses/phrases.

**Important:**
- Do **NOT** chase full encodings or write VESSEL code! Just give a concise, realistic engineering estimate.
- Classify each item into one of three buckets:
  - **Expressible now** (the core causal/structural meaning is natively expressible in M1–M3b)
  - **Partially expressible** (a real structural slice is expressible now, plus clearly name what's missing)
  - **Out of scope** (the heart of the clause requires a capability Gojo does not yet have)
- Keep each item to **2–3 short lines**: Verdict, what fits now (if anything), and what's missing (if anything).
- End with a short **Missing-Capabilities Tally** (top 4–6 concrete gaps across the 20 phrases, e.g. kind transformation, spatial geometry / `W-mobile`, beliefs/deception / `W-belief`, continuous/phase physics, social/affective states).

---

## The 20 English Clauses / Phrases

1. *"Pour the soup through a strainer to catch the bones."*
2. *"Hand me my coat, not someone else's."*
3. *"Wait your turn in line; don't cut ahead."*
4. *"Pull the bottom box out without knocking over the stack."*
5. *"Trade three apples for a loaf of bread."*
6. *"Mix the red and blue paint until it turns purple."*
7. *"She hid the spare key under the doormat so he wouldn't see it."*
8. *"The pipe froze overnight and burst."*
9. *"Borrow my wrench and bring it back when you're done."*
10. *"Keep the cold air out by shutting the door."*
11. *"He promised to pay her back next Tuesday, though he had no intention of doing so."*
12. *"Fold the letter in half and slip it into the envelope."*
13. *"First come, first served — until the seats run out."*
14. *"That bridge investor kept the startup alive until the Series A closed."*
15. *"The soup cooled down while we talked."*
16. *"If the tank overflows, the overflow drain routes the extra water outside."*
17. *"She recognized his voice even though the room was pitch dark."*
18. *"Pour both pitchers into the same bucket; now you can't tell which drop came from which."*
19. *"He walked around the puddle so his shoes wouldn't get wet."*
20. *"She felt relieved when the train finally pulled into the station."*

---

## Output
Write your concise triage markdown table + short Missing-Capabilities Tally to your assigned output file. Do not edit any code files.
