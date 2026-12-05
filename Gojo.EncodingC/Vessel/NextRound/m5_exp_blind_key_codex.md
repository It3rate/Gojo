# Private Phase 2 grading key — CODEX

Keep separate from the public packet. Stories are interpretations of the witnessed constraints, not the only valid English labels. Masks below were extracted with lag 3. Flags are from the authored body and motifs from the identified replay. All listed signatures were observed.

| Puzzle | Start flags | Start motifs | Scheduled / tried flags | Scheduled / tried motifs |
| --- | ---: | ---: | ---: | ---: |
| CODEX-1 | `0x8000` | `0x0` | `0x8000` | `0x0` |
| CODEX-2 | `0x2427` | `0x0` | `0x2427` | `0x6700019C000000CE19C33867` on either route |
| CODEX-3 | `0xEC64` | `0x0` | `0xEC64` | `0x20040000100200000ECF00200400` |
| CODEX-4 | `0x2424` | `0x0` | `0x2424` | `0x0` even on the rejected move |

## CODEX-1 — A metered batch pressed into a receiver

The batch uses two units of one ingredient and one of another to produce one unit of a third. No stock crosses a pipe. Start-to-target deltas are M0.c0 `[-2,-1,0]`, M0.c1 `[0,0,+1]`, and recipe 0 goes from idle at the start to firing once at tick 1. The planner certified the single minimal path, M0 @1 `recruit R0`, in two forks with the minimal class closed. The zero motif mask does not mean there was no reaction. A lone tick cannot support a strict cross-tick pair.

## CODEX-2 — Two transfer stations for a loaded caddy

A tracked caddy carries a two-unit load in its hold. Its destination can be reached via either transfer station. The load count stays 2, while its membership in c3 changes from false to true. The two minimal schedules, each one edit, are M0 @1 `recruit 0` or M0 @1 `recruit 1`. Carrier #63 crosses into c1 or c2 at tick 1 and into c3 at tick 2. Held contents never cross a pipe. The default planner closed the class after 13 forks. Both schedules have the same coarse fingerprint, but their first carrier-transfer destinations differ. Relevant motifs include Carried → Entry and FlowAccepted → FlowAccepted. Do not require Carried → Carried because the signature stutter-collapses consecutive onsets for the same carrier.

## CODEX-3 — A carried sample moves behind a screen and expands

Initially the remote published signal is readable and the sample is outside its treatment station. On M1 @2 `recruit 0`, #84 moves to c1 with its hold, and the observer's K0 goes occluded, not zero. The producer is unchanged. On tick 3 the membership-gated recipe uses one kind-0 unit and produces two kind-1 units in the same hold. The terminal diff from tick 0 is M1.c2 `[-1,+2]`, membership false → true and K0 visible → occluded. The given schedule was certified; it is a decoding task, not a minimum-timing claim. Carried → Transformed and Occluded → Transformed are observed. Carriage and occlusion are both tick 2, so the fingerprint does not claim a strict cross-tick pair between them.

## CODEX-4 — An identity-erasing bin cannot receive a mounted caddy

The target needs the hold to become part of c1 without changing its one unit of stock. Its only carrier path is into a Bag. Default Live search tried the two forks and found no certified path; explicit certification of M0 @1 `recruit 0` yields `NotReached` with `CarrierErasureHeld` on #75. The unit is never accepted. Leaving or cutting the pipe also cannot move the carrier. Rewiring the destination into an ordered cell or detaching the hold would change the question and is not a Live solution. The barrier is logged despite a zero motif mask.
